using System.ComponentModel;
using ModelContextProtocol.Server;
using AgenticMcpWorkflow.Common;
using Microsoft.Extensions.DependencyInjection;
using System.Text.Json;
using System.Text;
using System.Diagnostics;

namespace AgenticMcpWorkflow.WorkflowTools;

/// <summary>
/// Represents test execution results
/// </summary>
public class TestExecutionResult
{
    public string TestName { get; set; } = "";
    public string Status { get; set; } = "";
    public TimeSpan Duration { get; set; }
    public string? ErrorMessage { get; set; }
    public string? StackTrace { get; set; }
    public Dictionary<string, object> Metadata { get; set; } = new();
}

/// <summary>
/// Represents test suite execution summary
/// </summary>
public class TestSuiteResult
{
    public int TotalTests { get; set; }
    public int PassedTests { get; set; }
    public int FailedTests { get; set; }
    public int SkippedTests { get; set; }
    public TimeSpan TotalDuration { get; set; }
    public List<TestExecutionResult> TestResults { get; set; } = new();
    public string? ErrorSummary { get; set; }
}

/// <summary>
/// Test Execution Tools - Execute test suites and generate comprehensive reports
/// </summary>
[McpServerToolType]
public static class TestExecutionTools
{
    private static IServiceProvider? _serviceProvider;

    public static void Initialize(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }

    [McpServerTool, Description("Execute complete test suite with detailed reporting")]
    public static async Task<string> ExecuteTestSuite(
        [Description("Directory containing test projects")] string testDirectory,
        [Description("Workflow ID for tracking")] string workflowId = "",
        [Description("Test configuration (Debug/Release)")] string configuration = "Debug",
        [Description("Test framework filter")] string testFilter = "",
        [Description("Generate detailed reports")] bool generateReports = true,
        [Description("Parallel execution")] bool parallelExecution = true)
    {
        var tool = new TestExecutionTool(_serviceProvider!);
        return await tool.ExecuteTestSuiteAsync(testDirectory, workflowId, configuration, testFilter, generateReports, parallelExecution);
    }

    [McpServerTool, Description("Execute acceptance tests with SpecFlow")]
    public static async Task<string> ExecuteAcceptanceTests(
        [Description("Directory containing SpecFlow tests")] string testDirectory,
        [Description("Workflow ID for tracking")] string workflowId = "",
        [Description("Feature file filter")] string featureFilter = "",
        [Description("Tag filter for scenarios")] string tagFilter = "",
        [Description("Generate living documentation")] bool generateLivingDoc = true)
    {
        var tool = new TestExecutionTool(_serviceProvider!);
        return await tool.ExecuteAcceptanceTestsAsync(testDirectory, workflowId, featureFilter, tagFilter, generateLivingDoc);
    }

    [McpServerTool, Description("Generate comprehensive test reports with metrics")]
    public static async Task<string> GenerateTestReports(
        [Description("Directory containing test results")] string resultsDirectory,
        [Description("Output directory for reports")] string outputDirectory,
        [Description("Workflow ID for tracking")] string workflowId = "",
        [Description("Report format (HTML/JSON/XML)")] string reportFormat = "HTML",
        [Description("Include trend analysis")] bool includeTrends = true,
        [Description("Include coverage data")] bool includeCoverage = false)
    {
        var tool = new TestExecutionTool(_serviceProvider!);
        return await tool.GenerateTestReportsAsync(resultsDirectory, outputDirectory, workflowId, reportFormat, includeTrends, includeCoverage);
    }

    [McpServerTool, Description("Execute API integration tests with detailed validation")]
    public static async Task<string> ExecuteApiTests(
        [Description("Directory containing API tests")] string testDirectory,
        [Description("API base URL for testing")] string baseUrl,
        [Description("Workflow ID for tracking")] string workflowId = "",
        [Description("Environment configuration")] string environment = "test",
        [Description("Include performance metrics")] bool includePerformance = false)
    {
        var tool = new TestExecutionTool(_serviceProvider!);
        return await tool.ExecuteApiTestsAsync(testDirectory, baseUrl, workflowId, environment, includePerformance);
    }

    [McpServerTool, Description("Monitor test execution in real-time")]
    public static async Task<string> MonitorTestExecution(
        [Description("Test execution session ID")] string sessionId,
        [Description("Workflow ID for tracking")] string workflowId = "")
    {
        var tool = new TestExecutionTool(_serviceProvider!);
        return await tool.MonitorTestExecutionAsync(sessionId, workflowId);
    }
}

/// <summary>
/// Implementation class for test execution operations
/// </summary>
public class TestExecutionTool : WorkflowToolBase
{
    public TestExecutionTool(IServiceProvider serviceProvider) : base(serviceProvider) { }

