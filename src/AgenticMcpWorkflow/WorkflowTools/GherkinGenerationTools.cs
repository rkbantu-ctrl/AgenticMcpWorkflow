using System.ComponentModel;
using ModelContextProtocol.Server;
using AgenticMcpWorkflow.Common;
using Microsoft.Extensions.DependencyInjection;
using System.Text.Json;
using System.Text;

namespace AgenticMcpWorkflow.WorkflowTools;

/// <summary>
/// Represents a validation issue found in Gherkin files
/// </summary>
public class GherkinValidationIssue
{
    public string Severity { get; set; } = "";
    public int LineNumber { get; set; }
    public string Message { get; set; } = "";
}

/// <summary>
/// Gherkin Generation Tools - Create Gherkin scenarios from OpenAPI specifications
/// </summary>
[McpServerToolType]
public static class GherkinGenerationTools
{
    private static IServiceProvider? _serviceProvider;

    public static void Initialize(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }

    [McpServerTool, Description("Generate Gherkin scenarios from OpenAPI specification")]
    public static async Task<string> GenerateGherkinScenarios(
        [Description("Path to the OpenAPI contract file")] string openApiPath,
        [Description("Output directory for Gherkin feature files")] string outputDirectory,
        [Description("Workflow ID for tracking")] string workflowId = "",
        [Description("Generate positive test scenarios")] bool generatePositive = true,
        [Description("Generate negative test scenarios")] bool generateNegative = true,
        [Description("Generate edge case scenarios")] bool generateEdgeCases = true)
    {
        var tool = new GherkinGenerationTool(_serviceProvider!);
        return await tool.GenerateGherkinScenariosAsync(openApiPath, outputDirectory, workflowId, generatePositive, generateNegative, generateEdgeCases);
    }

    [McpServerTool, Description("Generate positive test scenarios (success paths)")]
    public static async Task<string> GeneratePositiveScenarios(
        [Description("Path to the OpenAPI contract file")] string openApiPath,
        [Description("Output directory for feature files")] string outputDirectory,
        [Description("Workflow ID for tracking")] string workflowId = "")
    {
        var tool = new GherkinGenerationTool(_serviceProvider!);
        return await tool.GeneratePositiveScenariosAsync(openApiPath, outputDirectory, workflowId);
    }

    [McpServerTool, Description("Generate negative test scenarios (error conditions)")]
    public static async Task<string> GenerateNegativeScenarios(
        [Description("Path to the OpenAPI contract file")] string openApiPath,
        [Description("Output directory for feature files")] string outputDirectory,
        [Description("Workflow ID for tracking")] string workflowId = "")
    {
        var tool = new GherkinGenerationTool(_serviceProvider!);
        return await tool.GenerateNegativeScenariosAsync(openApiPath, outputDirectory, workflowId);
    }

    [McpServerTool, Description("Generate edge case scenarios (boundary conditions)")]
    public static async Task<string> GenerateEdgeCaseScenarios(
        [Description("Path to the OpenAPI contract file")] string openApiPath,
        [Description("Output directory for feature files")] string outputDirectory,
        [Description("Workflow ID for tracking")] string workflowId = "")
    {
        var tool = new GherkinGenerationTool(_serviceProvider!);
        return await tool.GenerateEdgeCaseScenariosAsync(openApiPath, outputDirectory, workflowId);
    }

    [McpServerTool, Description("Validate generated Gherkin syntax")]
    public static async Task<string> ValidateGherkinSyntax(
        [Description("Directory containing Gherkin feature files")] string featureDirectory)
    {
        var tool = new GherkinGenerationTool(_serviceProvider!);
        return await tool.ValidateGherkinSyntaxAsync(featureDirectory);
    }
}

/// <summary>
/// Implementation class for Gherkin generation operations
/// </summary>
internal class GherkinGenerationTool : WorkflowToolBase
{
    public GherkinGenerationTool(IServiceProvider serviceProvider) : base(serviceProvider)
    {
    }

