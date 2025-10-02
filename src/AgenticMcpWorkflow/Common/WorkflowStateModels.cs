namespace AgenticMcpWorkflow.Common;

/// <summary>
/// Extended workflow session model with state management
/// </summary>
public class WorkflowSession
{
    public string Id { get; set; } = string.Empty;
    public WorkflowConfiguration Configuration { get; set; } = new();
    public WorkflowStatus Status { get; set; } = WorkflowStatus.Created;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public string? ErrorMessage { get; set; }
    public string? CurrentStep { get; set; }
    public int CompletedSteps { get; set; } = 0;
    public int TotalSteps { get; set; } = 0;
    public Dictionary<string, object> State { get; set; } = new();
    public List<string> GeneratedFiles { get; set; } = new();
    public List<FileReference> FileReferences { get; set; } = new();
    public WorkflowMetrics Metrics { get; set; } = new();
}

/// <summary>
/// Represents a reference to a file generated during workflow execution
/// </summary>
public class FileReference
{
    public string Id { get; set; } = string.Empty;
    public string WorkflowId { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
    public string FilePath { get; set; } = string.Empty;
    public string ContentType { get; set; } = "text/plain";
    public long Size { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public string Category { get; set; } = string.Empty; // e.g., "gherkin", "test-code", "report"
    public Dictionary<string, object> Metadata { get; set; } = new();
}

/// <summary>
/// Represents the execution of a single workflow step
/// </summary>
public class WorkflowStepExecution
{
    public string Id { get; set; } = string.Empty;
    public string WorkflowId { get; set; } = string.Empty;
    public string StepName { get; set; } = string.Empty;
    public WorkflowStepStatus Status { get; set; } = WorkflowStepStatus.NotStarted;
    public DateTime? StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public TimeSpan? Duration => CompletedAt?.Subtract(StartedAt ?? DateTime.UtcNow);
    public Dictionary<string, object> Parameters { get; set; } = new();
    public object? Result { get; set; }
    public string? ErrorMessage { get; set; }
    public Exception? Exception { get; set; }
}

/// <summary>
/// Status of individual workflow steps
/// </summary>
public enum WorkflowStepStatus
{
    NotStarted,
    InProgress,
    Completed,
    Failed,
    Skipped
}

/// <summary>
/// Workflow execution metrics
/// </summary>
public class WorkflowMetrics
{
    public TimeSpan? TotalExecutionTime { get; set; }
    public int ApiEndpointsProcessed { get; set; }
    public int GherkinScenariosGenerated { get; set; }
    public int TestFilesGenerated { get; set; }
    public int TestsExecuted { get; set; }
    public int TestsPassed { get; set; }
    public int TestsFailed { get; set; }
    public double? TestCoverage { get; set; }
    public Dictionary<string, object> AdditionalMetrics { get; set; } = new();
}

/// <summary>
/// MCP tool execution result with enhanced error handling
/// </summary>
public class McpToolResult
{
    public bool Success { get; set; }
    public object? Data { get; set; }
    public string? Message { get; set; }
    public string? ErrorMessage { get; set; }
    public string? ErrorCode { get; set; }
    public Dictionary<string, object> Metadata { get; set; } = new();
    public List<FileReference> GeneratedFiles { get; set; } = new();
    
    public static McpToolResult CreateSuccess(object? data = null, string? message = null)
    {
        return new McpToolResult
        {
            Success = true,
            Data = data,
            Message = message
        };
    }
    
    public static McpToolResult CreateError(string errorMessage, string? errorCode = null)
    {
        return new McpToolResult
        {
            Success = false,
            ErrorMessage = errorMessage,
            ErrorCode = errorCode
        };
    }
}