namespace AgenticMcpWorkflow.Common;

/// <summary>
/// Represents the configuration for a workflow execution
/// </summary>
public class WorkflowConfiguration
{
    public string WorkflowId { get; set; } = string.Empty;
    public string OpenApiContractPath { get; set; } = string.Empty;
    public string OutputDirectory { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public WorkflowOptions Options { get; set; } = new();
}

/// <summary>
/// Options for workflow execution
/// </summary>
public class WorkflowOptions
{
    public bool GeneratePositiveScenarios { get; set; } = true;
    public bool GenerateNegativeScenarios { get; set; } = true;
    public bool GenerateEdgeCaseScenarios { get; set; } = true;
    public bool GenerateAcceptanceTests { get; set; } = true;
    public bool GenerateIntegrationTests { get; set; } = true;
    public bool GenerateLiveTests { get; set; } = false;
    public bool RunTests { get; set; } = true;
    public bool GenerateReports { get; set; } = true;
}

/// <summary>
/// Represents the status of a workflow execution
/// </summary>
public enum WorkflowStatus
{
    Created,
    InProgress,
    Completed,
    Failed,
    Cancelled
}

/// <summary>
/// Represents a workflow execution result
/// </summary>
public class WorkflowResult
{
    public string WorkflowId { get; set; } = string.Empty;
    public WorkflowStatus Status { get; set; }
    public DateTime StartTime { get; set; }
    public DateTime? EndTime { get; set; }
    public TimeSpan? Duration => EndTime?.Subtract(StartTime);
    public string? ErrorMessage { get; set; }
    public Dictionary<string, object> Outputs { get; set; } = new();
    public List<string> GeneratedFiles { get; set; } = new();
}