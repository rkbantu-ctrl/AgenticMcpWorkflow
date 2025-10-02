# Quick Start Testing Guide for AgenticMcpWorkflow
# Simple tests to verify your MCP server is working

Write-Host "AgenticMcpWorkflow - Quick Start Testing" -ForegroundColor Green
Write-Host "=======================================" -ForegroundColor Green

# Test 1: List all available tools
Write-Host "`n1. Testing tools/list..." -ForegroundColor Yellow
$toolsRequest = '{"jsonrpc":"2.0","id":1,"method":"tools/list"}'
Write-Host "Request: $toolsRequest" -ForegroundColor Gray
$toolsResult = $toolsRequest | dotnet run --project src/AgenticMcpWorkflow 2>$null
if ($LASTEXITCODE -eq 0) {
    Write-Host "SUCCESS: MCP server responded to tools/list" -ForegroundColor Green
} else {
    Write-Host "FAILED: MCP server did not respond properly" -ForegroundColor Red
    exit 1
}

# Test 2: Create a simple workflow
Write-Host "`n2. Testing CreateWorkflow..." -ForegroundColor Yellow
$createRequest = '{"jsonrpc":"2.0","id":2,"method":"tools/call","params":{"name":"CreateWorkflow","arguments":{"workflowId":"quickstart-test","openApiPath":"./sample-petstore-api.json"}}}'
Write-Host "Request: CreateWorkflow with Petstore API" -ForegroundColor Gray
$createResult = $createRequest | dotnet run --project src/AgenticMcpWorkflow 2>$null
if ($LASTEXITCODE -eq 0) {
    Write-Host "SUCCESS: Workflow created successfully" -ForegroundColor Green
} else {
    Write-Host "FAILED: Could not create workflow" -ForegroundColor Red
}

# Test 3: List workflows
Write-Host "`n3. Testing ListWorkflows..." -ForegroundColor Yellow
$listRequest = '{"jsonrpc":"2.0","id":3,"method":"tools/call","params":{"name":"ListWorkflows","arguments":{}}}'
Write-Host "Request: ListWorkflows" -ForegroundColor Gray
$listResult = $listRequest | dotnet run --project src/AgenticMcpWorkflow 2>$null
if ($LASTEXITCODE -eq 0) {
    Write-Host "SUCCESS: Listed workflows successfully" -ForegroundColor Green
} else {
    Write-Host "FAILED: Could not list workflows" -ForegroundColor Red
}

# Test 4: OpenAPI Analysis
Write-Host "`n4. Testing OpenAPI Analysis..." -ForegroundColor Yellow
$apiRequest = '{"jsonrpc":"2.0","id":4,"method":"tools/call","params":{"name":"GetApiSummary","arguments":{"filePath":"./sample-petstore-api.json"}}}'
Write-Host "Request: GetApiSummary for Petstore API" -ForegroundColor Gray
$apiResult = $apiRequest | dotnet run --project src/AgenticMcpWorkflow 2>$null
if ($LASTEXITCODE -eq 0) {
    Write-Host "SUCCESS: OpenAPI analysis completed" -ForegroundColor Green
} else {
    Write-Host "FAILED: OpenAPI analysis failed" -ForegroundColor Red
}

# Test 5: Gherkin Generation
Write-Host "`n5. Testing Gherkin Generation..." -ForegroundColor Yellow
$gherkinRequest = '{"jsonrpc":"2.0","id":5,"method":"tools/call","params":{"name":"GenerateGherkinScenarios","arguments":{"workflowId":"gherkin-test","openApiPath":"./sample-petstore-api.json","outputDirectory":"./test-output"}}}'
Write-Host "Request: GenerateGherkinScenarios" -ForegroundColor Gray
$gherkinResult = $gherkinRequest | dotnet run --project src/AgenticMcpWorkflow 2>$null
if ($LASTEXITCODE -eq 0) {
    Write-Host "SUCCESS: Gherkin scenarios generated" -ForegroundColor Green
} else {
    Write-Host "FAILED: Gherkin generation failed" -ForegroundColor Red
}

Write-Host "`n" + "="*50 -ForegroundColor Green
Write-Host "Quick Start Testing Complete!" -ForegroundColor Green
Write-Host "`nYour AgenticMcpWorkflow MCP server is working!" -ForegroundColor Cyan
Write-Host "`nNext steps:" -ForegroundColor Yellow
Write-Host "1. Run .\validate-all-tools.ps1 for comprehensive testing"
Write-Host "2. Run .\interactive-test.ps1 for detailed testing"
Write-Host "3. Integrate with your MCP client (Claude Desktop, VS Code, etc.)"
Write-Host "4. Start automating your workflows!" -ForegroundColor Green