using System.ComponentModel;
using ModelContextProtocol.Server;
using AgenticMcpWorkflow.Common;
using Microsoft.Extensions.DependencyInjection;

namespace AgenticMcpWorkflow.WorkflowTools;

/// <summary>
/// Workflow Management Tools - Core workflow orchestration and management
/// </summary>
[McpServerToolType]
public static class WorkflowManagementTools
{
    private static IServiceProvider? _serviceProvider;

    // Static initialization method to inject dependencies
    public static void Initialize(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }

    [McpServerTool, Description("Initialize a new workflow with configuration")]
    public static async Task<string> CreateWorkflow(
        [Description("Unique identifier for the workflow")] string workflowId,
        [Description("Path to the OpenAPI contract file")] string openApiPath,
        [Description("Output directory for workflow results")] string outputDirectory = "",
        [Description("Generate positive test scenarios")] bool generatePositiveScenarios = true,
        [Description("Generate negative test scenarios")] bool generateNegativeScenarios = true,
        [Description("Generate edge case scenarios")] bool generateEdgeCaseScenarios = true,
        [Description("Generate acceptance tests")] bool generateAcceptanceTests = true,
        [Description("Generate integration tests")] bool generateIntegrationTests = true,
        [Description("Run tests after generation")] bool runTests = true,
        [Description("Generate reports")] bool generateReports = true)
    {
        var tool = new WorkflowManagementTool(_serviceProvider!);
        return await tool.CreateWorkflowAsync(workflowId, openApiPath, outputDirectory, 
            generatePositiveScenarios, generateNegativeScenarios, generateEdgeCaseScenarios,
            generateAcceptanceTests, generateIntegrationTests, runTests, generateReports);
    }

    [McpServerTool, Description("Check the execution status of a workflow")]
    public static async Task<string> GetWorkflowStatus(
        [Description("Unique identifier for the workflow")] string workflowId)
    {
        var tool = new WorkflowManagementTool(_serviceProvider!);
        return await tool.GetWorkflowStatusAsync(workflowId);
    }

    [McpServerTool, Description("List all active and completed workflows")]
    public static async Task<string> ListWorkflows(
        [Description("Filter by workflow status (optional)")] string status = "")
    {
        var tool = new WorkflowManagementTool(_serviceProvider!);
        return await tool.ListWorkflowsAsync(status);
    }

    [McpServerTool, Description("Delete a workflow and its artifacts")]
    public static async Task<string> DeleteWorkflow(
        [Description("Unique identifier for the workflow")] string workflowId)
    {
        var tool = new WorkflowManagementTool(_serviceProvider!);
        return await tool.DeleteWorkflowAsync(workflowId);
    }

    [McpServerTool, Description("Get workflow execution history and logs")]
    public static async Task<string> GetWorkflowExecutionHistory(
        [Description("Unique identifier for the workflow")] string workflowId)
    {
        var tool = new WorkflowManagementTool(_serviceProvider!);
        return await tool.GetExecutionHistoryAsync(workflowId);
    }
}

/// <summary>
/// Implementation class for workflow management operations
/// </summary>
internal class WorkflowManagementTool : WorkflowToolBase
{
    public WorkflowManagementTool(IServiceProvider serviceProvider) : base(serviceProvider)
    {
    }