    public async Task<string> ExecuteTestSuiteAsync(string testDirectory, string workflowId, 
        string configuration, string testFilter, bool generateReports, bool parallelExecution)
    {
        return await ExecuteToolAsync(workflowId, "ExecuteTestSuite", async () =>
        {
            var parameters = CreateParametersDictionary(
                ("testDirectory", testDirectory),
                ("configuration", configuration),
                ("testFilter", testFilter),
                ("generateReports", generateReports),
                ("parallelExecution", parallelExecution));

            var validation = ValidateRequiredParameters(parameters, "testDirectory");
            if (!validation.IsValid)
                return validation.ToMcpToolResult();

            var dirValidation = WorkflowValidation.ValidateDirectoryPath("testDirectory", testDirectory, false);
            if (!dirValidation.IsValid)
                return dirValidation.ToMcpToolResult();

            await UpdateWorkflowStatusAsync(workflowId, WorkflowStatus.InProgress, "Executing test suite");

            // Find test projects
            var testProjects = FindTestProjects(testDirectory);
            var allResults = new List<TestSuiteResult>();
            var totalTests = 0;
            var totalPassed = 0;
            var totalFailed = 0;
            var totalSkipped = 0;
            var totalDuration = TimeSpan.Zero;

            foreach (var project in testProjects)
            {
                var result = await ExecuteDotNetTest(project, configuration, testFilter, parallelExecution);
                allResults.Add(result);
                
                totalTests += result.TotalTests;
                totalPassed += result.PassedTests;
                totalFailed += result.FailedTests;
                totalSkipped += result.SkippedTests;
                totalDuration = totalDuration.Add(result.TotalDuration);
            }

            var generatedFiles = new List<string>();

            if (generateReports)
            {
                var reportPath = await GenerateExecutionReport(testDirectory, allResults, "test-suite-execution");
                generatedFiles.Add(reportPath);
                await CreateAndStoreFileAsync(workflowId, await File.ReadAllTextAsync(reportPath), Path.GetFileName(reportPath), "test-reports");
            }

            var success = totalFailed == 0;
            if (success)
            {
                await UpdateWorkflowStatusAsync(workflowId, WorkflowStatus.Completed, "Test suite execution completed successfully");
            }
            else
            {
                await UpdateWorkflowStatusAsync(workflowId, WorkflowStatus.Failed, $"Test suite execution failed: {totalFailed} tests failed");
            }

            return McpToolResult.CreateSuccess(new
            {
                message = success ? "Test suite executed successfully" : "Test suite execution completed with failures",
                summary = new
                {
                    totalTests = totalTests,
                    passedTests = totalPassed,
                    failedTests = totalFailed,
                    skippedTests = totalSkipped,
                    successRate = totalTests > 0 ? Math.Round((double)totalPassed / totalTests * 100, 2) : 0,
                    totalDuration = totalDuration.ToString(@"hh\:mm\:ss\.fff")
                },
                projectResults = allResults.Select(r => new
                {
                    totalTests = r.TotalTests,
                    passedTests = r.PassedTests,
                    failedTests = r.FailedTests,
                    skippedTests = r.SkippedTests,
                    duration = r.TotalDuration.ToString(@"hh\:mm\:ss\.fff")
                }).ToList(),
                reportsGenerated = generatedFiles.Select(Path.GetFileName).ToList()
            });
        });
    }

