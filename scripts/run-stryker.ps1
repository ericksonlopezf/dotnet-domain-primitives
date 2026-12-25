# Copyright (c) Erickson Lopez. MIT License.
<#
.SYNOPSIS
    Runs Stryker.NET mutation testing locally across all or selected ecosystem packages.
.DESCRIPTION
    Executes Stryker with package-specific configuration files and designated output directories.
.PARAMETER Package
    Target package to mutate (default: "All"). Accepts any package key or "All".
.PARAMETER MutationLevel
    Mutation level to run (Basic, Standard, Advanced). Default is Standard.
#>

[CmdletBinding()]
param (
    [string]$Package = "All",
    [ValidateSet("Basic", "Standard", "Advanced")]
    [string]$MutationLevel = "Standard"
)

$ErrorActionPreference = "Stop"

$packages = [ordered]@{
    "Core"                = @{ config = "stryker-config.json"; output = "StrykerOutput/core" }
    "Abstractions"        = @{ config = "stryker-abstractions-config.json"; output = "StrykerOutput/abstractions" }
    "Generators"          = @{ config = "stryker-generators-config.json"; output = "StrykerOutput/generators" }
    "Analyzers"           = @{ config = "stryker-analyzers-config.json"; output = "StrykerOutput/analyzers" }
    "AspNetCore"          = @{ config = "stryker-aspnetcore-config.json"; output = "StrykerOutput/aspnetcore" }
    "AspNetCoreSourceGen" = @{ config = "stryker-aspnetcore-sourcegen-config.json"; output = "StrykerOutput/aspnetcore-sourcegen" }
    "EFCore"              = @{ config = "stryker-efcore-config.json"; output = "StrykerOutput/efcore" }
    "EFCoreSourceGen"     = @{ config = "stryker-efcore-sourcegen-config.json"; output = "StrykerOutput/efcore-sourcegen" }
    "Dapper"              = @{ config = "stryker-dapper-config.json"; output = "StrykerOutput/dapper" }
    "DapperSourceGen"     = @{ config = "stryker-dapper-sourcegen-config.json"; output = "StrykerOutput/dapper-sourcegen" }
    "OpenApi"             = @{ config = "stryker-openapi-config.json"; output = "StrykerOutput/openapi" }
    "OpenApiSourceGen"    = @{ config = "stryker-openapi-sourcegen-config.json"; output = "StrykerOutput/openapi-sourcegen" }
    "NewtonsoftJson"      = @{ config = "stryker-newtonsoftjson-config.json"; output = "StrykerOutput/newtonsoftjson" }
    "Testing"             = @{ config = "stryker-testing-config.json"; output = "StrykerOutput/testing" }
}

$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot "..")).Path
Push-Location $repoRoot

try {
    $targets = @()
    if ($Package -eq "All") {
        $targets = $packages.Keys
    } elseif ($packages.Contains($Package)) {
        $targets = @($Package)
    } else {
        Write-Error "Unknown package '$Package'. Available options: $($packages.Keys -join ', '), All"
        exit 1
    }

    Write-Host "==================================================" -ForegroundColor Cyan
    Write-Host "  STRYKER.NET LOCAL MUTATION TESTING RUNNER       " -ForegroundColor Cyan
    Write-Host "==================================================" -ForegroundColor Cyan
    Write-Host "Target Packages: $($targets -join ', ')"
    Write-Host "Mutation Level : $MutationLevel`n"

    $env:STRYKER_MUTATION_RUN = "true"
    $env:StrykerMutationRun = "true"

    dotnet tool restore
    if ($LASTEXITCODE -ne 0) {
        Write-Error "Failed to restore local dotnet tools from .config/dotnet-tools.json."
        exit 1
    }

    $failed = $false

    foreach ($t in $targets) {
        $entry = $packages[$t]
        $configPath = Join-Path $repoRoot $entry.config

        if (-not (Test-Path $configPath)) {
            Write-Warning "Configuration file '$($entry.config)' not found. Skipping $t."
            continue
        }

        Write-Host "Running Stryker for $t ($($entry.config))..." -ForegroundColor Yellow
        dotnet build-server shutdown | Out-Null
        dotnet tool run dotnet-stryker --solution Stryker.slnx --config-file $entry.config --mutation-level $MutationLevel --output $entry.output
        if ($LASTEXITCODE -ne 0) {
            Write-Host "[FAIL] Stryker failed or fell below break threshold for $t" -ForegroundColor Red
            $failed = $true
        } else {
            Write-Host "[PASS] $t passed Stryker mutation testing." -ForegroundColor Green
        }
    }

    if ($failed) {
        Write-Host "`nOne or more packages failed the mutation quality gate." -ForegroundColor Red
        exit 1
    }

    Write-Host "`nAll tested packages passed the Stryker mutation quality gate!" -ForegroundColor Green
    exit 0
}
finally {
    Pop-Location
}
