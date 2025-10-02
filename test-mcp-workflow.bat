@echo off
echo Testing AgenticMcpWorkflow MCP Server...
echo.

echo ========================================
echo Testing tools/list
echo ========================================
echo {"jsonrpc": "2.0", "id": 1, "method": "tools/list"} | dotnet run --project src/AgenticMcpWorkflow --no-build 2>nul
echo.

echo ========================================
echo Testing CreateWorkflow with valid OpenAPI file
echo ========================================
echo {"jsonrpc": "2.0", "id": 2, "method": "tools/call", "params": {"name": "CreateWorkflow", "arguments": {"workflowId": "test-petstore-workflow", "openApiPath": "sample-petstore-api.json"}}} | dotnet run --project src/AgenticMcpWorkflow --no-build 2>nul
echo.

echo ========================================
echo Testing GetApiSummary
echo ========================================
echo {"jsonrpc": "2.0", "id": 3, "method": "tools/call", "params": {"name": "GetApiSummary", "arguments": {"filePath": "sample-petstore-api.json"}}} | dotnet run --project src/AgenticMcpWorkflow --no-build 2>nul
echo.

echo ========================================
echo Testing ExtractEndpoints
echo ========================================
echo {"jsonrpc": "2.0", "id": 4, "method": "tools/call", "params": {"name": "ExtractEndpoints", "arguments": {"filePath": "sample-petstore-api.json"}}} | dotnet run --project src/AgenticMcpWorkflow --no-build 2>nul
echo.

echo ========================================
echo Testing ListWorkflows
echo ========================================
echo {"jsonrpc": "2.0", "id": 5, "method": "tools/call", "params": {"name": "ListWorkflows", "arguments": {}}} | dotnet run --project src/AgenticMcpWorkflow --no-build 2>nul
echo.

echo ========================================
echo Testing GetWorkflowStatus
echo ========================================
echo {"jsonrpc": "2.0", "id": 6, "method": "tools/call", "params": {"name": "GetWorkflowStatus", "arguments": {"workflowId": "test-petstore-workflow"}}} | dotnet run --project src/AgenticMcpWorkflow --no-build 2>nul

pause