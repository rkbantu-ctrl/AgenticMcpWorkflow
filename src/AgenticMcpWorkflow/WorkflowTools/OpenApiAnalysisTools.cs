using System.ComponentModel;
using ModelContextProtocol.Server;
using AgenticMcpWorkflow.Common;
using Microsoft.Extensions.DependencyInjection;
using System.Text.Json;

namespace AgenticMcpWorkflow.WorkflowTools;

/// <summary>
/// OpenAPI Analysis Tools - Parse and analyze OpenAPI specifications
/// </summary>
[McpServerToolType]
public static class OpenApiAnalysisTools
{
    private static IServiceProvider? _serviceProvider;

    public static void Initialize(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }

    [McpServerTool, Description("Parse and validate an OpenAPI contract file")]
    public static async Task<string> ParseOpenApiContract(
        [Description("Path to the OpenAPI contract file")] string filePath)
    {
        var tool = new OpenApiAnalysisTool(_serviceProvider!);
        return await tool.ParseOpenApiContractAsync(filePath);
    }

    [McpServerTool, Description("Extract API endpoints and operations from OpenAPI specification")]
    public static async Task<string> ExtractEndpoints(
        [Description("Path to the OpenAPI contract file")] string filePath)
    {
        var tool = new OpenApiAnalysisTool(_serviceProvider!);
        return await tool.ExtractEndpointsAsync(filePath);
    }

    [McpServerTool, Description("Generate API overview and statistics")]
    public static async Task<string> GetApiSummary(
        [Description("Path to the OpenAPI contract file")] string filePath)
    {
        var tool = new OpenApiAnalysisTool(_serviceProvider!);
        return await tool.GetApiSummaryAsync(filePath);
    }

    [McpServerTool, Description("Validate OpenAPI specification structure and syntax")]
    public static async Task<string> ValidateOpenApiSpec(
        [Description("Path to the OpenAPI contract file")] string filePath)
    {
        var tool = new OpenApiAnalysisTool(_serviceProvider!);
        return await tool.ValidateOpenApiSpecAsync(filePath);
    }
}

/// <summary>
/// Implementation class for OpenAPI analysis operations
/// </summary>
internal class OpenApiAnalysisTool : WorkflowToolBase
{
    public OpenApiAnalysisTool(IServiceProvider serviceProvider) : base(serviceProvider)
    {
    }

    public async Task<string> ParseOpenApiContractAsync(string filePath)
    {
        return await ExecuteToolAsync("", "ParseOpenApiContract", async () =>
        {
            var parameters = CreateParametersDictionary(("filePath", filePath));
            var validation = ValidateRequiredParameters(parameters, "filePath");
            if (!validation.IsValid)
                return validation.ToMcpToolResult();

            var fileValidation = WorkflowValidation.ValidateFilePath("filePath", filePath, true, ".json", ".yaml", ".yml");
            if (!fileValidation.IsValid)
                return fileValidation.ToMcpToolResult();

            try
            {
                var content = await File.ReadAllTextAsync(filePath);
                var jsonDocument = JsonDocument.Parse(content);
                var root = jsonDocument.RootElement;

                // Basic OpenAPI structure validation
                var apiInfo = ExtractBasicApiInfo(root);
                
                return McpToolResult.CreateSuccess(new
                {
                    filePath = filePath,
                    fileSize = content.Length,
                    format = Path.GetExtension(filePath).ToLowerInvariant(),
                    openApiVersion = apiInfo.OpenApiVersion,
                    info = apiInfo.Info,
                    isValid = true,
                    parseTime = DateTime.UtcNow
                }, "OpenAPI contract parsed successfully");
            }
            catch (JsonException ex)
            {
                throw new OpenApiParsingException(filePath, $"JSON parsing error: {ex.Message}");
            }
            catch (Exception ex)
            {
                throw new OpenApiParsingException(filePath, $"Parsing error: {ex.Message}");
            }
        });
    }

    public async Task<string> ExtractEndpointsAsync(string filePath)
    {
        return await ExecuteToolAsync("", "ExtractEndpoints", async () =>
        {
            var parameters = CreateParametersDictionary(("filePath", filePath));
            var validation = ValidateRequiredParameters(parameters, "filePath");
            if (!validation.IsValid)
                return validation.ToMcpToolResult();

            var fileValidation = WorkflowValidation.ValidateFilePath("filePath", filePath, true, ".json", ".yaml", ".yml");
            if (!fileValidation.IsValid)
                return fileValidation.ToMcpToolResult();

            try
            {
                var content = await File.ReadAllTextAsync(filePath);
                var jsonDocument = JsonDocument.Parse(content);
                var root = jsonDocument.RootElement;

                var endpoints = ExtractApiEndpoints(root);

                return McpToolResult.CreateSuccess(new
                {
                    filePath = filePath,
                    totalEndpoints = endpoints.Count,
                    endpointsByMethod = endpoints.GroupBy(e => e.Method)
                        .ToDictionary(g => g.Key, g => g.Count()),
                    endpoints = endpoints.Select(e => new
                    {
                        path = e.Path,
                        method = e.Method,
                        operationId = e.OperationId,
                        summary = e.Summary,
                        description = e.Description,
                        tags = e.Tags,
                        parameters = e.Parameters?.Count ?? 0,
                        responses = e.Responses?.Count ?? 0
                    })
                }, $"Extracted {endpoints.Count} API endpoints");
            }
            catch (JsonException ex)
            {
                throw new OpenApiParsingException(filePath, $"JSON parsing error: {ex.Message}");
            }
            catch (Exception ex)
            {
                throw new OpenApiParsingException(filePath, $"Endpoint extraction error: {ex.Message}");
            }
        });
    }

