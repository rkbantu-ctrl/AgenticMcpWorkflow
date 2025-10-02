# Load Testing Script for AgenticMcpWorkflow
# Tests concurrent requests and response times

param(
    [int]$ConcurrentRequests = 10,
    [int]$TotalRequests = 100,
    [string]$TestTool = "ListWorkflows"
)

Write-Host "🔥 AgenticMcpWorkflow Load Testing" -ForegroundColor Red
Write-Host "=================================" -ForegroundColor Red
Write-Host "Concurrent Requests: $ConcurrentRequests" -ForegroundColor Yellow
Write-Host "Total Requests: $TotalRequests" -ForegroundColor Yellow
Write-Host "Test Tool: $TestTool" -ForegroundColor Yellow

$results = @()
$startTime = Get-Date

# Function to make a single request
function Invoke-McpRequest {
    param($RequestId)
    
    $request = @{
        jsonrpc = "2.0"
        id = $RequestId
        method = "tools/call"
        params = @{
            name = $TestTool
            arguments = @{}
        }
    } | ConvertTo-Json -Compress

    $requestStart = Get-Date
    try {
        $result = $request | dotnet run --project src/AgenticMcpWorkflow 2>$null
        $requestEnd = Get-Date
        $duration = ($requestEnd - $requestStart).TotalMilliseconds
        
        return @{
            RequestId = $RequestId
            Success = $true
            Duration = $duration
            Timestamp = $requestStart
        }
    } catch {
        $requestEnd = Get-Date
        $duration = ($requestEnd - $requestStart).TotalMilliseconds
        
        return @{
            RequestId = $RequestId
            Success = $false
            Duration = $duration
            Error = $_.Exception.Message
            Timestamp = $requestStart
        }
    }
}

# Run load test
Write-Host "`n🚀 Starting load test..." -ForegroundColor Green

$batches = [math]::Ceiling($TotalRequests / $ConcurrentRequests)

for ($batch = 0; $batch -lt $batches; $batch++) {
    $batchStart = $batch * $ConcurrentRequests + 1
    $batchEnd = [math]::Min(($batch + 1) * $ConcurrentRequests, $TotalRequests)
    
    Write-Host "📦 Batch $($batch + 1): Requests $batchStart-$batchEnd" -ForegroundColor Cyan
    
    # Start concurrent requests
    $jobs = @()
    for ($i = $batchStart; $i -le $batchEnd; $i++) {
        $job = Start-Job -ScriptBlock ${function:Invoke-McpRequest} -ArgumentList $i
        $jobs += $job
    }
    
    # Wait for all jobs to complete
    $batchResults = $jobs | Wait-Job | Receive-Job
    $jobs | Remove-Job
    
    $results += $batchResults
    
    # Show batch progress
    $successful = ($batchResults | Where-Object { $_.Success }).Count
    $failed = ($batchResults | Where-Object { -not $_.Success }).Count
    $avgDuration = ($batchResults | Measure-Object -Property Duration -Average).Average
    
    Write-Host "  ✅ Success: $successful, ❌ Failed: $failed, ⏱️ Avg: $([math]::Round($avgDuration, 2))ms" -ForegroundColor White
}

$endTime = Get-Date
$totalDuration = ($endTime - $startTime).TotalSeconds

# Calculate statistics
Write-Host "`n📊 Load Test Results" -ForegroundColor Green
Write-Host "===================" -ForegroundColor Green

$successfulRequests = $results | Where-Object { $_.Success }
$failedRequests = $results | Where-Object { -not $_.Success }

Write-Host "📈 Summary:" -ForegroundColor Cyan
Write-Host "  Total Requests: $TotalRequests"
Write-Host "  Successful: $($successfulRequests.Count)"
Write-Host "  Failed: $($failedRequests.Count)"
Write-Host "  Success Rate: $([math]::Round(($successfulRequests.Count / $TotalRequests) * 100, 2))%"
Write-Host "  Total Duration: $([math]::Round($totalDuration, 2)) seconds"
Write-Host "  Requests/Second: $([math]::Round($TotalRequests / $totalDuration, 2))"

if ($successfulRequests.Count -gt 0) {
    $durations = $successfulRequests | Select-Object -ExpandProperty Duration
    Write-Host "`n⏱️ Response Times:" -ForegroundColor Cyan
    Write-Host "  Average: $([math]::Round(($durations | Measure-Object -Average).Average, 2))ms"
    Write-Host "  Minimum: $([math]::Round(($durations | Measure-Object -Minimum).Minimum, 2))ms"
    Write-Host "  Maximum: $([math]::Round(($durations | Measure-Object -Maximum).Maximum, 2))ms"
    
    $sorted = $durations | Sort-Object
    $p50 = $sorted[[math]::Floor($sorted.Count * 0.5)]
    $p95 = $sorted[[math]::Floor($sorted.Count * 0.95)]
    $p99 = $sorted[[math]::Floor($sorted.Count * 0.99)]
    
    Write-Host "  P50 (Median): $([math]::Round($p50, 2))ms"
    Write-Host "  P95: $([math]::Round($p95, 2))ms"
    Write-Host "  P99: $([math]::Round($p99, 2))ms"
}

if ($failedRequests.Count -gt 0) {
    Write-Host "`n❌ Errors:" -ForegroundColor Red
    $failedRequests | ForEach-Object {
        Write-Host "  Request $($_.RequestId): $($_.Error)" -ForegroundColor Red
    }
}

Write-Host "`n🎯 Performance Assessment:" -ForegroundColor Yellow
$avgResponseTime = ($successfulRequests | Measure-Object -Property Duration -Average).Average
$rps = $TotalRequests / $totalDuration

if ($avgResponseTime -lt 100) {
    Write-Host "  Response Time: EXCELLENT (< 100ms)" -ForegroundColor Green
} elseif ($avgResponseTime -lt 500) {
    Write-Host "  Response Time: GOOD (< 500ms)" -ForegroundColor Yellow
} else {
    Write-Host "  Response Time: NEEDS IMPROVEMENT (> 500ms)" -ForegroundColor Red
}

if ($rps -gt 50) {
    Write-Host "  Throughput: EXCELLENT (> 50 RPS)" -ForegroundColor Green
} elseif ($rps -gt 10) {
    Write-Host "  Throughput: GOOD (> 10 RPS)" -ForegroundColor Yellow
} else {
    Write-Host "  Throughput: NEEDS IMPROVEMENT (< 10 RPS)" -ForegroundColor Red
}

if (($successfulRequests.Count / $TotalRequests) -gt 0.99) {
    Write-Host "  Reliability: EXCELLENT (> 99% success)" -ForegroundColor Green
} elseif (($successfulRequests.Count / $TotalRequests) -gt 0.95) {
    Write-Host "  Reliability: GOOD (> 95% success)" -ForegroundColor Yellow
} else {
    Write-Host "  Reliability: NEEDS IMPROVEMENT (< 95% success)" -ForegroundColor Red
}

Write-Host "`n🏁 Load test complete!" -ForegroundColor Green