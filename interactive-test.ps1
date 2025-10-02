# Interactive AgenticMcpWorkflow Testing Script
# Allows detailed testing of individual tools and workflows

param(
    [string]$TestType = "interactive"
)

Write-Host "AgenticMcpWorkflow Interactive Testing Suite" -ForegroundColor Green
Write-Host "=============================================" -ForegroundColor Green

function Show-Menu {
    Write-Host "`nTest Categories:" -ForegroundColor Cyan
    Write-Host "1. Workflow Management Tests"
    Write-Host "2. OpenAPI Analysis Tests"
    Write-Host "3. Gherkin Generation Tests"
    Write-Host "4. Test Generation Tests"
    Write-Host "5. Test Execution Tests"
    Write-Host "6. Workflow Orchestration Tests"
    Write-Host "7. Performance Optimization Tests"
    Write-Host "8. Production Readiness Tests"
    Write-Host "9. End-to-End Workflow Demo"
    Write-Host "10. Performance Stress Test"
    Write-Host "0. Exit"
}

function Test-MCP-Tool {
    param(
        [string]$ToolName,
        [hashtable]$Arguments,
        [string]$Description
    )
    
    Write-Host "`n🔧 Testing: $ToolName" -ForegroundColor Yellow
    Write-Host "📄 Description: $Description" -ForegroundColor Gray
    
    $request = @{
        jsonrpc = "2.0"
        id = 1
        method = "tools/call"
        params = @{
            name = $ToolName
            arguments = $Arguments
        }
    } | ConvertTo-Json -Compress

    Write-Host "📤 Request: $request" -ForegroundColor DarkGray
    
    $startTime = Get-Date
    $result = $request | dotnet run --project src/AgenticMcpWorkflow 2>$null
    $endTime = Get-Date
    $duration = ($endTime - $startTime).TotalMilliseconds
    
    if ($LASTEXITCODE -eq 0) {
        Write-Host "✅ SUCCESS (${duration}ms)" -ForegroundColor Green
        if ($result) {
            Write-Host "📥 Response: $result" -ForegroundColor DarkGreen
        }
    } else {
        Write-Host "❌ FAILED (${duration}ms)" -ForegroundColor Red
    }
    
    Write-Host "-" * 80 -ForegroundColor DarkGray
}

function Test-WorkflowManagement {
    Write-Host "`n🔄 Testing Workflow Management Tools" -ForegroundColor Magenta
    
    Test-MCP-Tool "CreateWorkflow" @{
        workflowId = "test-$(Get-Date -Format 'yyyyMMdd-HHmmss')"
        openApiPath = "./sample-petstore-api.json"
        generateAcceptanceTests = $true
        runTests = $false
    } "Create a new workflow from OpenAPI specification"
    
    Test-MCP-Tool "ListWorkflows" @{} "List all active workflows"
    
    Test-MCP-Tool "GetWorkflowStatus" @{
        workflowId = "test-001"
    } "Get detailed workflow status and progress"
}

function Test-OpenAPIAnalysis {
    Write-Host "`n📊 Testing OpenAPI Analysis Tools" -ForegroundColor Magenta
    
    Test-MCP-Tool "ParseOpenApiContract" @{
        filePath = "./sample-petstore-api.json"
    } "Parse and validate OpenAPI contract structure"
    
    Test-MCP-Tool "ExtractEndpoints" @{
        filePath = "./sample-petstore-api.json"
    } "Extract all API endpoints and operations"
    
    Test-MCP-Tool "GetApiSummary" @{
        filePath = "./sample-petstore-api.json"
    } "Generate comprehensive API documentation summary"
}

function Test-GherkinGeneration {
    Write-Host "`n📝 Testing Gherkin Generation Tools" -ForegroundColor Magenta
    
    Test-MCP-Tool "GenerateGherkinScenarios" @{
        workflowId = "gherkin-test-001"
        openApiPath = "./sample-petstore-api.json"
        outputDirectory = "./test-output/gherkin"
        generatePositive = $true
        generateNegative = $true
        generateEdgeCases = $true
    } "Generate comprehensive Gherkin BDD scenarios"
    
    Test-MCP-Tool "GeneratePositiveScenarios" @{
        workflowId = "positive-test-001"
        openApiPath = "./sample-petstore-api.json"
        outputDirectory = "./test-output/positive"
    } "Generate positive/happy path test scenarios"
}