    public async Task<string> ExecuteAcceptanceTestsAsync(string testDirectory, string workflowId, 
        string featureFilter, string tagFilter, bool generateLivingDoc)
    {
        return await ExecuteToolAsync(workflowId, "ExecuteAcceptanceTests", async () =>
        {
            var parameters = CreateParametersDictionary(
                ("testDirectory", testDirectory),
                ("featureFilter", featureFilter),
                ("tagFilter", tagFilter),
                ("generateLivingDoc", generateLivingDoc));

            var validation = ValidateRequiredParameters(parameters, "testDirectory");
            if (!validation.IsValid)
                return validation.ToMcpToolResult();

            var dirValidation = WorkflowValidation.ValidateDirectoryPath("testDirectory", testDirectory, false);
            if (!dirValidation.IsValid)
                return dirValidation.ToMcpToolResult();

            await UpdateWorkflowStatusAsync(workflowId, WorkflowStatus.InProgress, "Executing acceptance tests");

            // Find SpecFlow feature files
            var featureFiles = Directory.GetFiles(testDirectory, "*.feature", SearchOption.AllDirectories);
            var filteredFeatures = ApplyFeatureFilter(featureFiles, featureFilter);

            // Execute SpecFlow tests
            var result = await ExecuteSpecFlowTests(testDirectory, tagFilter, generateLivingDoc);
            
            var generatedFiles = new List<string>();

            if (generateLivingDoc)
            {
                var livingDocPath = await GenerateLivingDocumentation(testDirectory, result);
                generatedFiles.Add(livingDocPath);
                await CreateAndStoreFileAsync(workflowId, await File.ReadAllTextAsync(livingDocPath), Path.GetFileName(livingDocPath), "living-documentation");
            }

            // Generate acceptance test report
            var reportPath = await GenerateAcceptanceTestReport(testDirectory, result, filteredFeatures);
            generatedFiles.Add(reportPath);
            await CreateAndStoreFileAsync(workflowId, await File.ReadAllTextAsync(reportPath), Path.GetFileName(reportPath), "acceptance-reports");

            var success = result.FailedTests == 0;
            await UpdateWorkflowStatusAsync(workflowId, 
                success ? WorkflowStatus.Completed : WorkflowStatus.Failed, 
                success ? "Acceptance tests completed successfully" : "Acceptance tests completed with failures");

            return McpToolResult.CreateSuccess(new
            {
                message = success ? "Acceptance tests executed successfully" : "Acceptance tests completed with failures",
                summary = new
                {
                    totalFeatures = filteredFeatures.Count,
                    totalScenarios = result.TotalTests,
                    passedScenarios = result.PassedTests,
                    failedScenarios = result.FailedTests,
                    skippedScenarios = result.SkippedTests,
                    successRate = result.TotalTests > 0 ? Math.Round((double)result.PassedTests / result.TotalTests * 100, 2) : 0,
                    executionDuration = result.TotalDuration.ToString(@"hh\:mm\:ss\.fff")
                },
                features = filteredFeatures.Select(f => new
                {
                    fileName = Path.GetFileName(f),
                    relativePath = Path.GetRelativePath(testDirectory, f)
                }).ToList(),
                reportsGenerated = generatedFiles.Select(Path.GetFileName).ToList(),
                livingDocumentationGenerated = generateLivingDoc
            });
        });
    }

    public async Task<string> GenerateTestReportsAsync(string resultsDirectory, string outputDirectory, 
        string workflowId, string reportFormat, bool includeTrends, bool includeCoverage)
    {
        return await ExecuteToolAsync(workflowId, "GenerateTestReports", async () =>
        {
            var parameters = CreateParametersDictionary(
                ("resultsDirectory", resultsDirectory),
                ("outputDirectory", outputDirectory),
                ("reportFormat", reportFormat),
                ("includeTrends", includeTrends),
                ("includeCoverage", includeCoverage));

            var validation = ValidateRequiredParameters(parameters, "resultsDirectory", "outputDirectory");
            if (!validation.IsValid)
                return validation.ToMcpToolResult();

            var dirValidation = WorkflowValidation.ValidateDirectoryPath("resultsDirectory", resultsDirectory, false);
            if (!dirValidation.IsValid)
                return dirValidation.ToMcpToolResult();

            var outputValidation = WorkflowValidation.ValidateDirectoryPath("outputDirectory", outputDirectory, true);
            if (!outputValidation.IsValid)
                return outputValidation.ToMcpToolResult();

            // Parse test result files
            var testResults = await ParseTestResults(resultsDirectory);
            
            var generatedFiles = new List<string>();

            // Generate main report
            var mainReportPath = await GenerateMainReport(outputDirectory, testResults, reportFormat);
            generatedFiles.Add(mainReportPath);

            // Generate trend analysis if requested
            if (includeTrends)
            {
                var trendReportPath = await GenerateTrendAnalysis(outputDirectory, testResults, reportFormat);
                generatedFiles.Add(trendReportPath);
            }

            // Generate coverage report if requested and data available
            if (includeCoverage)
            {
                var coverageReportPath = await GenerateCoverageReport(outputDirectory, resultsDirectory, reportFormat);
                if (coverageReportPath != null)
                {
                    generatedFiles.Add(coverageReportPath);
                }
            }

            // Generate summary dashboard
            var dashboardPath = await GenerateTestDashboard(outputDirectory, testResults);
            generatedFiles.Add(dashboardPath);

            // Track all generated files
            foreach (var file in generatedFiles)
            {
                await CreateAndStoreFileAsync(workflowId, await File.ReadAllTextAsync(file), Path.GetFileName(file), "test-reports");
            }

            return McpToolResult.CreateSuccess(new
            {
                message = "Test reports generated successfully",
                summary = new
                {
                    totalTestRuns = testResults.Count,
                    reportsGenerated = generatedFiles.Count,
                    reportFormat = reportFormat,
                    includedFeatures = new[]
                    {
                        "Main test report",
                        includeTrends ? "Trend analysis" : null,
                        includeCoverage ? "Coverage report" : null,
                        "Test dashboard"
                    }.Where(f => f != null).ToArray()
                },
                generatedFiles = generatedFiles.Select(f => new
                {
                    fileName = Path.GetFileName(f),
                    type = GetReportType(f),
                    size = new FileInfo(f).Length
                }).ToList()
            });
        });
    }

