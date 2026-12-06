param(
    [ValidateSet("smoke", "standard", "prod")]
    [string]$Profile = "prod",
    [int]$TargetVus = 100,
    [string]$HoldDuration = "60s",
    [string]$BaseUrl = "https://api.fhub.com.vn",
    [string]$Email = $env:TEST_EMAIL,
    [string]$Password = $env:TEST_PASSWORD,
    [switch]$NoOpenReport
)

$ErrorActionPreference = "Stop"

$k6Exe = "$env:USERPROFILE\.local\bin\k6.exe"
if (-not (Test-Path $k6Exe)) {
    $cmd = Get-Command k6 -ErrorAction SilentlyContinue
    if ($cmd) { $k6Exe = $cmd.Source }
    else { throw "k6.exe not found at $k6Exe. Please install k6 first." }
}

$scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$k6Script = Join-Path $scriptDir "load-test-k6.js"
$reportDir = Join-Path $scriptDir "reports"
New-Item -ItemType Directory -Force -Path $reportDir | Out-Null

$timestamp = Get-Date -Format "yyyyMMdd-HHmmss"
$reportPath = Join-Path $reportDir "k6-$Profile-$($TargetVus)vus-$timestamp.html"

Write-Host "==========================================================" -ForegroundColor Cyan
Write-Host "  FHub Production Load Test (k6 + Live Web Dashboard)" -ForegroundColor Cyan
Write-Host "  Target   : $BaseUrl" -ForegroundColor White
Write-Host "  Profile  : $Profile (Peak $TargetVus VUs, Hold $HoldDuration)" -ForegroundColor White
Write-Host "  Live UI  : http://127.0.0.1:5665" -ForegroundColor Green
Write-Host "  HTML Out : $reportPath" -ForegroundColor Yellow
Write-Host "==========================================================" -ForegroundColor Cyan

$env:K6_WEB_DASHBOARD = "true"
$env:K6_WEB_DASHBOARD_PORT = "5665"
$env:K6_WEB_DASHBOARD_EXPORT = $reportPath

$k6Args = @(
    "run",
    "-e", "BASE_URL=$BaseUrl",
    "-e", "PROFILE=$Profile",
    "-e", "TARGET_VUS=$TargetVus",
    "-e", "HOLD_DURATION=$HoldDuration"
)

if ($Email -and $Password) {
    $k6Args += @("-e", "TEST_EMAIL=$Email", "-e", "TEST_PASSWORD=$Password")
}

$k6Args += $k6Script

& $k6Exe @k6Args
$exitCode = $LASTEXITCODE

if ((Test-Path $reportPath) -and (-not $NoOpenReport)) {
    Write-Host "`nOpening HTML report in browser: $reportPath" -ForegroundColor Green
    Start-Process $reportPath
}

exit $exitCode
