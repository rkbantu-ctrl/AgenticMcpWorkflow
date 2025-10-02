using Microsoft.Extensions.Logging;

namespace AgenticMcpWorkflow.Common;

/// <summary>
/// In-memory implementation of workflow execution tracker
/// </summary>
public class InMemoryWorkflowExecutionTracker : IWorkflowExecutionTracker
{
    private readonly Dictionary<string, List<WorkflowStepExecution>> _executions = new();
    private readonly ILogger<InMemoryWorkflowExecutionTracker> _logger;

    public InMemoryWorkflowExecutionTracker(ILogger<InMemoryWorkflowExecutionTracker> logger)
    {
        _logger = logger;
    }

    public Task StartStepAsync(string workflowId, string stepName, Dictionary<string, object>? parameters = null)
    {
        var execution = new WorkflowStepExecution
        {
            Id = Guid.NewGuid().ToString("N"),
            WorkflowId = workflowId,
            StepName = stepName,
            Status = WorkflowStepStatus.InProgress,
            StartedAt = DateTime.UtcNow,
            Parameters = parameters ?? new Dictionary<string, object>()
        };

        if (!_executions.ContainsKey(workflowId))
        {
            _executions[workflowId] = new List<WorkflowStepExecution>();
        }

        _executions[workflowId].Add(execution);
        
        _logger.LogInformation("Started workflow step: {StepName} for workflow: {WorkflowId}", 
            stepName, workflowId);
        
        return Task.CompletedTask;
    }

    public Task CompleteStepAsync(string workflowId, string stepName, object? result = null)
    {
        var execution = GetCurrentStepExecution(workflowId, stepName);
        if (execution != null)
        {
            execution.Status = WorkflowStepStatus.Completed;
            execution.CompletedAt = DateTime.UtcNow;
            execution.Result = result;
            
            _logger.LogInformation("Completed workflow step: {StepName} for workflow: {WorkflowId} in {Duration}ms", 
                stepName, workflowId, execution.Duration?.TotalMilliseconds);
        }
        
        return Task.CompletedTask;
    }

    public Task FailStepAsync(string workflowId, string stepName, string errorMessage, Exception? exception = null)
    {
        var execution = GetCurrentStepExecution(workflowId, stepName);
        if (execution != null)
        {
            execution.Status = WorkflowStepStatus.Failed;
            execution.CompletedAt = DateTime.UtcNow;
            execution.ErrorMessage = errorMessage;
            execution.Exception = exception;
            
            _logger.LogError(exception, "Failed workflow step: {StepName} for workflow: {WorkflowId} - {ErrorMessage}", 
                stepName, workflowId, errorMessage);
        }
        
        return Task.CompletedTask;
    }

    public Task<IEnumerable<WorkflowStepExecution>> GetExecutionHistoryAsync(string workflowId)
    {
        if (_executions.TryGetValue(workflowId, out var executions))
        {
            return Task.FromResult(executions.OrderBy(e => e.StartedAt).AsEnumerable());
        }
        
        return Task.FromResult(Enumerable.Empty<WorkflowStepExecution>());
    }

    private WorkflowStepExecution? GetCurrentStepExecution(string workflowId, string stepName)
    {
        if (_executions.TryGetValue(workflowId, out var executions))
        {
            return executions
                .Where(e => e.StepName == stepName && e.Status == WorkflowStepStatus.InProgress)
                .OrderByDescending(e => e.StartedAt)
                .FirstOrDefault();
        }
        
        return null;
    }
}

/// <summary>
/// Enhanced workflow utilities with logging and error handling
/// </summary>
public static class WorkflowLoggingUtilities
{
    /// <summary>
    /// Creates a structured log entry for workflow operations
    /// </summary>
    public static void LogWorkflowOperation(ILogger logger, string workflowId, string operation, 
        Dictionary<string, object>? parameters = null, Exception? exception = null)
    {
        using var scope = logger.BeginScope(new Dictionary<string, object>
        {
            ["WorkflowId"] = workflowId,
            ["Operation"] = operation
        });

        if (exception != null)
        {
            logger.LogError(exception, "Workflow operation failed: {Operation} for {WorkflowId}", 
                operation, workflowId);
        }
        else
        {
            logger.LogInformation("Workflow operation: {Operation} for {WorkflowId}", 
                operation, workflowId);
        }
    }

    /// <summary>
    /// Validates tool parameters and returns validation result
    /// </summary>
    public static McpToolResult ValidateParameters(Dictionary<string, object> requiredParams, 
        Dictionary<string, object> providedParams)
    {
        var missingParams = new List<string>();
        
        foreach (var required in requiredParams)
        {
            if (!providedParams.ContainsKey(required.Key) || 
                providedParams[required.Key] == null ||
                (providedParams[required.Key] is string str && string.IsNullOrWhiteSpace(str)))
            {
                missingParams.Add(required.Key);
            }
        }

        if (missingParams.Any())
        {
            return McpToolResult.CreateError(
                $"Missing required parameters: {string.Join(", ", missingParams)}", 
                "MISSING_PARAMETERS");
        }

        return McpToolResult.CreateSuccess();
    }

    /// <summary>
    /// Safely executes a workflow operation with error handling and logging
    /// </summary>
    public static async Task<McpToolResult> ExecuteSafelyAsync(
        string workflowId, 
        string operation,
        Func<Task<McpToolResult>> action,
        ILogger logger,
        IWorkflowExecutionTracker? tracker = null)
    {
        try
        {
            if (tracker != null)
            {
                await tracker.StartStepAsync(workflowId, operation);
            }

            LogWorkflowOperation(logger, workflowId, $"Starting {operation}");
            
            var result = await action();
            
            if (result.Success)
            {
                LogWorkflowOperation(logger, workflowId, $"Completed {operation}");
                
                if (tracker != null)
                {
                    await tracker.CompleteStepAsync(workflowId, operation, result);
                }
            }
            else
            {
                LogWorkflowOperation(logger, workflowId, $"Failed {operation}");
                
                if (tracker != null)
                {
                    await tracker.FailStepAsync(workflowId, operation, result.ErrorMessage ?? "Unknown error");
                }
            }
            
            return result;
        }
        catch (Exception ex)
        {
            var errorMessage = $"Exception in {operation}: {ex.Message}";
            LogWorkflowOperation(logger, workflowId, operation, exception: ex);
            
            if (tracker != null)
            {
                await tracker.FailStepAsync(workflowId, operation, errorMessage, ex);
            }
            
            return McpToolResult.CreateError(errorMessage, "EXECUTION_EXCEPTION");
        }
    }
}