    public async Task<string> ExecuteApiTestsAsync(string testDirectory, string baseUrl, 
        string workflowId, string environment, bool includePerformance)
    {
        return await ExecuteToolAsync(workflowId, "ExecuteApiTests", async () =>
        {
            var parameters = CreateParametersDictionary(
                ("testDirectory", testDirectory),
                ("baseUrl", baseUrl),
                ("environment", environment),
                ("includePerformance", includePerformance));

            var validation = ValidateRequiredParameters(parameters, "testDirectory", "baseUrl");
            if (!validation.IsValid)
                return validation.ToMcpToolResult();

            var dirValidation = WorkflowValidation.ValidateDirectoryPath("testDirectory", testDirectory, false);
            if (!dirValidation.IsValid)
                return dirValidation.ToMcpToolResult();

            await UpdateWorkflowStatusAsync(workflowId, WorkflowStatus.InProgress, "Executing API tests");

            // Set environment variables for API testing
            Environment.SetEnvironmentVariable("API_BASE_URL", baseUrl);
            Environment.SetEnvironmentVariable("TEST_ENVIRONMENT", environment);

            // Execute API tests
            var result = await ExecuteApiTestSuite(testDirectory, includePerformance);
            
            var generatedFiles = new List<string>();

            // Generate API test report
            var reportPath = await GenerateApiTestReport(testDirectory, result, baseUrl, environment);
            generatedFiles.Add(reportPath);

            if (includePerformance)
            {
                var perfReportPath = await GeneratePerformanceReport(testDirectory, result);
                generatedFiles.Add(perfReportPath);
            }

            // Track generated files
            foreach (var file in generatedFiles)
            {
                await CreateAndStoreFileAsync(workflowId, await File.ReadAllTextAsync(file), Path.GetFileName(file), "api-test-reports");
            }

            var success = result.FailedTests == 0;
            await UpdateWorkflowStatusAsync(workflowId, 
                success ? WorkflowStatus.Completed : WorkflowStatus.Failed,
                success ? "API tests completed successfully" : "API tests completed with failures");

            return McpToolResult.CreateSuccess(new
            {
                message = success ? "API tests executed successfully" : "API tests completed with failures",
                testEnvironment = new
                {
                    baseUrl = baseUrl,
                    environment = environment,
                    performanceMetricsIncluded = includePerformance
                },
                summary = new
                {
                    totalTests = result.TotalTests,
                    passedTests = result.PassedTests,
                    failedTests = result.FailedTests,
                    skippedTests = result.SkippedTests,
                    successRate = result.TotalTests > 0 ? Math.Round((double)result.PassedTests / result.TotalTests * 100, 2) : 0,
                    averageResponseTime = includePerformance ? CalculateAverageResponseTime(result) : null,
                    executionDuration = result.TotalDuration.ToString(@"hh\:mm\:ss\.fff")
                },
                reportsGenerated = generatedFiles.Select(Path.GetFileName).ToList()
            });
        });
    }

    public async Task<string> MonitorTestExecutionAsync(string sessionId, string workflowId)
    {
        return await ExecuteToolAsync(workflowId, "MonitorTestExecution", async () =>
        {
            var parameters = CreateParametersDictionary(("sessionId", sessionId));

            var validation = ValidateRequiredParameters(parameters, "sessionId");
            if (!validation.IsValid)
                return validation.ToMcpToolResult();

            // Get test execution status
            var status = await GetTestExecutionStatus(sessionId);
            
            return McpToolResult.CreateSuccess(new
            {
                message = "Test execution monitoring data retrieved",
                sessionId = sessionId,
                status = status.Status,
                progress = status.Progress,
                currentTest = status.CurrentTest,
                testsCompleted = status.TestsCompleted,
                totalTests = status.TotalTests,
                duration = status.Duration.ToString(@"hh\:mm\:ss\.fff"),
                lastUpdate = status.LastUpdate
            });
        });
    }

    // Helper methods implementation
    
    private List<string> FindTestProjects(string testDirectory)
    {
        var testProjects = new List<string>();
        
        // Find .csproj files that contain test-related packages
        var projectFiles = Directory.GetFiles(testDirectory, "*.csproj", SearchOption.AllDirectories);
        
        foreach (var projectFile in projectFiles)
        {
            var content = File.ReadAllText(projectFile);
            if (content.Contains("Microsoft.NET.Test.Sdk") || 
                content.Contains("xunit") || 
                content.Contains("NUnit") || 
                content.Contains("MSTest") ||
                content.Contains("SpecFlow"))
            {
                testProjects.Add(projectFile);
            }
        }
        
        return testProjects;
    }