    public async Task<string> CreateWorkflowAsync(string workflowId, string openApiPath, string outputDirectory,
        bool generatePositiveScenarios, bool generateNegativeScenarios, bool generateEdgeCaseScenarios,
        bool generateAcceptanceTests, bool generateIntegrationTests, bool runTests, bool generateReports)
    {
        return await ExecuteToolAsync(workflowId, "CreateWorkflow", async () =>
        {
            // Validate parameters
            var parameters = CreateParametersDictionary(
                ("workflowId", workflowId),
                ("openApiPath", openApiPath)
            );

            var validation = ValidateRequiredParameters(parameters, "workflowId", "openApiPath");
            if (!validation.IsValid)
                return validation.ToMcpToolResult();

            // Validate OpenAPI file exists
            var fileValidation = WorkflowValidation.ValidateFilePath("openApiPath", openApiPath, true, ".json", ".yaml", ".yml");
            if (!fileValidation.IsValid)
                return fileValidation.ToMcpToolResult();

            // Create output directory if not specified
            if (string.IsNullOrWhiteSpace(outputDirectory))
            {
                outputDirectory = ToolHelpers.CreateTimestampedDirectory(
                    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "AgenticWorkflows"),
                    $"workflow_{workflowId}");
            }

            var dirValidation = WorkflowValidation.ValidateDirectoryPath("outputDirectory", outputDirectory, true);
            if (!dirValidation.IsValid)
                return dirValidation.ToMcpToolResult();

            // Create workflow configuration
            var configuration = new WorkflowConfiguration
            {
                WorkflowId = workflowId,
                OpenApiContractPath = openApiPath,
                OutputDirectory = outputDirectory,
                Options = new WorkflowOptions
                {
                    GeneratePositiveScenarios = generatePositiveScenarios,
                    GenerateNegativeScenarios = generateNegativeScenarios,
                    GenerateEdgeCaseScenarios = generateEdgeCaseScenarios,
                    GenerateAcceptanceTests = generateAcceptanceTests,
                    GenerateIntegrationTests = generateIntegrationTests,
                    RunTests = runTests,
                    GenerateReports = generateReports
                }
            };

            // Validate configuration
            var configValidation = WorkflowValidation.ValidateWorkflowConfiguration(configuration);
            if (!configValidation.IsValid)
                return configValidation.ToMcpToolResult();

            // Create workflow session
            var session = await StateManager.CreateWorkflowAsync(configuration);

            // Update workflow status
            await UpdateWorkflowStatusAsync(workflowId, WorkflowStatus.Created, "Workflow Created");

            return McpToolResult.CreateSuccess(new
            {
                workflowId = session.Id,
                status = session.Status.ToString(),
                configuration = session.Configuration,
                outputDirectory = session.Configuration.OutputDirectory,
                createdAt = session.CreatedAt,
                estimatedSteps = session.TotalSteps
            }, $"Workflow '{workflowId}' created successfully");
        });
    }

    public async Task<string> GetWorkflowStatusAsync(string workflowId)
    {
        return await ExecuteToolAsync(workflowId, "GetWorkflowStatus", async () =>
        {
            var parameters = CreateParametersDictionary(("workflowId", workflowId));
            var validation = ValidateRequiredParameters(parameters, "workflowId");
            if (!validation.IsValid)
                return validation.ToMcpToolResult();

            var workflow = await StateManager.GetWorkflowAsync(workflowId);
            if (workflow == null)
                throw new WorkflowNotFoundException(workflowId);

            var executionHistory = await ExecutionTracker.GetExecutionHistoryAsync(workflowId);
            var latestStep = executionHistory.OrderByDescending(e => e.StartedAt).FirstOrDefault();

            var progressPercentage = workflow.TotalSteps > 0 
                ? Math.Round((double)workflow.CompletedSteps / workflow.TotalSteps * 100, 1)
                : 0;

            return McpToolResult.CreateSuccess(new
            {
                workflowId = workflow.Id,
                status = workflow.Status.ToString(),
                currentStep = workflow.CurrentStep,
                progress = new
                {
                    completedSteps = workflow.CompletedSteps,
                    totalSteps = workflow.TotalSteps,
                    percentage = progressPercentage
                },
                timing = new
                {
                    createdAt = workflow.CreatedAt,
                    startedAt = workflow.StartedAt,
                    completedAt = workflow.CompletedAt,
                    duration = workflow.CompletedAt.HasValue && workflow.StartedAt.HasValue
                        ? workflow.CompletedAt.Value.Subtract(workflow.StartedAt.Value).ToString(@"hh\:mm\:ss")
                        : null
                },
                latestStep = latestStep != null ? new
                {
                    stepName = latestStep.StepName,
                    status = latestStep.Status.ToString(),
                    startedAt = latestStep.StartedAt,
                    duration = latestStep.Duration?.ToString(@"hh\:mm\:ss")
                } : null,
                metrics = workflow.Metrics,
                generatedFiles = workflow.GeneratedFiles.Count,
                errorMessage = workflow.ErrorMessage
            });
        });
    }

    public async Task<string> ListWorkflowsAsync(string status)
    {
        return await ExecuteToolAsync("", "ListWorkflows", async () =>
        {
            WorkflowStatus? statusFilter = null;
            if (!string.IsNullOrWhiteSpace(status))
            {
                if (!Enum.TryParse<WorkflowStatus>(status, true, out var parsedStatus))
                {
                    return McpToolResult.CreateError($"Invalid status filter: {status}. Valid values: {string.Join(", ", Enum.GetNames<WorkflowStatus>())}", "INVALID_STATUS");
                }
                statusFilter = parsedStatus;
            }

            var workflows = await StateManager.ListWorkflowsAsync(statusFilter);
            var workflowList = workflows.Select(w => new
            {
                workflowId = w.Id,
                status = w.Status.ToString(),
                currentStep = w.CurrentStep,
                createdAt = w.CreatedAt,
                startedAt = w.StartedAt,
                completedAt = w.CompletedAt,
                duration = w.CompletedAt.HasValue && w.StartedAt.HasValue
                    ? w.CompletedAt.Value.Subtract(w.StartedAt.Value).ToString(@"hh\:mm\:ss")
                    : null,
                progress = w.TotalSteps > 0 ? Math.Round((double)w.CompletedSteps / w.TotalSteps * 100, 1) : 0,
                outputDirectory = w.Configuration.OutputDirectory,
                generatedFiles = w.GeneratedFiles.Count
            }).ToList();

            return McpToolResult.CreateSuccess(new
            {
                totalWorkflows = workflowList.Count,
                statusFilter = statusFilter?.ToString(),
                workflows = workflowList
            }, $"Found {workflowList.Count} workflows");
        });
    }

    public async Task<string> DeleteWorkflowAsync(string workflowId)
    {
        return await ExecuteToolAsync(workflowId, "DeleteWorkflow", async () =>
        {
            var parameters = CreateParametersDictionary(("workflowId", workflowId));
            var validation = ValidateRequiredParameters(parameters, "workflowId");
            if (!validation.IsValid)
                return validation.ToMcpToolResult();

            var workflow = await StateManager.GetWorkflowAsync(workflowId);
            if (workflow == null)
                throw new WorkflowNotFoundException(workflowId);

            // Delete file references
            var files = await FileManager.GetWorkflowFilesAsync(workflowId);
            foreach (var file in files)
            {
                await FileManager.DeleteFileReferenceAsync(file.Id);
            }

            // Delete workflow
            await StateManager.DeleteWorkflowAsync(workflowId);

            return McpToolResult.CreateSuccess(new
            {
                workflowId = workflowId,
                deletedFiles = files.Count()
            }, $"Workflow '{workflowId}' and {files.Count()} associated files deleted successfully");
        });
    }

    public async Task<string> GetExecutionHistoryAsync(string workflowId)
    {
        return await ExecuteToolAsync(workflowId, "GetExecutionHistory", async () =>
        {
            var parameters = CreateParametersDictionary(("workflowId", workflowId));
            var validation = ValidateRequiredParameters(parameters, "workflowId");
            if (!validation.IsValid)
                return validation.ToMcpToolResult();

            var workflow = await StateManager.GetWorkflowAsync(workflowId);
            if (workflow == null)
                throw new WorkflowNotFoundException(workflowId);

            var executionHistory = await ExecutionTracker.GetExecutionHistoryAsync(workflowId);
            var steps = executionHistory.Select(e => new
            {
                stepName = e.StepName,
                status = e.Status.ToString(),
                startedAt = e.StartedAt,
                completedAt = e.CompletedAt,
                duration = e.Duration?.ToString(@"hh\:mm\:ss"),
                parameters = e.Parameters,
                errorMessage = e.ErrorMessage
            }).ToList();

            return McpToolResult.CreateSuccess(new
            {
                workflowId = workflowId,
                totalSteps = steps.Count,
                executionHistory = steps
            }, $"Retrieved execution history with {steps.Count} steps");
        });
    }
}