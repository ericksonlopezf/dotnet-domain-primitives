# Copyright (c) Erickson Lopez. MIT License.
<#
.SYNOPSIS
    Detects which packages are affected by a Git diff (e.g. Pull Request vs main).
.DESCRIPTION
    Analyzes changed files between a base commit and head commit.
    Categorizes changes to determine:
    1. Whether production C# code or tests were modified (skipping Stryker if docs-only).
    2. Which specific package(s) were modified, building a targeted matrix for Stryker.
.PARAMETER BaseRef
    Base git reference (default: "origin/main").
.PARAMETER HeadRef
    Head git reference (default: "HEAD").
.PARAMETER RunAll
    Forces inclusion of all packages regardless of git diff (useful for main push, schedule, or manual release).
.PARAMETER RunAllMode
    String boolean flag for CI workflows ("true" or "false").
#>

[CmdletBinding()]
param (
    [string]$BaseRef = "origin/main",
    [string]$HeadRef = "HEAD",
    [switch]$RunAll,
    [string]$RunAllMode = "false"
)

$ErrorActionPreference = "Stop"

$shouldRunAll = $RunAll.IsPresent -or ($RunAllMode -eq "true" -or $RunAllMode -eq "True" -or $RunAllMode -eq "1" -or $RunAllMode -eq "all")

$packageMap = [ordered]@{
    "Core" = @{
        patterns = @("src/EricksonLopez.DomainPrimitives/", "tests/EricksonLopez.DomainPrimitives.UnitTests/")
        config = "stryker-config.json"
        outputDir = "StrykerOutput/core"
        artifact = "stryker-report-core"
    }
    "Abstractions" = @{
        patterns = @("src/EricksonLopez.DomainPrimitives.Abstractions/", "tests/EricksonLopez.DomainPrimitives.Abstractions.UnitTests/")
        config = "stryker-abstractions-config.json"
        outputDir = "StrykerOutput/abstractions"
        artifact = "stryker-report-abstractions"
    }
    "Generators" = @{
        patterns = @("src/EricksonLopez.DomainPrimitives.Generators/", "tests/EricksonLopez.DomainPrimitives.SourceGenerators.Tests/")
        config = "stryker-generators-config.json"
        outputDir = "StrykerOutput/generators"
        artifact = "stryker-report-generators"
    }
    "Analyzers" = @{
        patterns = @("src/EricksonLopez.DomainPrimitives.Analyzers/", "tests/EricksonLopez.DomainPrimitives.Analyzers.Tests/")
        config = "stryker-analyzers-config.json"
        outputDir = "StrykerOutput/analyzers"
        artifact = "stryker-report-analyzers"
    }
    "AspNetCore" = @{
        patterns = @("src/EricksonLopez.DomainPrimitives.AspNetCore/", "tests/EricksonLopez.DomainPrimitives.AspNetCore.UnitTests/")
        config = "stryker-aspnetcore-config.json"
        outputDir = "StrykerOutput/aspnetcore"
        artifact = "stryker-report-aspnetcore"
    }
    "AspNetCoreSourceGen" = @{
        patterns = @("src/EricksonLopez.DomainPrimitives.AspNetCore.SourceGenerators/", "tests/EricksonLopez.DomainPrimitives.AspNetCore.SourceGenerators.Tests/")
        config = "stryker-aspnetcore-sourcegen-config.json"
        outputDir = "StrykerOutput/aspnetcore-sourcegen"
        artifact = "stryker-report-aspnetcore-sourcegen"
    }
    "EFCore" = @{
        patterns = @("src/EricksonLopez.DomainPrimitives.EFCore/", "tests/EricksonLopez.DomainPrimitives.EFCore.UnitTests/", "tests/EricksonLopez.DomainPrimitives.EFCore.IntegrationTests/")
        config = "stryker-efcore-config.json"
        outputDir = "StrykerOutput/efcore"
        artifact = "stryker-report-efcore"
    }
    "EFCoreSourceGen" = @{
        patterns = @("src/EricksonLopez.DomainPrimitives.EFCore.SourceGenerators/", "tests/EricksonLopez.DomainPrimitives.EFCore.SourceGenerators.Tests/")
        config = "stryker-efcore-sourcegen-config.json"
        outputDir = "StrykerOutput/efcore-sourcegen"
        artifact = "stryker-report-efcore-sourcegen"
    }
    "Dapper" = @{
        patterns = @("src/EricksonLopez.DomainPrimitives.Dapper/", "tests/EricksonLopez.DomainPrimitives.Dapper.IntegrationTests/")
        config = "stryker-dapper-config.json"
        outputDir = "StrykerOutput/dapper"
        artifact = "stryker-report-dapper"
    }
    "DapperSourceGen" = @{
        patterns = @("src/EricksonLopez.DomainPrimitives.Dapper.SourceGenerators/", "tests/EricksonLopez.DomainPrimitives.Dapper.SourceGenerators.Tests/")
        config = "stryker-dapper-sourcegen-config.json"
        outputDir = "StrykerOutput/dapper-sourcegen"
        artifact = "stryker-report-dapper-sourcegen"
    }
    "OpenApi" = @{
        patterns = @("src/EricksonLopez.DomainPrimitives.OpenApi/", "tests/EricksonLopez.DomainPrimitives.OpenApi.Tests/")
        config = "stryker-openapi-config.json"
        outputDir = "StrykerOutput/openapi"
        artifact = "stryker-report-openapi"
    }
    "OpenApiSourceGen" = @{
        patterns = @("src/EricksonLopez.DomainPrimitives.OpenApi.SourceGenerators/", "tests/EricksonLopez.DomainPrimitives.OpenApi.SourceGenerators.Tests/")
        config = "stryker-openapi-sourcegen-config.json"
        outputDir = "StrykerOutput/openapi-sourcegen"
        artifact = "stryker-report-openapi-sourcegen"
    }
    "NewtonsoftJson" = @{
        patterns = @("src/EricksonLopez.DomainPrimitives.NewtonsoftJson/", "tests/EricksonLopez.DomainPrimitives.NewtonsoftJson.Tests/")
        config = "stryker-newtonsoftjson-config.json"
        outputDir = "StrykerOutput/newtonsoftjson"
        artifact = "stryker-report-newtonsoftjson"
    }
    "Testing" = @{
        patterns = @("src/EricksonLopez.DomainPrimitives.Testing/", "tests/EricksonLopez.DomainPrimitives.Testing.UnitTests/")
        config = "stryker-testing-config.json"
        outputDir = "StrykerOutput/testing"
        artifact = "stryker-report-testing"
    }
}