    public async Task<string> GenerateGherkinScenariosAsync(string openApiPath, string outputDirectory, string workflowId, 
        bool generatePositive, bool generateNegative, bool generateEdgeCases)
    {
        return await ExecuteToolAsync(workflowId, "GenerateGherkinScenarios", async () =>
        {
            var parameters = CreateParametersDictionary(
                ("openApiPath", openApiPath),
                ("outputDirectory", outputDirectory)
            );

            var validation = ValidateRequiredParameters(parameters, "openApiPath", "outputDirectory");
            if (!validation.IsValid)
                return validation.ToMcpToolResult();

            var fileValidation = WorkflowValidation.ValidateFilePath("openApiPath", openApiPath, true, ".json", ".yaml", ".yml");
            if (!fileValidation.IsValid)
                return fileValidation.ToMcpToolResult();

            var dirValidation = WorkflowValidation.ValidateDirectoryPath("outputDirectory", outputDirectory, true);
            if (!dirValidation.IsValid)
                return dirValidation.ToMcpToolResult();

            // Update workflow status
            if (!string.IsNullOrEmpty(workflowId))
            {
                await UpdateWorkflowStatusAsync(workflowId, WorkflowStatus.InProgress, "Generating Gherkin Scenarios");
            }

            var content = await File.ReadAllTextAsync(openApiPath);
            var jsonDocument = JsonDocument.Parse(content);
            var root = jsonDocument.RootElement;

            var apiInfo = ExtractApiInfo(root);
            var endpoints = ExtractEndpoints(root);

            var allScenarios = new List<GherkinScenario>();
            var generatedFiles = new List<FileReference>();

            // Generate different types of scenarios
            if (generatePositive)
            {
                var positiveScenarios = GeneratePositiveScenarios(endpoints, apiInfo);
                allScenarios.AddRange(positiveScenarios);
            }

            if (generateNegative)
            {
                var negativeScenarios = GenerateNegativeScenarios(endpoints, apiInfo);
                allScenarios.AddRange(negativeScenarios);
            }

            if (generateEdgeCases)
            {
                var edgeCaseScenarios = GenerateEdgeCaseScenarios(endpoints, apiInfo);
                allScenarios.AddRange(edgeCaseScenarios);
            }

            // Group scenarios by feature (tag or endpoint path)
            var scenarioGroups = allScenarios
                .GroupBy(s => s.Feature ?? "General")
                .ToDictionary(g => g.Key, g => g.ToList());

            // Generate feature files
            foreach (var group in scenarioGroups)
            {
                var featureContent = GenerateFeatureFile(group.Key, group.Value, apiInfo);
                var fileName = $"{SanitizeFileName(group.Key)}.feature";
                var filePath = Path.Combine(outputDirectory, fileName);

                await File.WriteAllTextAsync(filePath, featureContent);

                // Create file reference if workflow is tracked
                if (!string.IsNullOrEmpty(workflowId))
                {
                    var fileRef = await CreateAndStoreFileAsync(workflowId, featureContent, fileName, "gherkin", "text/plain");
                    generatedFiles.Add(fileRef);
                }
            }

            // Update workflow metrics
            if (!string.IsNullOrEmpty(workflowId))
            {
                await UpdateWorkflowStatusAsync(workflowId, WorkflowStatus.InProgress, "Gherkin Scenarios Generated",
                    metrics => 
                    {
                        metrics.GherkinScenariosGenerated = allScenarios.Count;
                        metrics.ApiEndpointsProcessed = endpoints.Count;
                    });
            }

            return McpToolResult.CreateSuccess(new
            {
                openApiPath = openApiPath,
                outputDirectory = outputDirectory,
                scenariosGenerated = allScenarios.Count,
                featureFilesCreated = scenarioGroups.Count,
                scenariosByType = new
                {
                    positive = allScenarios.Count(s => s.Type == ScenarioType.Positive),
                    negative = allScenarios.Count(s => s.Type == ScenarioType.Negative),
                    edgeCase = allScenarios.Count(s => s.Type == ScenarioType.EdgeCase)
                },
                scenariosByFeature = scenarioGroups.ToDictionary(g => g.Key, g => g.Value.Count),
                generatedFiles = generatedFiles.Select(f => new { f.FileName, f.FilePath, f.Size })
            }, $"Generated {allScenarios.Count} Gherkin scenarios in {scenarioGroups.Count} feature files");
        });
    }