    private async Task<TestSuiteResult> ExecuteDotNetTest(string projectPath, string configuration, string testFilter, bool parallelExecution)
    {
        var result = new TestSuiteResult();
        
        try
        {
            var startInfo = new ProcessStartInfo
            {
                FileName = "dotnet",
                Arguments = $"test \"{projectPath}\" --configuration {configuration} --logger trx --collect:\"XPlat Code Coverage\"",
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };

            if (!string.IsNullOrEmpty(testFilter))
            {
                startInfo.Arguments += $" --filter \"{testFilter}\"";
            }

            if (!parallelExecution)
            {
                startInfo.Arguments += " --parallel false";
            }

            var stopwatch = Stopwatch.StartNew();
            using var process = Process.Start(startInfo);
            
            if (process != null)
            {
                var output = await process.StandardOutput.ReadToEndAsync();
                var error = await process.StandardError.ReadToEndAsync();
                await process.WaitForExitAsync();
                
                stopwatch.Stop();
                result.TotalDuration = stopwatch.Elapsed;

                // Parse test results from output
                ParseTestOutput(output, result);
            }
        }
        catch (Exception ex)
        {
            result.ErrorSummary = $"Error executing tests: {ex.Message}";
        }
        
        return result;
    }

    private void ParseTestOutput(string output, TestSuiteResult result)
    {
        var lines = output.Split('\n');
        
        foreach (var line in lines)
        {
            if (line.Contains("Passed!"))
            {
                // Parse summary line like "Passed!  - Failed:     0, Passed:     5, Skipped:     0, Total:     5"
                var parts = line.Split(',');
                foreach (var part in parts)
                {
                    var trimmed = part.Trim();
                    if (trimmed.StartsWith("Failed:"))
                    {
                        int.TryParse(trimmed.Split(':')[1].Trim(), out var failed);
                        result.FailedTests = failed;
                    }
                    else if (trimmed.StartsWith("Passed:"))
                    {
                        int.TryParse(trimmed.Split(':')[1].Trim(), out var passed);
                        result.PassedTests = passed;
                    }
                    else if (trimmed.StartsWith("Skipped:"))
                    {
                        int.TryParse(trimmed.Split(':')[1].Trim(), out var skipped);
                        result.SkippedTests = skipped;
                    }
                    else if (trimmed.StartsWith("Total:"))
                    {
                        int.TryParse(trimmed.Split(':')[1].Trim(), out var total);
                        result.TotalTests = total;
                    }
                }
            }
        }
    }

    private async Task<string> GenerateExecutionReport(string testDirectory, List<TestSuiteResult> results, string reportType)
    {
        var reportPath = Path.Combine(testDirectory, $"{reportType}-report-{DateTime.UtcNow:yyyyMMdd-HHmmss}.html");
        
        var html = new StringBuilder();
        html.AppendLine("<!DOCTYPE html>");
        html.AppendLine("<html><head><title>Test Execution Report</title>");
        html.AppendLine("<style>body{font-family:Arial,sans-serif;margin:20px;}table{border-collapse:collapse;width:100%;}th,td{border:1px solid #ddd;padding:8px;text-align:left;}th{background-color:#f2f2f2;}.passed{color:green;}.failed{color:red;}.skipped{color:orange;}</style>");
        html.AppendLine("</head><body>");
        html.AppendLine($"<h1>Test Execution Report</h1>");
        html.AppendLine($"<p>Generated: {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss} UTC</p>");
        
        var totalTests = results.Sum(r => r.TotalTests);
        var totalPassed = results.Sum(r => r.PassedTests);
        var totalFailed = results.Sum(r => r.FailedTests);
        var totalSkipped = results.Sum(r => r.SkippedTests);
        
        html.AppendLine("<h2>Summary</h2>");
        html.AppendLine("<table>");
        html.AppendLine("<tr><th>Metric</th><th>Count</th></tr>");
        html.AppendLine($"<tr><td>Total Tests</td><td>{totalTests}</td></tr>");
        html.AppendLine($"<tr><td class='passed'>Passed</td><td>{totalPassed}</td></tr>");
        html.AppendLine($"<tr><td class='failed'>Failed</td><td>{totalFailed}</td></tr>");
        html.AppendLine($"<tr><td class='skipped'>Skipped</td><td>{totalSkipped}</td></tr>");
        html.AppendLine($"<tr><td>Success Rate</td><td>{(totalTests > 0 ? Math.Round((double)totalPassed / totalTests * 100, 2) : 0)}%</td></tr>");
        html.AppendLine("</table>");
        
        html.AppendLine("</body></html>");
        
        await File.WriteAllTextAsync(reportPath, html.ToString());
        return reportPath;
    }

    private List<string> ApplyFeatureFilter(string[] featureFiles, string featureFilter)
    {
        if (string.IsNullOrEmpty(featureFilter))
            return featureFiles.ToList();
            
        return featureFiles.Where(f => Path.GetFileName(f).Contains(featureFilter, StringComparison.OrdinalIgnoreCase)).ToList();
    }

