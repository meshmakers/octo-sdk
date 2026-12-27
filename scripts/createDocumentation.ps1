param (
    $configuration = "Release",
    $frameworkVersion = "net11.0",
    # Set by the Pester test (scripts/tests/createDocumentation.Tests.ps1) so it does not touch the global tool.
    [switch]$SkipToolUpdate
)

$ErrorActionPreference = "Stop"

if (-not $SkipToolUpdate) {
    # Install/update the API doc generator (provides the 'mmxmldoc2md' command used below).
    dotnet tool update --global Meshmakers.XMLDoc2Markdown
    if ($LASTEXITCODE -ne 0) {
        throw "dotnet tool update Meshmakers.XMLDoc2Markdown failed with exit code $LASTEXITCODE"
    }
}

$modulePath = Split-Path -Parent $MyInvocation.MyCommand.Definition
$baseBinPath = Join-Path $modulePath "../src"
$baseOutputPath = Join-Path $modulePath "../bin/$configuration/documentation"

# Clean directory
if (Test-Path -Path $baseOutputPath) {
    Write-Host "Remove existing documentation at '$baseOutputPath'"
    Remove-Item -Path $baseOutputPath -Recurse -Force
}

# Documents the assemblies this repo builds: Communication.Contracts, Sdk.Common and Sdk.ServiceClient.
# Sdk.Common.Web is NOT part of this repo; it lives in octo-communication-sdk, whose
# scripts/createDocumentation.ps1 generates its documentation.
# Each entry: project folder (also the apiReference sub folder) and assembly file name.
$assemblies = @(
    @{ Project = "Communication.Contracts"; Assembly = "Meshmakers.Octo.Communication.Contracts.dll" },
    @{ Project = "Sdk.Common"; Assembly = "Meshmakers.Octo.Sdk.Common.dll" },
    @{ Project = "Sdk.ServiceClient"; Assembly = "Meshmakers.Octo.Sdk.ServiceClient.dll" }
)

# A PowerShell script returns the exit code of its last native command only, so every call is
# checked here and the failures are collected: all assemblies are tried, then the step fails once.
$failures = @()
foreach ($entry in $assemblies) {
    $outputPath = "$baseOutputPath/apiReference/$($entry.Project)"
    $sourcePath = "$baseBinPath/$($entry.Project)/bin/$configuration/$frameworkVersion/$($entry.Assembly)"

    if (-not (Test-Path -Path $sourcePath -PathType Leaf)) {
        Write-Host "##[error]Assembly not found: $sourcePath"
        $failures += "$($entry.Project): assembly not found at $sourcePath"
        continue
    }

    Write-Host "Creating documentation for $sourcePath, doc is generated at $outputPath"
    mmxmldoc2md $sourcePath $outputPath
    if ($LASTEXITCODE -ne 0) {
        Write-Host "##[error]mmxmldoc2md failed with exit code $LASTEXITCODE for $sourcePath"
        $failures += "$($entry.Project): mmxmldoc2md exit code $LASTEXITCODE"
    }
}

if ($failures.Count -gt 0) {
    throw "Documentation failed for $($failures.Count) of $($assemblies.Count) assemblies:`n  - $($failures -join "`n  - ")"
}