    public async Task<string> GeneratePositiveScenariosAsync(string openApiPath, string outputDirectory, string workflowId)
    {
        return await ExecuteToolAsync(workflowId, "GeneratePositiveScenarios", async () =>
        {
            var parameters = CreateParametersDictionary(
                ("openApiPath", openApiPath),
                ("outputDirectory", outputDirectory)
            );

            var validation = ValidateRequiredParameters(parameters, "openApiPath", "outputDirectory");
            if (!validation.IsValid)
                return validation.ToMcpToolResult();

            var fileValidation = WorkflowValidation.ValidateFilePath("openApiPath", openApiPath, true, ".json", ".yaml", ".yml");
            if (!fileValidation.IsValid)
                return fileValidation.ToMcpToolResult();

            var dirValidation = WorkflowValidation.ValidateDirectoryPath("outputDirectory", outputDirectory, true);
            if (!dirValidation.IsValid)
                return dirValidation.ToMcpToolResult();

            var content = await File.ReadAllTextAsync(openApiPath);
            var jsonDocument = JsonDocument.Parse(content);
            var root = jsonDocument.RootElement;

            var apiInfo = ExtractApiInfo(root);
            var endpoints = ExtractEndpoints(root);
            var scenarios = GeneratePositiveScenarios(endpoints, apiInfo);

            var featureContent = GenerateFeatureFile("Positive Test Scenarios", scenarios, apiInfo);
            var fileName = "positive-scenarios.feature";
            var filePath = Path.Combine(outputDirectory, fileName);

            await File.WriteAllTextAsync(filePath, featureContent);

            FileReference? fileRef = null;
            if (!string.IsNullOrEmpty(workflowId))
            {
                fileRef = await CreateAndStoreFileAsync(workflowId, featureContent, fileName, "gherkin", "text/plain");
            }

            return McpToolResult.CreateSuccess(new
            {
                openApiPath = openApiPath,
                outputFile = filePath,
                scenariosGenerated = scenarios.Count,
                endpointsProcessed = endpoints.Count,
                fileReference = fileRef != null ? new { fileRef.Id, fileRef.FileName, fileRef.Size } : null
            }, $"Generated {scenarios.Count} positive scenarios");
        });
    }

    public async Task<string> GenerateNegativeScenariosAsync(string openApiPath, string outputDirectory, string workflowId)
    {
        return await ExecuteToolAsync(workflowId, "GenerateNegativeScenarios", async () =>
        {
            var parameters = CreateParametersDictionary(
                ("openApiPath", openApiPath),
                ("outputDirectory", outputDirectory)
            );

            var validation = ValidateRequiredParameters(parameters, "openApiPath", "outputDirectory");
            if (!validation.IsValid)
                return validation.ToMcpToolResult();

            var fileValidation = WorkflowValidation.ValidateFilePath("openApiPath", openApiPath, true, ".json", ".yaml", ".yml");
            if (!fileValidation.IsValid)
                return fileValidation.ToMcpToolResult();

            var dirValidation = WorkflowValidation.ValidateDirectoryPath("outputDirectory", outputDirectory, true);
            if (!dirValidation.IsValid)
                return dirValidation.ToMcpToolResult();

            var content = await File.ReadAllTextAsync(openApiPath);
            var jsonDocument = JsonDocument.Parse(content);
            var root = jsonDocument.RootElement;

            var apiInfo = ExtractApiInfo(root);
            var endpoints = ExtractEndpoints(root);
            var scenarios = GenerateNegativeScenarios(endpoints, apiInfo);

            var featureContent = GenerateFeatureFile("Negative Test Scenarios", scenarios, apiInfo);
            var fileName = "negative-scenarios.feature";
            var filePath = Path.Combine(outputDirectory, fileName);

            await File.WriteAllTextAsync(filePath, featureContent);

            FileReference? fileRef = null;
            if (!string.IsNullOrEmpty(workflowId))
            {
                fileRef = await CreateAndStoreFileAsync(workflowId, featureContent, fileName, "gherkin", "text/plain");
            }

            return McpToolResult.CreateSuccess(new
            {
                openApiPath = openApiPath,
                outputFile = filePath,
                scenariosGenerated = scenarios.Count,
                endpointsProcessed = endpoints.Count,
                fileReference = fileRef != null ? new { fileRef.Id, fileRef.FileName, fileRef.Size } : null
            }, $"Generated {scenarios.Count} negative scenarios");
        });
    }

    public async Task<string> GenerateEdgeCaseScenariosAsync(string openApiPath, string outputDirectory, string workflowId)
    {
        return await ExecuteToolAsync(workflowId, "GenerateEdgeCaseScenarios", async () =>
        {
            var parameters = CreateParametersDictionary(
                ("openApiPath", openApiPath),
                ("outputDirectory", outputDirectory)
            );

            var validation = ValidateRequiredParameters(parameters, "openApiPath", "outputDirectory");
            if (!validation.IsValid)
                return validation.ToMcpToolResult();

            var fileValidation = WorkflowValidation.ValidateFilePath("openApiPath", openApiPath, true, ".json", ".yaml", ".yml");
            if (!fileValidation.IsValid)
                return fileValidation.ToMcpToolResult();

            var dirValidation = WorkflowValidation.ValidateDirectoryPath("outputDirectory", outputDirectory, true);
            if (!dirValidation.IsValid)
                return dirValidation.ToMcpToolResult();

            var content = await File.ReadAllTextAsync(openApiPath);
            var jsonDocument = JsonDocument.Parse(content);
            var root = jsonDocument.RootElement;

            var apiInfo = ExtractApiInfo(root);
            var endpoints = ExtractEndpoints(root);
            var scenarios = GenerateEdgeCaseScenarios(endpoints, apiInfo);

            var featureContent = GenerateFeatureFile("Edge Case Test Scenarios", scenarios, apiInfo);
            var fileName = "edge-case-scenarios.feature";
            var filePath = Path.Combine(outputDirectory, fileName);

            await File.WriteAllTextAsync(filePath, featureContent);

            FileReference? fileRef = null;
            if (!string.IsNullOrEmpty(workflowId))
            {
                fileRef = await CreateAndStoreFileAsync(workflowId, featureContent, fileName, "gherkin", "text/plain");
            }

            return McpToolResult.CreateSuccess(new
            {
                openApiPath = openApiPath,
                outputFile = filePath,
                scenariosGenerated = scenarios.Count,
                endpointsProcessed = endpoints.Count,
                fileReference = fileRef != null ? new { fileRef.Id, fileRef.FileName, fileRef.Size } : null
            }, $"Generated {scenarios.Count} edge case scenarios");
        });
    }

