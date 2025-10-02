using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using AgenticMcpWorkflow.Common;
using AgenticMcpWorkflow.WorkflowTools;

namespace AgenticMcpWorkflow;

/// <summary>
/// MCP Server entry point for Agentic Workflow tools
/// Provides workflow management, OpenAPI analysis, test generation, and test execution tools
/// </summary>
public class Program
{
    public static async Task Main(string[] args)
    {
        var builder = Host.CreateEmptyApplicationBuilder(null);

        // Configure logging
        builder.Services.AddLogging(logging =>
        {
            logging.AddConsole();
            logging.SetMinimumLevel(LogLevel.Information);
        });

        // Register workflow management services
        builder.Services.AddSingleton<IWorkflowStateManager, InMemoryWorkflowStateManager>();
        builder.Services.AddSingleton<IFileReferenceManager, InMemoryFileReferenceManager>();
        builder.Services.AddSingleton<IWorkflowExecutionTracker, InMemoryWorkflowExecutionTracker>();

        // Configure MCP server with automatic tool discovery
        builder.Services
            .AddMcpServer()
            .WithStdioServerTransport()
            .WithToolsFromAssembly();

        var app = builder.Build();
        
        // Initialize static tool classes with service provider
        WorkflowManagementTools.Initialize(app.Services);
        OpenApiAnalysisTools.Initialize(app.Services);
        GherkinGenerationTools.Initialize(app.Services);
        TestGenerationTools.Initialize(app.Services);
        TestExecutionTools.Initialize(app.Services);
        WorkflowOrchestrationTools.Initialize(app.Services);
        PerformanceOptimizationTools.Initialize(app.Services);
        ProductionReadinessTools.Initialize(app.Services);
        
        // Start the MCP server
        await app.RunAsync();
    }
}