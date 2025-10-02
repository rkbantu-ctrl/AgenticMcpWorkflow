namespace AgenticMcpWorkflow.Common;

/// <summary>
/// Interface for workflow state management operations
/// </summary>
public interface IWorkflowStateManager
{
    /// <summary>
    /// Creates a new workflow session
    /// </summary>
    Task<WorkflowSession> CreateWorkflowAsync(WorkflowConfiguration configuration);
    
    /// <summary>
    /// Retrieves a workflow session by ID
    /// </summary>
    Task<WorkflowSession?> GetWorkflowAsync(string workflowId);
    
    /// <summary>
    /// Updates the workflow session state
    /// </summary>
    Task UpdateWorkflowAsync(WorkflowSession session);
    
    /// <summary>
    /// Lists all workflow sessions with optional filtering
    /// </summary>
    Task<IEnumerable<WorkflowSession>> ListWorkflowsAsync(WorkflowStatus? status = null);
    
    /// <summary>
    /// Deletes a workflow session and its artifacts
    /// </summary>
    Task DeleteWorkflowAsync(string workflowId);
}

/// <summary>
/// Interface for file reference management
/// </summary>
public interface IFileReferenceManager
{
    /// <summary>
    /// Creates a file reference for large outputs
    /// </summary>
    Task<FileReference> CreateFileReferenceAsync(string workflowId, string content, string fileName, string contentType = "text/plain");
    
    /// <summary>
    /// Retrieves file content by reference
    /// </summary>
    Task<string?> GetFileContentAsync(string fileReferenceId);
    
    /// <summary>
    /// Lists all file references for a workflow
    /// </summary>
    Task<IEnumerable<FileReference>> GetWorkflowFilesAsync(string workflowId);
    
    /// <summary>
    /// Deletes a file reference and its content
    /// </summary>
    Task DeleteFileReferenceAsync(string fileReferenceId);
}

/// <summary>
/// Interface for workflow execution tracking
/// </summary>
public interface IWorkflowExecutionTracker
{
    /// <summary>
    /// Records the start of a workflow step
    /// </summary>
    Task StartStepAsync(string workflowId, string stepName, Dictionary<string, object>? parameters = null);
    
    /// <summary>
    /// Records the completion of a workflow step
    /// </summary>
    Task CompleteStepAsync(string workflowId, string stepName, object? result = null);
    
    /// <summary>
    /// Records a workflow step failure
    /// </summary>
    Task FailStepAsync(string workflowId, string stepName, string errorMessage, Exception? exception = null);
    
    /// <summary>
    /// Gets the execution history for a workflow
    /// </summary>
    Task<IEnumerable<WorkflowStepExecution>> GetExecutionHistoryAsync(string workflowId);
}