    public async Task<string> ValidateGherkinSyntaxAsync(string featureDirectory)
    {
        return await ExecuteToolAsync("", "ValidateGherkinSyntax", async () =>
        {
            var parameters = CreateParametersDictionary(("featureDirectory", featureDirectory));
            var validation = ValidateRequiredParameters(parameters, "featureDirectory");
            if (!validation.IsValid)
                return validation.ToMcpToolResult();

            var dirValidation = WorkflowValidation.ValidateDirectoryPath("featureDirectory", featureDirectory, false);
            if (!dirValidation.IsValid)
                return dirValidation.ToMcpToolResult();

            var featureFiles = Directory.GetFiles(featureDirectory, "*.feature", SearchOption.AllDirectories);
            var validationResults = new List<Dictionary<string, object>>();

            foreach (var featureFile in featureFiles)
            {
                var content = await File.ReadAllTextAsync(featureFile);
                var issues = ValidateGherkinFile(content, featureFile);
                var errors = issues.Where(i => i.Severity == "error").ToList();
                var warnings = issues.Where(i => i.Severity == "warning").ToList();
                
                validationResults.Add(new Dictionary<string, object>
                {
                    { "fileName", Path.GetFileName(featureFile) },
                    { "filePath", featureFile },
                    { "isValid", errors.Count == 0 },
                    { "errors", errors },
                    { "warnings", warnings },
                    { "scenarios", CountScenarios(content) },
                    { "steps", CountSteps(content) }
                });
            }

            var totalErrors = validationResults.Sum(r => 
            {
                var errors = (List<GherkinValidationIssue>)r["errors"];
                return errors.Count;
            });
            
            var totalWarnings = validationResults.Sum(r => 
            {
                var warnings = (List<GherkinValidationIssue>)r["warnings"];
                return warnings.Count;
            });

            var validFiles = validationResults.Count(r => (bool)r["isValid"]);

            return McpToolResult.CreateSuccess(new
            {
                featureDirectory = featureDirectory,
                totalFiles = featureFiles.Length,
                validFiles = validFiles,
                totalErrors = totalErrors,
                totalWarnings = totalWarnings,
                files = validationResults
            }, $"Validated {featureFiles.Length} feature files with {totalErrors} errors and {totalWarnings} warnings");
        });
    }

    // Helper methods for Gherkin generation
    private static ApiInfo ExtractApiInfo(JsonElement root)
    {
        var apiInfo = new ApiInfo();

        if (root.TryGetProperty("openapi", out var openApiElement))
        {
            apiInfo.OpenApiVersion = openApiElement.GetString();
        }

        if (root.TryGetProperty("info", out var infoElement))
        {
            apiInfo.Title = infoElement.TryGetProperty("title", out var title) ? title.GetString() ?? "API" : "API";
            apiInfo.Version = infoElement.TryGetProperty("version", out var version) ? version.GetString() ?? "1.0.0" : "1.0.0";
            apiInfo.Description = infoElement.TryGetProperty("description", out var desc) ? desc.GetString() ?? "" : "";
        }

        return apiInfo;
    }