    public async Task<string> GetApiSummaryAsync(string filePath)
    {
        return await ExecuteToolAsync("", "GetApiSummary", async () =>
        {
            var parameters = CreateParametersDictionary(("filePath", filePath));
            var validation = ValidateRequiredParameters(parameters, "filePath");
            if (!validation.IsValid)
                return validation.ToMcpToolResult();

            var fileValidation = WorkflowValidation.ValidateFilePath("filePath", filePath, true, ".json", ".yaml", ".yml");
            if (!fileValidation.IsValid)
                return fileValidation.ToMcpToolResult();

            try
            {
                var content = await File.ReadAllTextAsync(filePath);
                var jsonDocument = JsonDocument.Parse(content);
                var root = jsonDocument.RootElement;

                var apiInfo = ExtractBasicApiInfo(root);
                var endpoints = ExtractApiEndpoints(root);
                var schemas = ExtractSchemas(root);

                var summary = new
                {
                    apiInfo = apiInfo,
                    statistics = new
                    {
                        totalEndpoints = endpoints.Count,
                        endpointsByMethod = endpoints.GroupBy(e => e.Method)
                            .ToDictionary(g => g.Key, g => g.Count()),
                        uniquePaths = endpoints.Select(e => e.Path).Distinct().Count(),
                        totalSchemas = schemas.Count,
                        taggedEndpoints = endpoints.Where(e => e.Tags?.Any() == true).Count(),
                        documentedEndpoints = endpoints.Where(e => !string.IsNullOrEmpty(e.Description)).Count()
                    },
                    complexity = new
                    {
                        averageParametersPerEndpoint = endpoints.Any() 
                            ? Math.Round(endpoints.Average(e => e.Parameters?.Count ?? 0), 1) 
                            : 0,
                        averageResponsesPerEndpoint = endpoints.Any() 
                            ? Math.Round(endpoints.Average(e => e.Responses?.Count ?? 0), 1) 
                            : 0,
                        maxPathDepth = endpoints.Any() 
                            ? endpoints.Max(e => e.Path.Split('/').Length - 1) 
                            : 0
                    },
                    coverage = new
                    {
                        documentationCoverage = endpoints.Any() 
                            ? Math.Round((double)endpoints.Count(e => !string.IsNullOrEmpty(e.Description)) / endpoints.Count * 100, 1)
                            : 0,
                        tagCoverage = endpoints.Any() 
                            ? Math.Round((double)endpoints.Count(e => e.Tags?.Any() == true) / endpoints.Count * 100, 1)
                            : 0
                    }
                };

                return McpToolResult.CreateSuccess(summary, $"API summary generated for {apiInfo.Info?.Title ?? "Unknown API"}");
            }
            catch (JsonException ex)
            {
                throw new OpenApiParsingException(filePath, $"JSON parsing error: {ex.Message}");
            }
            catch (Exception ex)
            {
                throw new OpenApiParsingException(filePath, $"Summary generation error: {ex.Message}");
            }
        });
    }

    public async Task<string> ValidateOpenApiSpecAsync(string filePath)
    {
        return await ExecuteToolAsync("", "ValidateOpenApiSpec", async () =>
        {
            var parameters = CreateParametersDictionary(("filePath", filePath));
            var validation = ValidateRequiredParameters(parameters, "filePath");
            if (!validation.IsValid)
                return validation.ToMcpToolResult();

            var fileValidation = WorkflowValidation.ValidateFilePath("filePath", filePath, true, ".json", ".yaml", ".yml");
            if (!fileValidation.IsValid)
                return fileValidation.ToMcpToolResult();

            try
            {
                var content = await File.ReadAllTextAsync(filePath);
                var jsonDocument = JsonDocument.Parse(content);
                var root = jsonDocument.RootElement;

                var validationIssues = ValidateOpenApiStructure(root);
                var isValid = !validationIssues.Any(i => i.Severity == "error");

                return McpToolResult.CreateSuccess(new
                {
                    filePath = filePath,
                    isValid = isValid,
                    validationResult = new
                    {
                        errors = validationIssues.Where(i => i.Severity == "error").ToList(),
                        warnings = validationIssues.Where(i => i.Severity == "warning").ToList(),
                        totalIssues = validationIssues.Count
                    }
                }, isValid ? "OpenAPI specification is valid" : $"OpenAPI specification has validation issues");
            }
            catch (JsonException ex)
            {
                return McpToolResult.CreateError($"JSON parsing error: {ex.Message}", "JSON_PARSE_ERROR");
            }
            catch (Exception ex)
            {
                return McpToolResult.CreateError($"Validation error: {ex.Message}", "VALIDATION_ERROR");
            }
        });
    }

