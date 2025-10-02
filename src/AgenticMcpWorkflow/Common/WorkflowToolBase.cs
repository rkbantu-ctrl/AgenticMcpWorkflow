using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace AgenticMcpWorkflow.Common;

/// <summary>
/// Base class for workflow tool implementations with common functionality
/// </summary>
public abstract class WorkflowToolBase
{
    protected readonly ILogger Logger;
    protected readonly IWorkflowStateManager StateManager;
    protected readonly IFileReferenceManager FileManager;
    protected readonly IWorkflowExecutionTracker ExecutionTracker;

    protected WorkflowToolBase(IServiceProvider serviceProvider)
    {
        Logger = serviceProvider.GetRequiredService<ILogger<WorkflowToolBase>>();
        StateManager = serviceProvider.GetRequiredService<IWorkflowStateManager>();
        FileManager = serviceProvider.GetRequiredService<IFileReferenceManager>();
        ExecutionTracker = serviceProvider.GetRequiredService<IWorkflowExecutionTracker>();
    }

    /// <summary>
    /// Executes a tool operation with comprehensive error handling and logging
    /// </summary>
    protected async Task<string> ExecuteToolAsync(string workflowId, string toolName, 
        Func<Task<McpToolResult>> operation, 
        Dictionary<string, object?>? parameters = null)
    {
        try
        {
            // Validate workflow exists if workflowId is provided
            if (!string.IsNullOrEmpty(workflowId))
            {
                var workflow = await StateManager.GetWorkflowAsync(workflowId);
                if (workflow == null)
                {
                    throw new WorkflowNotFoundException(workflowId);
                }
            }

            var result = await WorkflowLoggingUtilities.ExecuteSafelyAsync(
                workflowId, toolName, operation, Logger, ExecutionTracker);

            return SerializeResult(result);
        }
        catch (WorkflowException)
        {
            throw; // Re-throw workflow exceptions as-is
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Unexpected error in tool {ToolName} for workflow {WorkflowId}", 
                toolName, workflowId);
            
            var errorResult = McpToolResult.CreateError(
                $"Unexpected error in {toolName}: {ex.Message}", 
                "UNEXPECTED_ERROR");
            
            return SerializeResult(errorResult);
        }
    }

    /// <summary>
    /// Validates required parameters and returns validation result
    /// </summary>
    protected ValidationResult ValidateRequiredParameters(Dictionary<string, object?> parameters, 
        params string[] requiredParams)
    {
        return WorkflowValidation.ValidateToolParameters(parameters, requiredParams);
    }

    /// <summary>
    /// Creates a parameters dictionary from individual parameter values
    /// </summary>
    protected Dictionary<string, object?> CreateParametersDictionary(params (string key, object? value)[] parameters)
    {
        return parameters.ToDictionary(p => p.key, p => p.value);
    }

    /// <summary>
    /// Serializes tool result to JSON string
    /// </summary>
    protected string SerializeResult(McpToolResult result)
    {
        var options = new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        return JsonSerializer.Serialize(result, options);
    }

    /// <summary>
    /// Creates a file reference and adds it to the workflow
    /// </summary>
    protected async Task<FileReference> CreateAndStoreFileAsync(string workflowId, 
        string content, string fileName, string category = "", string contentType = "text/plain")
    {
        var fileRef = await FileManager.CreateFileReferenceAsync(workflowId, content, fileName, contentType);
        fileRef.Category = category;

        // Update workflow with new file reference
        if (!string.IsNullOrEmpty(workflowId))
        {
            var workflow = await StateManager.GetWorkflowAsync(workflowId);
            if (workflow != null)
            {
                workflow.FileReferences.Add(fileRef);
                workflow.GeneratedFiles.Add(fileRef.FilePath);
                await StateManager.UpdateWorkflowAsync(workflow);
            }
        }

        return fileRef;
    }

    /// <summary>
    /// Updates workflow status and metrics
    /// </summary>
    protected async Task UpdateWorkflowStatusAsync(string workflowId, WorkflowStatus status, 
        string? currentStep = null, Action<WorkflowMetrics>? updateMetrics = null)
    {
        if (string.IsNullOrEmpty(workflowId))
            return;

        var workflow = await StateManager.GetWorkflowAsync(workflowId);
        if (workflow == null)
            return;

        workflow.Status = status;
        
        if (currentStep != null)
            workflow.CurrentStep = currentStep;

        if (status == WorkflowStatus.InProgress && workflow.StartedAt == null)
            workflow.StartedAt = DateTime.UtcNow;
        
        if (status == WorkflowStatus.Completed || status == WorkflowStatus.Failed)
            workflow.CompletedAt = DateTime.UtcNow;

        updateMetrics?.Invoke(workflow.Metrics);

        await StateManager.UpdateWorkflowAsync(workflow);
    }
}

/// <summary>
/// Helper methods for common tool operations
/// </summary>
public static class ToolHelpers
{
    /// <summary>
    /// Extracts string parameter with validation
    /// </summary>
    public static string GetRequiredStringParameter(Dictionary<string, object?> parameters, string key)
    {
        if (!parameters.TryGetValue(key, out var value) || value == null)
            throw new ArgumentException($"Required parameter '{key}' is missing");

        var stringValue = value.ToString();
        if (string.IsNullOrWhiteSpace(stringValue))
            throw new ArgumentException($"Required parameter '{key}' cannot be empty");

        return stringValue;
    }

    /// <summary>
    /// Extracts optional string parameter with default value
    /// </summary>
    public static string GetOptionalStringParameter(Dictionary<string, object?> parameters, string key, string defaultValue = "")
    {
        if (parameters.TryGetValue(key, out var value) && value != null)
        {
            var stringValue = value.ToString();
            return string.IsNullOrWhiteSpace(stringValue) ? defaultValue : stringValue;
        }
        
        return defaultValue;
    }

    /// <summary>
    /// Extracts boolean parameter with default value
    /// </summary>
    public static bool GetBooleanParameter(Dictionary<string, object?> parameters, string key, bool defaultValue = false)
    {
        if (parameters.TryGetValue(key, out var value) && value != null)
        {
            if (value is bool boolValue)
                return boolValue;
            
            if (bool.TryParse(value.ToString(), out var parsedValue))
                return parsedValue;
        }
        
        return defaultValue;
    }

    /// <summary>
    /// Creates a timestamped output directory
    /// </summary>
    public static string CreateTimestampedDirectory(string baseDirectory, string prefix = "workflow")
    {
        var timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
        var directory = Path.Combine(baseDirectory, $"{prefix}_{timestamp}");
        Directory.CreateDirectory(directory);
        return directory;
    }
}