    private static List<ApiEndpoint> ExtractEndpoints(JsonElement root)
    {
        var endpoints = new List<ApiEndpoint>();

        if (!root.TryGetProperty("paths", out var pathsElement))
            return endpoints;

        foreach (var path in pathsElement.EnumerateObject())
        {
            foreach (var method in path.Value.EnumerateObject())
            {
                if (IsHttpMethod(method.Name))
                {
                    var endpoint = new ApiEndpoint
                    {
                        Path = path.Name,
                        Method = method.Name.ToUpperInvariant()
                    };

                    var operation = method.Value;
                    
                    if (operation.TryGetProperty("operationId", out var opId))
                        endpoint.OperationId = opId.GetString();
                    
                    if (operation.TryGetProperty("summary", out var summary))
                        endpoint.Summary = summary.GetString();
                    
                    if (operation.TryGetProperty("description", out var description))
                        endpoint.Description = description.GetString();
                    
                    if (operation.TryGetProperty("tags", out var tags) && tags.ValueKind == JsonValueKind.Array)
                    {
                        endpoint.Tags = tags.EnumerateArray()
                            .Where(t => t.ValueKind == JsonValueKind.String)
                            .Select(t => t.GetString()!)
                            .ToList();
                    }

                    if (operation.TryGetProperty("parameters", out var parameters) && parameters.ValueKind == JsonValueKind.Array)
                    {
                        endpoint.Parameters = ExtractParameters(parameters);
                    }

                    if (operation.TryGetProperty("responses", out var responses) && responses.ValueKind == JsonValueKind.Object)
                    {
                        endpoint.ResponseCodes = responses.EnumerateObject().Select(r => r.Name).ToList();
                    }

                    endpoints.Add(endpoint);
                }
            }
        }

        return endpoints;
    }

    private static List<ParameterInfo> ExtractParameters(JsonElement parameters)
    {
        var paramList = new List<ParameterInfo>();

        foreach (var param in parameters.EnumerateArray())
        {
            var paramInfo = new ParameterInfo();
            
            if (param.TryGetProperty("name", out var name))
                paramInfo.Name = name.GetString() ?? "";
            
            if (param.TryGetProperty("in", out var inValue))
                paramInfo.In = inValue.GetString() ?? "";
            
            if (param.TryGetProperty("required", out var required))
                paramInfo.Required = required.GetBoolean();
            
            if (param.TryGetProperty("description", out var desc))
                paramInfo.Description = desc.GetString() ?? "";

            if (param.TryGetProperty("schema", out var schema))
            {
                if (schema.TryGetProperty("type", out var type))
                    paramInfo.Type = type.GetString() ?? "";
            }

            paramList.Add(paramInfo);
        }

        return paramList;
    }

    private static List<GherkinScenario> GeneratePositiveScenarios(List<ApiEndpoint> endpoints, ApiInfo apiInfo)
    {
        var scenarios = new List<GherkinScenario>();

        foreach (var endpoint in endpoints)
        {
            var scenario = new GherkinScenario
            {
                Type = ScenarioType.Positive,
                Feature = GetFeatureName(endpoint),
                Title = $"Successfully {GetActionVerb(endpoint.Method)} {GetResourceName(endpoint.Path)}",
                Description = $"Verify that {endpoint.Method} {endpoint.Path} returns successful response",
                Tags = endpoint.Tags?.ToList() ?? new List<string>(),
                Steps = GeneratePositiveSteps(endpoint)
            };

            scenarios.Add(scenario);
        }

        return scenarios;
    }

    private static List<GherkinScenario> GenerateNegativeScenarios(List<ApiEndpoint> endpoints, ApiInfo apiInfo)
    {
        var scenarios = new List<GherkinScenario>();

        foreach (var endpoint in endpoints)
        {
            // Generate scenarios for each error response code
            var errorCodes = endpoint.ResponseCodes?.Where(code => 
                code.StartsWith("4") || code.StartsWith("5")).ToList() ?? new List<string>();

            foreach (var errorCode in errorCodes)
            {
                var scenario = new GherkinScenario
                {
                    Type = ScenarioType.Negative,
                    Feature = GetFeatureName(endpoint),
                    Title = $"Handle {errorCode} error for {GetActionVerb(endpoint.Method)} {GetResourceName(endpoint.Path)}",
                    Description = $"Verify that {endpoint.Method} {endpoint.Path} returns {errorCode} for invalid request",
                    Tags = endpoint.Tags?.ToList() ?? new List<string>(),
                    Steps = GenerateNegativeSteps(endpoint, errorCode)
                };

                scenarios.Add(scenario);
            }

            // Generate invalid parameter scenarios
            if (endpoint.Parameters?.Any() == true)
            {
                var invalidParamScenario = new GherkinScenario
                {
                    Type = ScenarioType.Negative,
                    Feature = GetFeatureName(endpoint),
                    Title = $"Handle invalid parameters for {GetActionVerb(endpoint.Method)} {GetResourceName(endpoint.Path)}",
                    Description = $"Verify that {endpoint.Method} {endpoint.Path} validates parameters correctly",
                    Tags = endpoint.Tags?.ToList() ?? new List<string>(),
                    Steps = GenerateInvalidParameterSteps(endpoint)
                };

                scenarios.Add(invalidParamScenario);
            }
        }

        return scenarios;
    }

