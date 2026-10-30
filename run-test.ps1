[CmdletBinding()]
param(
    [Parameter(Position=0, Mandatory=$false)]
    [string]$ServiceName,
    [switch]$OpenReport,
    [switch]$WithPostgres
)

$ErrorActionPreference = 'Stop'
if ($WithPostgres -and [string]::IsNullOrWhiteSpace($env:TEST_POSTGRES_ADMIN)) {
    # Explicit local integration mode; credentials never appear in command output.
    $settings = @{}
    $envFile = Join-Path $PSScriptRoot '.env'
    if (!(Test-Path -LiteralPath $envFile)) { throw 'Set TEST_POSTGRES_ADMIN or create the local .env file.' }
    Get-Content -LiteralPath $envFile | ForEach-Object {
        if ($_ -match '^([A-Z_]+)=(.*)$') { $settings[$matches[1]] = $matches[2].Trim('"', "'") }
    }
    if (!$settings['POSTGRES_PASSWORD']) { throw 'POSTGRES_PASSWORD is missing from the local .env file.' }
    $user = if ($settings['POSTGRES_USER']) { $settings['POSTGRES_USER'] } else { 'postgres' }
    $port = if ($settings['DB_PORT']) { $settings['DB_PORT'] } else { '5432' }
    $escapedPassword = $settings['POSTGRES_PASSWORD'].Replace('"', '""')
    $env:TEST_POSTGRES_ADMIN = "Host=localhost;Port=$port;Database=postgres;Username=$user;Password=`"$escapedPassword`""
}

$DotnetServices = @(
    "identity-service",
    "profile-service",
    "taxonomy-service",
    "content-service",
    "governance-service"
)

$GoServices = @(
    "interaction-service",
    "communication-service"
)

$AllServices = $DotnetServices + $GoServices

function Run-DotnetTest {
    param([string]$Service)
    Write-Host "==========================================" -ForegroundColor Cyan
    Write-Host " Running Tests & Coverage for .NET: $Service" -ForegroundColor Green
    Write-Host "==========================================" -ForegroundColor Cyan

    $ServicePath = Join-Path $PSScriptRoot "services/$Service"
    if (!(Test-Path $ServicePath)) {
        throw "Directory '$ServicePath' not found."
    }

    $CoverageResultsDir = Join-Path $ServicePath "coverage-results/$([Guid]::NewGuid().ToString('N'))"
    $ReportDir = Join-Path $PSScriptRoot "coverage-report-$Service"

    Write-Host "Executing dotnet test..." -ForegroundColor Yellow
    dotnet test $ServicePath --collect:"XPlat Code Coverage" --results-directory $CoverageResultsDir
    if ($LASTEXITCODE -ne 0) { throw "Tests failed for $Service; coverage report was not updated." }

    $XmlFiles = Get-ChildItem -Path $CoverageResultsDir -Filter "coverage.cobertura.xml" -Recurse -ErrorAction SilentlyContinue
    if ($XmlFiles) {
        Write-Host "Generating HTML Coverage Report with ReportGenerator..." -ForegroundColor Yellow
        reportgenerator -reports:($XmlFiles.FullName -join ';') `
                          -targetdir:$ReportDir `
                          -reporttypes:"Html;MarkdownSummary" `
                          -filefilters:"-*Migrations*;-*Program.cs;-*.g.cs;-*Dto.cs;-*DTO.cs;-*.generated.cs;-*OpenApi*" `
                          -classfilters:"-*Migrations*;-*Program*;-*Dto*;-*DTO*;-Microsoft.AspNetCore.OpenApi.Generated*;-System.Runtime.CompilerServices*"
        if ($LASTEXITCODE -ne 0) { throw "Report generation failed for $Service." }
        
        $IndexPath = Join-Path $ReportDir "index.html"
        if (Test-Path $IndexPath) {
            Write-Host "SUCCESS! Coverage report generated at: $IndexPath" -ForegroundColor Green
            if ($OpenReport) { Start-Process $IndexPath }
        }
    } else {
        throw "No coverage XML files generated for $Service."
    }
}

function Run-GoTest {
    param([string]$Service)
    Write-Host "==========================================" -ForegroundColor Cyan
    Write-Host " Running Tests & Coverage for Go: $Service" -ForegroundColor Green
    Write-Host "==========================================" -ForegroundColor Cyan

    $ServicePath = Join-Path $PSScriptRoot "services/$Service"
    if (!(Test-Path $ServicePath)) {
        throw "Directory '$ServicePath' not found."
    }

    $ReportDir = Join-Path $PSScriptRoot "coverage-report-$Service"
    if (!(Test-Path $ReportDir)) {
        New-Item -ItemType Directory -Path $ReportDir -Force | Out-Null
    }

    Push-Location $ServicePath
    try {
        Write-Host "Executing go test..." -ForegroundColor Yellow
        go test -v -count=1 -covermode=atomic "-coverprofile=coverage.out" ./...
        if ($LASTEXITCODE -ne 0) { throw "Tests failed for $Service; coverage report was not updated." }
        go tool cover "-func=coverage.out"
        if ($LASTEXITCODE -ne 0) { throw "Coverage summary failed for $Service." }
        
        $IndexPath = Join-Path $ReportDir 'index.html'
        go tool cover "-html=coverage.out" "-o=$IndexPath"
        if ($LASTEXITCODE -ne 0) { throw "HTML coverage generation failed for $Service." }
        go run (Join-Path $PSScriptRoot 'scripts/go-coverage-summary.go') coverage.out $IndexPath
        if ($LASTEXITCODE -ne 0) { throw "Coverage summary generation failed for $Service." }
        Write-Host "SUCCESS! HTML report generated at: $IndexPath" -ForegroundColor Green
        if ($OpenReport) { Start-Process $IndexPath }
    } finally {
        Pop-Location
    }
}

if ([string]::IsNullOrWhiteSpace($ServiceName)) {
    Write-Host "`nSelect a Service to Run Unit Tests & Generate Report:`n" -ForegroundColor Yellow
    for ($i = 0; $i -lt $AllServices.Count; $i++) {
        $type = if ($i -lt 5) { ".NET" } else { "Go  " }
        Write-Host "  [$($i + 1)] [$type] $($AllServices[$i])"
    }
    Write-Host "  [A]  Run All Services"
    Write-Host "  [Q]  Quit`n"

    $selection = Read-Host "Enter option number or name (e.g. 1 or identity)"
    if ($selection -eq 'Q' -or $selection -eq 'q') { return }
    if ($selection -eq 'A' -or $selection -eq 'a') {
        $ServiceName = "all"
    } elseif ($selection -match '^\d+$' -and [int]$selection -ge 1 -and [int]$selection -le $AllServices.Count) {
        $ServiceName = $AllServices[[int]$selection - 1]
    } else {
        $ServiceName = $selection.Trim()
    }
}

$matchedService = $AllServices | Where-Object { $_ -eq $ServiceName -or $_ -like "*$ServiceName*" } | Select-Object -First 1

if ($ServiceName -eq "all") {
    foreach ($s in $DotnetServices) { Run-DotnetTest -Service $s }
    foreach ($s in $GoServices) { Run-GoTest -Service $s }
} elseif ($matchedService) {
    if ($DotnetServices -contains $matchedService) {
        Run-DotnetTest -Service $matchedService
    } else {
        Run-GoTest -Service $matchedService
    }
} else {
    throw "Unknown service '$ServiceName'. Available services: $($AllServices -join ', ')"
}