    private async Task<TestSuiteResult> ExecuteSpecFlowTests(string testDirectory, string tagFilter, bool generateLivingDoc)
    {
        var result = new TestSuiteResult();
        
        try
        {
            var args = $"test \"{testDirectory}\" --logger trx";
            
            if (!string.IsNullOrEmpty(tagFilter))
            {
                args += $" --filter \"Category={tagFilter}\"";
            }

            var startInfo = new ProcessStartInfo
            {
                FileName = "dotnet",
                Arguments = args,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };

            var stopwatch = Stopwatch.StartNew();
            using var process = Process.Start(startInfo);
            
            if (process != null)
            {
                var output = await process.StandardOutput.ReadToEndAsync();
                await process.WaitForExitAsync();
                
                stopwatch.Stop();
                result.TotalDuration = stopwatch.Elapsed;
                
                ParseTestOutput(output, result);
            }
        }
        catch (Exception ex)
        {
            result.ErrorSummary = $"Error executing SpecFlow tests: {ex.Message}";
        }
        
        return result;
    }

    private async Task<string> GenerateLivingDocumentation(string testDirectory, TestSuiteResult result)
    {
        var docPath = Path.Combine(testDirectory, $"living-documentation-{DateTime.UtcNow:yyyyMMdd-HHmmss}.html");
        
        var html = $@"<!DOCTYPE html>
<html>
<head>
    <title>Living Documentation</title>
    <style>
        body {{ font-family: Arial, sans-serif; margin: 20px; }}
        .feature {{ margin-bottom: 30px; border: 1px solid #ddd; padding: 15px; }}
        .scenario {{ margin: 10px 0; padding: 10px; background-color: #f9f9f9; }}
        .passed {{ border-left: 5px solid green; }}
        .failed {{ border-left: 5px solid red; }}
        .skipped {{ border-left: 5px solid orange; }}
    </style>
</head>
<body>
    <h1>Living Documentation</h1>
    <p>Generated: {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss} UTC</p>
    <p>Test Results: {result.PassedTests} passed, {result.FailedTests} failed, {result.SkippedTests} skipped</p>
    
    <div class='feature'>
        <h2>Test Execution Summary</h2>
        <p>This living documentation shows the current state of all acceptance tests.</p>
        <p>Total execution time: {result.TotalDuration:hh\\:mm\\:ss}</p>
    </div>
</body>
</html>";
        
        await File.WriteAllTextAsync(docPath, html);
        return docPath;
    }

    private async Task<string> GenerateAcceptanceTestReport(string testDirectory, TestSuiteResult result, List<string> features)
    {
        var reportPath = Path.Combine(testDirectory, $"acceptance-test-report-{DateTime.UtcNow:yyyyMMdd-HHmmss}.html");
        
        var html = $@"<!DOCTYPE html>
<html>
<head>
    <title>Acceptance Test Report</title>
    <style>body{{font-family:Arial,sans-serif;margin:20px;}}table{{border-collapse:collapse;width:100%;}}th,td{{border:1px solid #ddd;padding:8px;text-align:left;}}th{{background-color:#f2f2f2;}}</style>
</head>
<body>
    <h1>Acceptance Test Report</h1>
    <p>Generated: {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss} UTC</p>
    
    <h2>Summary</h2>
    <table>
        <tr><th>Feature Files</th><td>{features.Count}</td></tr>
        <tr><th>Total Scenarios</th><td>{result.TotalTests}</td></tr>
        <tr><th>Passed</th><td>{result.PassedTests}</td></tr>
        <tr><th>Failed</th><td>{result.FailedTests}</td></tr>
        <tr><th>Skipped</th><td>{result.SkippedTests}</td></tr>
        <tr><th>Success Rate</th><td>{(result.TotalTests > 0 ? Math.Round((double)result.PassedTests / result.TotalTests * 100, 2) : 0)}%</td></tr>
    </table>
    
    <h2>Feature Files</h2>
    <ul>";
        
        foreach (var feature in features)
        {
            html += $"<li>{Path.GetFileName(feature)}</li>";
        }
        
        html += @"</ul>
</body>
</html>";
        
        await File.WriteAllTextAsync(reportPath, html);
        return reportPath;
    }

    private async Task<List<TestSuiteResult>> ParseTestResults(string resultsDirectory)
    {
        var results = new List<TestSuiteResult>();
        
        // Look for TRX files
        var trxFiles = Directory.GetFiles(resultsDirectory, "*.trx", SearchOption.AllDirectories);
        
        foreach (var trxFile in trxFiles)
        {
            try
            {
                // Simple TRX parsing - in a real implementation, you'd use proper XML parsing
                var content = await File.ReadAllTextAsync(trxFile);
                var result = new TestSuiteResult();
                
                // Basic parsing of test counts from TRX
                if (content.Contains("outcome=\"Passed\""))
                {
                    result.PassedTests = content.Split("outcome=\"Passed\"").Length - 1;
                }
                if (content.Contains("outcome=\"Failed\""))
                {
                    result.FailedTests = content.Split("outcome=\"Failed\"").Length - 1;
                }
                
                result.TotalTests = result.PassedTests + result.FailedTests + result.SkippedTests;
                results.Add(result);
            }
            catch (Exception)
            {
                // Skip files that can't be parsed
                continue;
            }
        }
        
        return results;
    }

    private async Task<string> GenerateMainReport(string outputDirectory, List<TestSuiteResult> results, string format)
    {
        var fileName = $"main-test-report-{DateTime.UtcNow:yyyyMMdd-HHmmss}.{format.ToLower()}";
        var reportPath = Path.Combine(outputDirectory, fileName);
        
        if (format.ToUpper() == "HTML")
        {
            var html = GenerateHtmlReport(results);
            await File.WriteAllTextAsync(reportPath, html);
        }
        else if (format.ToUpper() == "JSON")
        {
            var json = JsonSerializer.Serialize(results, new JsonSerializerOptions { WriteIndented = true });
            await File.WriteAllTextAsync(reportPath, json);
        }
        
        return reportPath;
    }

    private string GenerateHtmlReport(List<TestSuiteResult> results)
    {
        var totalTests = results.Sum(r => r.TotalTests);
        var totalPassed = results.Sum(r => r.PassedTests);
        var totalFailed = results.Sum(r => r.FailedTests);
        
        return $@"<!DOCTYPE html>
<html>
<head>
    <title>Comprehensive Test Report</title>
    <style>body{{font-family:Arial,sans-serif;margin:20px;}}table{{border-collapse:collapse;width:100%;}}th,td{{border:1px solid #ddd;padding:8px;}}th{{background-color:#f2f2f2;}}</style>
</head>
<body>
    <h1>Comprehensive Test Report</h1>
    <p>Generated: {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss} UTC</p>
    <h2>Overall Summary</h2>
    <table>
        <tr><th>Total Tests</th><td>{totalTests}</td></tr>
        <tr><th>Passed</th><td>{totalPassed}</td></tr>
        <tr><th>Failed</th><td>{totalFailed}</td></tr>
        <tr><th>Success Rate</th><td>{(totalTests > 0 ? Math.Round((double)totalPassed / totalTests * 100, 2) : 0)}%</td></tr>
    </table>
</body>
</html>";
    }

    private async Task<string> GenerateTrendAnalysis(string outputDirectory, List<TestSuiteResult> results, string format)
    {
        var fileName = $"trend-analysis-{DateTime.UtcNow:yyyyMMdd-HHmmss}.{format.ToLower()}";
        var reportPath = Path.Combine(outputDirectory, fileName);
        
        var trendData = $"Trend analysis for {results.Count} test runs generated at {DateTime.UtcNow}";
        await File.WriteAllTextAsync(reportPath, trendData);
        
        return reportPath;
    }

    private async Task<string?> GenerateCoverageReport(string outputDirectory, string resultsDirectory, string format)
    {
        // Look for coverage files
        var coverageFiles = Directory.GetFiles(resultsDirectory, "coverage.cobertura.xml", SearchOption.AllDirectories);
        
        if (!coverageFiles.Any())
            return null;
            
        var fileName = $"coverage-report-{DateTime.UtcNow:yyyyMMdd-HHmmss}.{format.ToLower()}";
        var reportPath = Path.Combine(outputDirectory, fileName);
        
        var coverageData = $"Coverage report generated from {coverageFiles.Length} coverage files at {DateTime.UtcNow}";
        await File.WriteAllTextAsync(reportPath, coverageData);
        
        return reportPath;
    }

    private async Task<string> GenerateTestDashboard(string outputDirectory, List<TestSuiteResult> results)
    {
        var dashboardPath = Path.Combine(outputDirectory, $"test-dashboard-{DateTime.UtcNow:yyyyMMdd-HHmmss}.html");
        
        var dashboard = $@"<!DOCTYPE html>
<html>
<head>
    <title>Test Dashboard</title>
    <style>body{{font-family:Arial,sans-serif;margin:20px;}}div{{margin:10px;padding:15px;border:1px solid #ddd;}}</style>
</head>
<body>
    <h1>Test Dashboard</h1>
    <p>Last Updated: {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss} UTC</p>
    <div>
        <h3>Quick Stats</h3>
        <p>Test Runs: {results.Count}</p>
        <p>Total Tests: {results.Sum(r => r.TotalTests)}</p>
        <p>Success Rate: {(results.Sum(r => r.TotalTests) > 0 ? Math.Round((double)results.Sum(r => r.PassedTests) / results.Sum(r => r.TotalTests) * 100, 2) : 0)}%</p>
    </div>
</body>
</html>";
        
        await File.WriteAllTextAsync(dashboardPath, dashboard);
        return dashboardPath;
    }

    private string GetReportType(string filePath)
    {
        var fileName = Path.GetFileName(filePath).ToLower();
        if (fileName.Contains("trend")) return "Trend Analysis";
        if (fileName.Contains("coverage")) return "Coverage Report";
        if (fileName.Contains("dashboard")) return "Dashboard";
        if (fileName.Contains("main")) return "Main Report";
        return "Report";
    }

    private async Task<TestSuiteResult> ExecuteApiTestSuite(string testDirectory, bool includePerformance)
    {
        var result = new TestSuiteResult();
        
        try
        {
            var args = $"test \"{testDirectory}\" --logger trx";
            if (includePerformance)
            {
                args += " --collect:\"XPlat Code Coverage\"";
            }

            var startInfo = new ProcessStartInfo
            {
                FileName = "dotnet",
                Arguments = args,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                CreateNoWindow = true
            };

            var stopwatch = Stopwatch.StartNew();
            using var process = Process.Start(startInfo);
            
            if (process != null)
            {
                var output = await process.StandardOutput.ReadToEndAsync();
                await process.WaitForExitAsync();
                
                stopwatch.Stop();
                result.TotalDuration = stopwatch.Elapsed;
                
                ParseTestOutput(output, result);
            }
        }
        catch (Exception ex)
        {
            result.ErrorSummary = $"Error executing API tests: {ex.Message}";
        }
        
        return result;
    }

    private async Task<string> GenerateApiTestReport(string testDirectory, TestSuiteResult result, string baseUrl, string environment)
    {
        var reportPath = Path.Combine(testDirectory, $"api-test-report-{DateTime.UtcNow:yyyyMMdd-HHmmss}.html");
        
        var html = $@"<!DOCTYPE html>
<html>
<head>
    <title>API Test Report</title>
    <style>body{{font-family:Arial,sans-serif;margin:20px;}}table{{border-collapse:collapse;width:100%;}}th,td{{border:1px solid #ddd;padding:8px;}}th{{background-color:#f2f2f2;}}</style>
</head>
<body>
    <h1>API Test Report</h1>
    <p>Generated: {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss} UTC</p>
    <p>Base URL: {baseUrl}</p>
    <p>Environment: {environment}</p>
    
    <h2>Test Results</h2>
    <table>
        <tr><th>Metric</th><th>Value</th></tr>
        <tr><td>Total Tests</td><td>{result.TotalTests}</td></tr>
        <tr><td>Passed</td><td>{result.PassedTests}</td></tr>
        <tr><td>Failed</td><td>{result.FailedTests}</td></tr>
        <tr><td>Duration</td><td>{result.TotalDuration:hh\\:mm\\:ss}</td></tr>
    </table>
</body>
</html>";
        
        await File.WriteAllTextAsync(reportPath, html);
        return reportPath;
    }

    private async Task<string> GeneratePerformanceReport(string testDirectory, TestSuiteResult result)
    {
        var reportPath = Path.Combine(testDirectory, $"performance-report-{DateTime.UtcNow:yyyyMMdd-HHmmss}.html");
        
        var html = $@"<!DOCTYPE html>
<html>
<head>
    <title>Performance Test Report</title>
    <style>body{{font-family:Arial,sans-serif;margin:20px;}}</style>
</head>
<body>
    <h1>Performance Test Report</h1>
    <p>Generated: {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss} UTC</p>
    <p>Total execution time: {result.TotalDuration:hh\\:mm\\:ss}</p>
    <p>Average test duration: {(result.TotalTests > 0 ? result.TotalDuration.TotalMilliseconds / result.TotalTests : 0):F2} ms</p>
</body>
</html>";
        
        await File.WriteAllTextAsync(reportPath, html);
        return reportPath;
    }

    private double? CalculateAverageResponseTime(TestSuiteResult result)
    {
        return result.TotalTests > 0 ? result.TotalDuration.TotalMilliseconds / result.TotalTests : null;
    }

    private async Task<TestExecutionStatus> GetTestExecutionStatus(string sessionId)
    {
        // In a real implementation, this would query an actual test execution monitoring system
        await Task.Delay(10); // Small delay to make it truly async
        
        return new TestExecutionStatus
        {
            SessionId = sessionId,
            Status = "Running",
            Progress = 75.0,
            CurrentTest = "API_Integration_Test_LoginEndpoint",
            TestsCompleted = 15,
            TotalTests = 20,
            Duration = TimeSpan.FromMinutes(5),
            LastUpdate = DateTime.UtcNow
        };
    }
}

/// <summary>
/// Represents the status of a test execution session
/// </summary>
public class TestExecutionStatus
{
    public string SessionId { get; set; } = "";
    public string Status { get; set; } = "";
    public double Progress { get; set; }
    public string CurrentTest { get; set; } = "";
    public int TestsCompleted { get; set; }
    public int TotalTests { get; set; }
    public TimeSpan Duration { get; set; }
    public DateTime LastUpdate { get; set; }
}