    private static List<GherkinScenario> GenerateEdgeCaseScenarios(List<ApiEndpoint> endpoints, ApiInfo apiInfo)
    {
        var scenarios = new List<GherkinScenario>();

        foreach (var endpoint in endpoints)
        {
            // Generate boundary value scenarios
            var boundaryScenario = new GherkinScenario
            {
                Type = ScenarioType.EdgeCase,
                Feature = GetFeatureName(endpoint),
                Title = $"Handle boundary values for {GetActionVerb(endpoint.Method)} {GetResourceName(endpoint.Path)}",
                Description = $"Verify that {endpoint.Method} {endpoint.Path} handles boundary values correctly",
                Tags = endpoint.Tags?.ToList() ?? new List<string>(),
                Steps = GenerateBoundaryValueSteps(endpoint)
            };

            scenarios.Add(boundaryScenario);

            // Generate large payload scenarios for POST/PUT
            if (endpoint.Method == "POST" || endpoint.Method == "PUT")
            {
                var largePayloadScenario = new GherkinScenario
                {
                    Type = ScenarioType.EdgeCase,
                    Feature = GetFeatureName(endpoint),
                    Title = $"Handle large payload for {GetActionVerb(endpoint.Method)} {GetResourceName(endpoint.Path)}",
                    Description = $"Verify that {endpoint.Method} {endpoint.Path} handles large payloads correctly",
                    Tags = endpoint.Tags?.ToList() ?? new List<string>(),
                    Steps = GenerateLargePayloadSteps(endpoint)
                };

                scenarios.Add(largePayloadScenario);
            }
        }

        return scenarios;
    }

    private static List<GherkinStep> GeneratePositiveSteps(ApiEndpoint endpoint)
    {
        var steps = new List<GherkinStep>();

        // Given step
        steps.Add(new GherkinStep 
        { 
            Type = "Given", 
            Text = "the API is available and accessible" 
        });

        // Add parameter setup if needed
        if (endpoint.Parameters?.Any() == true)
        {
            var requiredParams = endpoint.Parameters.Where(p => p.Required).ToList();
            if (requiredParams.Any())
            {
                steps.Add(new GherkinStep 
                { 
                    Type = "And", 
                    Text = $"I have valid values for required parameters: {string.Join(", ", requiredParams.Select(p => p.Name))}" 
                });
            }
        }

        // When step
        var resourceName = GetResourceName(endpoint.Path);
        var actionVerb = GetActionVerb(endpoint.Method);
        
        steps.Add(new GherkinStep 
        { 
            Type = "When", 
            Text = $"I {actionVerb} the {resourceName} using {endpoint.Method} {endpoint.Path}" 
        });

        // Then steps
        var successCode = endpoint.ResponseCodes?.FirstOrDefault(code => code.StartsWith("2")) ?? "200";
        steps.Add(new GherkinStep 
        { 
            Type = "Then", 
            Text = $"the response status code should be {successCode}" 
        });

        steps.Add(new GherkinStep 
        { 
            Type = "And", 
            Text = "the response should contain valid data" 
        });

        if (endpoint.Method == "POST")
        {
            steps.Add(new GherkinStep 
            { 
                Type = "And", 
                Text = $"the {resourceName} should be created successfully" 
            });
        }

        return steps;
    }

    private static List<GherkinStep> GenerateNegativeSteps(ApiEndpoint endpoint, string errorCode)
    {
        var steps = new List<GherkinStep>();

        // Given step
        steps.Add(new GherkinStep 
        { 
            Type = "Given", 
            Text = "the API is available and accessible" 
        });

        // Add invalid scenario setup
        var errorType = GetErrorType(errorCode);
        steps.Add(new GherkinStep 
        { 
            Type = "And", 
            Text = $"I have {errorType}" 
        });

        // When step
        var resourceName = GetResourceName(endpoint.Path);
        var actionVerb = GetActionVerb(endpoint.Method);
        
        steps.Add(new GherkinStep 
        { 
            Type = "When", 
            Text = $"I {actionVerb} the {resourceName} using {endpoint.Method} {endpoint.Path}" 
        });

        // Then steps
        steps.Add(new GherkinStep 
        { 
            Type = "Then", 
            Text = $"the response status code should be {errorCode}" 
        });

        steps.Add(new GherkinStep 
        { 
            Type = "And", 
            Text = "the response should contain an appropriate error message" 
        });

        return steps;
    }