$globalTriggers = @(
    "Directory.Build.props",
    "Directory.Build.targets",
    "Directory.Packages.props",
    "EricksonLopez.DomainPrimitives.slnx",
    "Stryker.slnx",
    ".editorconfig"
)

$globalPrefixTriggers = @(
    "src/Shared/"
)

$hasCodeChanges = $false
$allAffected = $false
$affectedPackages = [System.Collections.Generic.HashSet[string]]::new()

if ($shouldRunAll) {
    Write-Host "Forced RunAll mode enabled: running Stryker across all $($packageMap.Count) packages." -ForegroundColor Cyan
    $hasCodeChanges = $true
    $allAffected = $true
    foreach ($pkg in $packageMap.Keys) {
        [void]$affectedPackages.Add($pkg)
    }
} else {
    $changedFiles = @()
    $prevEap = $ErrorActionPreference
    $ErrorActionPreference = "Continue"

    try {
        # Attempt 1: 3-dot diff between BaseRef and HeadRef (standard PR comparison)
        $rawOutput = git diff --name-only "$BaseRef...$HeadRef" 2>&1
        $changedFiles = @($rawOutput | Where-Object { $_ -is [string] -and $_ -notmatch '^(warning:|fatal:)' -and $_.Trim() -ne "" })

        if ($LASTEXITCODE -ne 0 -or $changedFiles.Count -eq 0) {
            # Attempt 2: 2-dot diff
            $rawOutput2 = git diff --name-only "$BaseRef" "$HeadRef" 2>&1
            $changedFiles = @($rawOutput2 | Where-Object { $_ -is [string] -and $_ -notmatch '^(warning:|fatal:)' -and $_.Trim() -ne "" })
        }
    } catch {
        $changedFiles = @()
    }

    if ($changedFiles.Count -eq 0) {
        try {
            # Fallback to local unstaged/staged diff
            $rawOutput3 = git diff --name-only HEAD 2>&1
            $changedFiles = @($rawOutput3 | Where-Object { $_ -is [string] -and $_ -notmatch '^(warning:|fatal:)' -and $_.Trim() -ne "" })
        } catch {
            $changedFiles = @()
        }
    }
    $ErrorActionPreference = $prevEap

    Write-Host "Evaluating $(($changedFiles | Measure-Object).Count) changed file(s)..." -ForegroundColor Cyan

    foreach ($file in $changedFiles) {
        $norm = $file.Replace("\", "/")

        # Check global build triggers (ignoring VersionPrefix-only Release Please bumps in Directory.Build.props)
        foreach ($gt in $globalTriggers) {
            if ($norm -eq $gt) {
                $isVersionOnly = $false
                if ($norm -eq "Directory.Build.props") {
                    $propsDiff = @(git diff -U0 "$BaseRef" "$HeadRef" -- "Directory.Build.props" 2>$null | Where-Object {
                        $_ -match '^[+-](?![+-]{2})'
                    } | ForEach-Object { $_.Substring(1).Trim() } | Where-Object { $_ -ne "" })
                    if ($propsDiff.Count -gt 0 -and ($propsDiff | Where-Object { $_ -notmatch '^<VersionPrefix>[^<]*</VersionPrefix>$' }).Count -eq 0) {
                        $isVersionOnly = $true
                        Write-Host "  Info: Ignoring VersionPrefix-only bump in Directory.Build.props" -ForegroundColor DarkGray
                    }
                }
                if (-not $isVersionOnly) {
                    $hasCodeChanges = $true
                    $allAffected = $true
                    Write-Host "  Trigger: Global file modified -> $norm" -ForegroundColor Yellow
                }
            }
        }

        foreach ($gp in $globalPrefixTriggers) {
            if ($norm.StartsWith($gp)) {
                $hasCodeChanges = $true
                $allAffected = $true
                Write-Host "  Trigger: Shared source directory modified -> $norm" -ForegroundColor Yellow
            }
        }

        # Check package-specific paths
        foreach ($pkg in $packageMap.Keys) {
            foreach ($pat in $packageMap[$pkg].patterns) {
                if ($norm.StartsWith($pat)) {
                    $hasCodeChanges = $true
                    [void]$affectedPackages.Add($pkg)
                    Write-Host "  Trigger: $pkg affected by -> $norm" -ForegroundColor Green
                }
            }
        }
    }

    if ($allAffected) {
        foreach ($pkg in $packageMap.Keys) {
            [void]$affectedPackages.Add($pkg)
        }
    }
}

$matrixInclude = @()
foreach ($pkg in $packageMap.Keys) {
    if ($affectedPackages.Contains($pkg)) {
        $info = $packageMap[$pkg]
        $matrixInclude += [ordered]@{
            name = $pkg
            config = $info.config
            "output-dir" = $info.outputDir
            "artifact-name" = $info.artifact
        }
    }
}

# Ensure matrix is always a valid JSON array format `[{...}]`
if ($matrixInclude.Count -eq 0) {
    $matrixJson = "[]"
} elseif ($matrixInclude.Count -eq 1) {
    $singleJson = $matrixInclude[0] | ConvertTo-Json -Compress
    $matrixJson = "[$singleJson]"
} else {
    $matrixJson = $matrixInclude | ConvertTo-Json -Compress
}

Write-Host "`nSummary:" -ForegroundColor Cyan
Write-Host "  Has code changes        : $hasCodeChanges"
Write-Host "  Affected packages count : $($affectedPackages.Count)"
Write-Host "  Matrix JSON             : $matrixJson"

# Output for GitHub Actions
if ($env:GITHUB_OUTPUT) {
    $hasChangesStr = if ($hasCodeChanges) { "true" } else { "false" }
    $hasPkgsStr = if ($affectedPackages.Count -gt 0) { "true" } else { "false" }

    "has_code_changes=$hasChangesStr" | Out-File -FilePath $env:GITHUB_OUTPUT -Append -Encoding utf8
    "has_affected_packages=$hasPkgsStr" | Out-File -FilePath $env:GITHUB_OUTPUT -Append -Encoding utf8
    "affected_count=$($affectedPackages.Count)" | Out-File -FilePath $env:GITHUB_OUTPUT -Append -Encoding utf8
    "matrix=$matrixJson" | Out-File -FilePath $env:GITHUB_OUTPUT -Append -Encoding utf8
}
