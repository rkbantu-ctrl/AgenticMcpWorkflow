using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace AgenticMcpWorkflow.Common;

/// <summary>
/// In-memory implementation of workflow state manager for development and testing
/// </summary>
public class InMemoryWorkflowStateManager : IWorkflowStateManager
{
    private readonly Dictionary<string, WorkflowSession> _workflows = new();
    private readonly ILogger<InMemoryWorkflowStateManager> _logger;

    public InMemoryWorkflowStateManager(ILogger<InMemoryWorkflowStateManager> logger)
    {
        _logger = logger;
    }

    public Task<WorkflowSession> CreateWorkflowAsync(WorkflowConfiguration configuration)
    {
        var session = new WorkflowSession
        {
            Id = configuration.WorkflowId,
            Configuration = configuration,
            Status = WorkflowStatus.Created,
            CreatedAt = DateTime.UtcNow,
            TotalSteps = CalculateTotalSteps(configuration.Options)
        };

        _workflows[session.Id] = session;
        _logger.LogInformation("Created workflow session: {WorkflowId}", session.Id);
        
        return Task.FromResult(session);
    }

    public Task<WorkflowSession?> GetWorkflowAsync(string workflowId)
    {
        _workflows.TryGetValue(workflowId, out var session);
        return Task.FromResult(session);
    }

    public Task UpdateWorkflowAsync(WorkflowSession session)
    {
        _workflows[session.Id] = session;
        _logger.LogDebug("Updated workflow session: {WorkflowId}, Status: {Status}", 
            session.Id, session.Status);
        return Task.CompletedTask;
    }

    public Task<IEnumerable<WorkflowSession>> ListWorkflowsAsync(WorkflowStatus? status = null)
    {
        var workflows = _workflows.Values.AsEnumerable();
        
        if (status.HasValue)
        {
            workflows = workflows.Where(w => w.Status == status.Value);
        }
        
        var result = workflows.OrderByDescending(w => w.CreatedAt);
        return Task.FromResult<IEnumerable<WorkflowSession>>(result);
    }

    public Task DeleteWorkflowAsync(string workflowId)
    {
        if (_workflows.Remove(workflowId))
        {
            _logger.LogInformation("Deleted workflow session: {WorkflowId}", workflowId);
        }
        
        return Task.CompletedTask;
    }

    private static int CalculateTotalSteps(WorkflowOptions options)
    {
        int steps = 1; // OpenAPI parsing
        
        if (options.GeneratePositiveScenarios || options.GenerateNegativeScenarios || options.GenerateEdgeCaseScenarios)
            steps += 1; // Gherkin generation
        
        if (options.GenerateAcceptanceTests || options.GenerateIntegrationTests || options.GenerateLiveTests)
            steps += 1; // Test generation
        
        if (options.RunTests)
            steps += 1; // Test execution
        
        if (options.GenerateReports)
            steps += 1; // Report generation
        
        return steps;
    }
}

/// <summary>
/// In-memory implementation of file reference manager for development and testing
/// </summary>
public class InMemoryFileReferenceManager : IFileReferenceManager
{
    private readonly Dictionary<string, FileReference> _fileReferences = new();
    private readonly Dictionary<string, string> _fileContents = new();
    private readonly ILogger<InMemoryFileReferenceManager> _logger;

    public InMemoryFileReferenceManager(ILogger<InMemoryFileReferenceManager> logger)
    {
        _logger = logger;
    }

    public Task<FileReference> CreateFileReferenceAsync(string workflowId, string content, string fileName, string contentType = "text/plain")
    {
        var fileRef = new FileReference
        {
            Id = Guid.NewGuid().ToString("N"),
            WorkflowId = workflowId,
            FileName = fileName,
            FilePath = Path.Combine(Path.GetTempPath(), "AgenticMcp", workflowId, fileName),
            ContentType = contentType,
            Size = System.Text.Encoding.UTF8.GetByteCount(content),
            CreatedAt = DateTime.UtcNow
        };

        _fileReferences[fileRef.Id] = fileRef;
        _fileContents[fileRef.Id] = content;
        
        _logger.LogDebug("Created file reference: {FileId} for workflow: {WorkflowId}", 
            fileRef.Id, workflowId);
        
        return Task.FromResult(fileRef);
    }

    public Task<string?> GetFileContentAsync(string fileReferenceId)
    {
        _fileContents.TryGetValue(fileReferenceId, out var content);
        return Task.FromResult(content);
    }

    public Task<IEnumerable<FileReference>> GetWorkflowFilesAsync(string workflowId)
    {
        var files = _fileReferences.Values
            .Where(f => f.WorkflowId == workflowId)
            .OrderBy(f => f.CreatedAt);
        
        return Task.FromResult<IEnumerable<FileReference>>(files);
    }

    public Task DeleteFileReferenceAsync(string fileReferenceId)
    {
        _fileReferences.Remove(fileReferenceId);
        _fileContents.Remove(fileReferenceId);
        
        _logger.LogDebug("Deleted file reference: {FileId}", fileReferenceId);
        return Task.CompletedTask;
    }
}