    private static List<GherkinStep> GenerateInvalidParameterSteps(ApiEndpoint endpoint)
    {
        var steps = new List<GherkinStep>();

        steps.Add(new GherkinStep 
        { 
            Type = "Given", 
            Text = "the API is available and accessible" 
        });

        var requiredParams = endpoint.Parameters?.Where(p => p.Required).ToList() ?? new List<ParameterInfo>();
        if (requiredParams.Any())
        {
            steps.Add(new GherkinStep 
            { 
                Type = "And", 
                Text = $"I have invalid or missing values for parameters: {string.Join(", ", requiredParams.Select(p => p.Name))}" 
            });
        }

        var resourceName = GetResourceName(endpoint.Path);
        var actionVerb = GetActionVerb(endpoint.Method);
        
        steps.Add(new GherkinStep 
        { 
            Type = "When", 
            Text = $"I {actionVerb} the {resourceName} using {endpoint.Method} {endpoint.Path}" 
        });

        steps.Add(new GherkinStep 
        { 
            Type = "Then", 
            Text = "the response status code should be 400" 
        });

        steps.Add(new GherkinStep 
        { 
            Type = "And", 
            Text = "the response should contain parameter validation errors" 
        });

        return steps;
    }

    private static List<GherkinStep> GenerateBoundaryValueSteps(ApiEndpoint endpoint)
    {
        var steps = new List<GherkinStep>();

        steps.Add(new GherkinStep 
        { 
            Type = "Given", 
            Text = "the API is available and accessible" 
        });

        steps.Add(new GherkinStep 
        { 
            Type = "And", 
            Text = "I have boundary values for parameters (min/max values, empty strings, null values)" 
        });

        var resourceName = GetResourceName(endpoint.Path);
        var actionVerb = GetActionVerb(endpoint.Method);
        
        steps.Add(new GherkinStep 
        { 
            Type = "When", 
            Text = $"I {actionVerb} the {resourceName} using {endpoint.Method} {endpoint.Path}" 
        });

        steps.Add(new GherkinStep 
        { 
            Type = "Then", 
            Text = "the API should handle boundary values gracefully" 
        });

        steps.Add(new GherkinStep 
        { 
            Type = "And", 
            Text = "the response should be appropriate for the boundary condition" 
        });

        return steps;
    }

    private static List<GherkinStep> GenerateLargePayloadSteps(ApiEndpoint endpoint)
    {
        var steps = new List<GherkinStep>();

        steps.Add(new GherkinStep 
        { 
            Type = "Given", 
            Text = "the API is available and accessible" 
        });

        steps.Add(new GherkinStep 
        { 
            Type = "And", 
            Text = "I have a large request payload that approaches size limits" 
        });

        var resourceName = GetResourceName(endpoint.Path);
        var actionVerb = GetActionVerb(endpoint.Method);
        
        steps.Add(new GherkinStep 
        { 
            Type = "When", 
            Text = $"I {actionVerb} the {resourceName} using {endpoint.Method} {endpoint.Path}" 
        });

        steps.Add(new GherkinStep 
        { 
            Type = "Then", 
            Text = "the API should process the large payload without errors" 
        });

        steps.Add(new GherkinStep 
        { 
            Type = "Or", 
            Text = "the API should return an appropriate error for payload size limits" 
        });

        return steps;
    }

    private static string GenerateFeatureFile(string featureName, List<GherkinScenario> scenarios, ApiInfo apiInfo)
    {
        var sb = new StringBuilder();

        // Feature header
        sb.AppendLine($"Feature: {featureName}");
        sb.AppendLine($"  API testing for {apiInfo.Title} v{apiInfo.Version}");
        if (!string.IsNullOrEmpty(apiInfo.Description))
        {
            sb.AppendLine($"  {apiInfo.Description}");
        }
        sb.AppendLine();

        // Background (if common setup is needed)
        sb.AppendLine("  Background:");
        sb.AppendLine("    Given the API server is running");
        sb.AppendLine("    And I have valid authentication credentials");
        sb.AppendLine();

        // Scenarios
        foreach (var scenario in scenarios)
        {
            // Tags
            if (scenario.Tags?.Any() == true)
            {
                sb.AppendLine($"  @{string.Join(" @", scenario.Tags)}");
            }

            // Scenario
            sb.AppendLine($"  Scenario: {scenario.Title}");
            if (!string.IsNullOrEmpty(scenario.Description))
            {
                sb.AppendLine($"    {scenario.Description}");
            }

            // Steps
            foreach (var step in scenario.Steps)
            {
                sb.AppendLine($"    {step.Type} {step.Text}");
            }

            sb.AppendLine();
        }

        return sb.ToString();
    }