    private static ApiInfo ExtractBasicApiInfo(JsonElement root)
    {
        var apiInfo = new ApiInfo();

        if (root.TryGetProperty("openapi", out var openApiElement))
        {
            apiInfo.OpenApiVersion = openApiElement.GetString();
        }
        else if (root.TryGetProperty("swagger", out var swaggerElement))
        {
            apiInfo.OpenApiVersion = $"swagger-{swaggerElement.GetString()}";
        }

        if (root.TryGetProperty("info", out var infoElement))
        {
            apiInfo.Info = new ApiInfoDetails
            {
                Title = infoElement.TryGetProperty("title", out var title) ? title.GetString() : null,
                Version = infoElement.TryGetProperty("version", out var version) ? version.GetString() : null,
                Description = infoElement.TryGetProperty("description", out var desc) ? desc.GetString() : null
            };
        }

        return apiInfo;
    }

    private static List<ApiEndpoint> ExtractApiEndpoints(JsonElement root)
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
                        endpoint.Parameters = parameters.EnumerateArray().ToList();
                    }

                    if (operation.TryGetProperty("responses", out var responses) && responses.ValueKind == JsonValueKind.Object)
                    {
                        endpoint.Responses = responses.EnumerateObject().ToList();
                    }

                    endpoints.Add(endpoint);
                }
            }
        }

        return endpoints;
    }

    private static List<string> ExtractSchemas(JsonElement root)
    {
        var schemas = new List<string>();

        // Try OpenAPI 3.x format
        if (root.TryGetProperty("components", out var components) &&
            components.TryGetProperty("schemas", out var schemasElement))
        {
            schemas.AddRange(schemasElement.EnumerateObject().Select(s => s.Name));
        }
        // Try Swagger 2.x format
        else if (root.TryGetProperty("definitions", out var definitions))
        {
            schemas.AddRange(definitions.EnumerateObject().Select(d => d.Name));
        }

        return schemas;
    }

    private static List<ValidationIssue> ValidateOpenApiStructure(JsonElement root)
    {
        var issues = new List<ValidationIssue>();

        // Check for required fields
        if (!root.TryGetProperty("openapi", out _) && !root.TryGetProperty("swagger", out _))
        {
            issues.Add(new ValidationIssue("error", "Missing 'openapi' or 'swagger' version field"));
        }

        if (!root.TryGetProperty("info", out var info))
        {
            issues.Add(new ValidationIssue("error", "Missing required 'info' section"));
        }
        else
        {
            if (!info.TryGetProperty("title", out _))
                issues.Add(new ValidationIssue("error", "Missing required 'info.title' field"));
            
            if (!info.TryGetProperty("version", out _))
                issues.Add(new ValidationIssue("error", "Missing required 'info.version' field"));
        }

        if (!root.TryGetProperty("paths", out var paths))
        {
            issues.Add(new ValidationIssue("warning", "No 'paths' section found - API has no endpoints"));
        }
        else if (paths.EnumerateObject().Count() == 0)
        {
            issues.Add(new ValidationIssue("warning", "Empty 'paths' section - API has no endpoints"));
        }

        return issues;
    }

    private static bool IsHttpMethod(string method)
    {
        var httpMethods = new[] { "get", "post", "put", "delete", "patch", "head", "options", "trace" };
        return httpMethods.Contains(method.ToLowerInvariant());
    }

    private class ApiInfo
    {
        public string? OpenApiVersion { get; set; }
        public ApiInfoDetails? Info { get; set; }
    }

    private class ApiInfoDetails
    {
        public string? Title { get; set; }
        public string? Version { get; set; }
        public string? Description { get; set; }
    }

    private class ApiEndpoint
    {
        public string Path { get; set; } = "";
        public string Method { get; set; } = "";
        public string? OperationId { get; set; }
        public string? Summary { get; set; }
        public string? Description { get; set; }
        public List<string>? Tags { get; set; }
        public List<JsonElement>? Parameters { get; set; }
        public List<JsonProperty>? Responses { get; set; }
    }

    private class ValidationIssue
    {
        public string Severity { get; set; }
        public string Message { get; set; }

        public ValidationIssue(string severity, string message)
        {
            Severity = severity;
            Message = message;
        }
    }
}