function Test-EndToEndWorkflow {
    Write-Host "`n🚀 Running End-to-End Workflow Demo" -ForegroundColor Magenta
    
    $workflowId = "e2e-demo-$(Get-Date -Format 'yyyyMMdd-HHmmss')"
    
    Write-Host "🎯 Starting complete workflow automation..." -ForegroundColor Cyan
    
    # Step 1: Create workflow
    Test-MCP-Tool "CreateWorkflow" @{
        workflowId = $workflowId
        openApiPath = "./sample-petstore-api.json"
        generateAcceptanceTests = $true
        generateIntegrationTests = $true
        runTests = $false
    } "Step 1: Initialize complete workflow"
    
    # Step 2: Execute pipeline
    Test-MCP-Tool "ExecuteWorkflowPipeline" @{
        workflowId = $workflowId
        openApiFilePath = "./sample-petstore-api.json"
        outputDirectory = "./test-output/e2e"
        parallelExecution = $true
    } "Step 2: Execute end-to-end automation pipeline"
    
    # Step 3: Check status
    Test-MCP-Tool "GetWorkflowStatus" @{
        workflowId = $workflowId
    } "Step 3: Verify workflow completion and results"
    
    Write-Host "🎉 End-to-End Demo Complete!" -ForegroundColor Green
}

function Test-PerformanceStress {
    Write-Host "`n⚡ Running Performance Stress Test" -ForegroundColor Magenta
    
    $workflows = @()
    
    Write-Host "🔥 Creating multiple concurrent workflows..." -ForegroundColor Yellow
    
    for ($i = 1; $i -le 5; $i++) {
        $workflowId = "stress-test-$i-$(Get-Date -Format 'HHmmss')"
        $workflows += $workflowId
        
        Test-MCP-Tool "CreateWorkflow" @{
            workflowId = $workflowId
            openApiPath = "./sample-petstore-api.json"
            generateAcceptanceTests = $true
        } "Creating stress test workflow #$i"
    }
    
    Write-Host "📊 Analyzing performance..." -ForegroundColor Yellow
    
    foreach ($workflowId in $workflows) {
        Test-MCP-Tool "AnalyzeWorkflowPerformance" @{
            workflowId = $workflowId
            analysisTimeoutSeconds = 30
        } "Performance analysis for $workflowId"
    }
}

# Main execution
if ($TestType -eq "interactive") {
    do {
        Show-Menu
        $choice = Read-Host "`nSelect test category (0-10)"
        
        switch ($choice) {
            "1" { Test-WorkflowManagement }
            "2" { Test-OpenAPIAnalysis }
            "3" { Test-GherkinGeneration }
            "4" { 
                Write-Host "`n🧪 Testing Test Generation Tools" -ForegroundColor Magenta
                Test-MCP-Tool "GenerateStepDefinitions" @{
                    workflowId = "stepdef-test-001"
                    featureDirectory = "./features"
                    outputDirectory = "./test-output/stepdefs"
                } "Generate C# step definitions from Gherkin"
            }
            "5" { 
                Write-Host "`n🏃 Testing Test Execution Tools" -ForegroundColor Magenta
                Test-MCP-Tool "ExecuteTestSuite" @{
                    workflowId = "execution-test-001"
                    testDirectory = "./tests"
                    parallelExecution = $true
                } "Execute comprehensive test suite"
            }
            "6" { 
                Write-Host "`n🎭 Testing Workflow Orchestration Tools" -ForegroundColor Magenta
                Test-MCP-Tool "ScheduleWorkflowExecution" @{
                    workflowId = "scheduled-test-001"
                    scheduleExpression = "daily"
                } "Schedule automated workflow execution"
            }
            "7" { 
                Write-Host "`n⚡ Testing Performance Optimization Tools" -ForegroundColor Magenta
                Test-MCP-Tool "OptimizeWorkflowCaching" @{
                    workflowId = "cache-test-001"
                    enableMemoryCache = $true
                    enableDiskCache = $true
                } "Optimize workflow caching strategies"
            }
            "8" { 
                Write-Host "`n🏭 Testing Production Readiness Tools" -ForegroundColor Magenta
                Test-MCP-Tool "SetupMonitoringAndAlerting" @{
                    enableAlerting = $true
                    monitoringScope = "all"
                } "Configure enterprise monitoring and alerting"
            }
            "9" { Test-EndToEndWorkflow }
            "10" { Test-PerformanceStress }
            "0" { Write-Host "Goodbye! 👋" -ForegroundColor Yellow; break }
            default { Write-Host "Invalid choice. Please select 0-10." -ForegroundColor Red }
        }
        
        if ($choice -ne "0") {
            Read-Host "`nPress Enter to continue..."
        }
    } while ($choice -ne "0")
} else {
    # Run automated full test suite
    Write-Host "🤖 Running Automated Test Suite" -ForegroundColor Green
    Test-WorkflowManagement
    Test-OpenAPIAnalysis
    Test-GherkinGeneration
    Test-EndToEndWorkflow
    Write-Host "`n✅ Automated Testing Complete!" -ForegroundColor Green
}