    private static List<GherkinValidationIssue> ValidateGherkinFile(string content, string filePath)
    {
        var issues = new List<GherkinValidationIssue>();
        var lines = content.Split('\n');

        for (int i = 0; i < lines.Length; i++)
        {
            var line = lines[i].Trim();
            var lineNumber = i + 1;

            if (string.IsNullOrWhiteSpace(line) || line.StartsWith("#"))
                continue;

            // Check for required keywords
            if (line.StartsWith("Feature:") && string.IsNullOrWhiteSpace(line.Substring(8)))
            {
                issues.Add(new GherkinValidationIssue { Severity = "error", LineNumber = lineNumber, Message = "Feature title cannot be empty" });
            }

            if (line.StartsWith("Scenario:") && string.IsNullOrWhiteSpace(line.Substring(9)))
            {
                issues.Add(new GherkinValidationIssue { Severity = "error", LineNumber = lineNumber, Message = "Scenario title cannot be empty" });
            }

            // Check step formatting
            var stepKeywords = new[] { "Given", "When", "Then", "And", "But", "Or" };
            if (stepKeywords.Any(keyword => line.StartsWith(keyword + " ")) && 
                string.IsNullOrWhiteSpace(line.Substring(line.IndexOf(' ') + 1)))
            {
                issues.Add(new GherkinValidationIssue { Severity = "error", LineNumber = lineNumber, Message = "Step text cannot be empty" });
            }
        }

        return issues;
    }

    private static int CountScenarios(string content)
    {
        return content.Split('\n').Count(line => line.Trim().StartsWith("Scenario:"));
    }

    private static int CountSteps(string content)
    {
        var stepKeywords = new[] { "Given", "When", "Then", "And", "But", "Or" };
        return content.Split('\n').Count(line => 
            stepKeywords.Any(keyword => line.Trim().StartsWith(keyword + " ")));
    }

    // Helper methods
    private static string GetFeatureName(ApiEndpoint endpoint)
    {
        return endpoint.Tags?.FirstOrDefault() ?? GetResourceName(endpoint.Path);
    }

    private static string GetResourceName(string path)
    {
        var segments = path.Split('/', StringSplitOptions.RemoveEmptyEntries);
        return segments.FirstOrDefault(s => !s.StartsWith("{")) ?? "Resource";
    }

    private static string GetActionVerb(string method)
    {
        return method.ToUpperInvariant() switch
        {
            "GET" => "retrieve",
            "POST" => "create",
            "PUT" => "update",
            "DELETE" => "delete",
            "PATCH" => "modify",
            _ => "access"
        };
    }

    private static string GetErrorType(string errorCode)
    {
        return errorCode switch
        {
            "400" => "invalid request data",
            "401" => "invalid authentication credentials",
            "403" => "insufficient permissions",
            "404" => "a non-existent resource identifier",
            "409" => "conflicting data",
            "422" => "invalid request payload",
            "500" => "server error conditions",
            _ => "error conditions"
        };
    }

    private static bool IsHttpMethod(string method)
    {
        var httpMethods = new[] { "get", "post", "put", "delete", "patch", "head", "options", "trace" };
        return httpMethods.Contains(method.ToLowerInvariant());
    }

    private static string SanitizeFileName(string fileName)
    {
        var invalidChars = Path.GetInvalidFileNameChars();
        return string.Join("-", fileName.Split(invalidChars, StringSplitOptions.RemoveEmptyEntries));
    }

    // Data models
    private class ApiInfo
    {
        public string? OpenApiVersion { get; set; }
        public string Title { get; set; } = "API";
        public string Version { get; set; } = "1.0.0";
        public string Description { get; set; } = "";
    }

    private class ApiEndpoint
    {
        public string Path { get; set; } = "";
        public string Method { get; set; } = "";
        public string? OperationId { get; set; }
        public string? Summary { get; set; }
        public string? Description { get; set; }
        public List<string>? Tags { get; set; }
        public List<ParameterInfo>? Parameters { get; set; }
        public List<string>? ResponseCodes { get; set; }
    }

    private class ParameterInfo
    {
        public string Name { get; set; } = "";
        public string In { get; set; } = "";
        public bool Required { get; set; }
        public string Description { get; set; } = "";
        public string Type { get; set; } = "";
    }

    private class GherkinScenario
    {
        public ScenarioType Type { get; set; }
        public string? Feature { get; set; }
        public string Title { get; set; } = "";
        public string Description { get; set; } = "";
        public List<string> Tags { get; set; } = new();
        public List<GherkinStep> Steps { get; set; } = new();
    }

    private class GherkinStep
    {
        public string Type { get; set; } = ""; // Given, When, Then, And, But, Or
        public string Text { get; set; } = "";
    }

    private enum ScenarioType
    {
        Positive,
        Negative,
        EdgeCase
    }
}