[CmdletBinding()]
param(
    [Parameter(Position=0, Mandatory=$false)]
    [string]$ServiceName
)

$DotnetServices = @(
    "identity-service",
    "profile-service",
    "academic-taxonomy-service",
    "content-service",
    "governance-service"
)

$GoServices = @(
    "interaction-service",
    "communication-service",
    "feed-service",
    "marketplace-service",
    "storage-service"
)

$AllServices = $DotnetServices + $GoServices

function Run-DotnetTest {
    param([string]$Service)
    Write-Host "==========================================" -ForegroundColor Cyan
    Write-Host " Running Tests & Coverage for .NET: $Service" -ForegroundColor Green
    Write-Host "==========================================" -ForegroundColor Cyan

    $ServicePath = "services/$Service"
    if (!(Test-Path $ServicePath)) {
        Write-Host "Error: Directory '$ServicePath' not found." -ForegroundColor Red
        return
    }

    $CoverageResultsDir = "$ServicePath/coverage-results"
    $ReportDir = "coverage-report-$Service"

    Write-Host "Executing dotnet test..." -ForegroundColor Yellow
    dotnet test $ServicePath --collect:"XPlat Code Coverage" --results-directory $CoverageResultsDir

    $XmlFiles = Get-ChildItem -Path $CoverageResultsDir -Filter "*.xml" -Recurse -ErrorAction SilentlyContinue
    if ($XmlFiles) {
        Write-Host "Generating HTML Coverage Report with ReportGenerator..." -ForegroundColor Yellow
        reportgenerator -reports:"$CoverageResultsDir/**/*.xml" `
                          -targetdir:$ReportDir `
                          -reporttypes:"Html;MarkdownSummary" `
                          -filefilters:"-*Migrations*;-*Program.cs;-*.g.cs;-*Dto.cs;-*DTO.cs" `
                          -classfilters:"-*Migrations*;-*Program;-*Dto;-*DTO"
        
        $IndexPath = Join-Path $ReportDir "index.html"
        if (Test-Path $IndexPath) {
            Write-Host "SUCCESS! Coverage report generated at: $IndexPath" -ForegroundColor Green
            try { Start-Process $IndexPath } catch {}
        }
    } else {
        Write-Host "No coverage XML files generated (No unit test projects yet for $Service)." -ForegroundColor Yellow
    }
}

function Run-GoTest {
    param([string]$Service)
    Write-Host "==========================================" -ForegroundColor Cyan
    Write-Host " Running Tests & Coverage for Go: $Service" -ForegroundColor Green
    Write-Host "==========================================" -ForegroundColor Cyan

    $ServicePath = "services/$Service"
    if (!(Test-Path $ServicePath)) {
        Write-Host "Error: Directory '$ServicePath' not found." -ForegroundColor Red
        return
    }

    Push-Location $ServicePath
    try {
        Write-Host "Executing go test..." -ForegroundColor Yellow
        go test -v -coverprofile=coverage.out ./...
        go tool cover -func=coverage.out
        go tool cover -html=coverage.out -o coverage.html
        Write-Host "SUCCESS! HTML report generated at: $ServicePath/coverage.html" -ForegroundColor Green
        try { Start-Process coverage.html } catch {}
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
    Write-Host "Unknown service '$ServiceName'. Available services:" -ForegroundColor Red
    $AllServices | ForEach-Object { Write-Host " - $_" }
}
