#Requires -Version 5.1
<#
.SYNOPSIS
    Installs a baseline Power Platform / Dataverse developer toolchain on Windows.

.DESCRIPTION
    Installs, from official sources only:
      - .NET 8 SDK, Git and (optionally) Visual Studio Code, through winget;
      - the Power Platform CLI (pac) as a .NET global tool.

    The Plugin Registration Tool, Configuration Migration tool and Package
    Deployer are then started on demand with `pac tool prt|cmt|pd`, which
    downloads the current versions from NuGet. Nothing is copied into this
    repository.

    Each winget package is checked with `winget show` first and skipped with
    a warning if the identifier cannot be resolved, so the script never fails
    halfway because of a renamed package.

.PARAMETER IncludeEditor
    Also install Visual Studio Code.

.EXAMPLE
    .\Install-PowerPlatformTooling.ps1 -IncludeEditor

.NOTES
    Status: Utility. Windows only (winget, and pac tool prt/cmt/pd are Windows
    applications). Not executed in CI.
#>
[CmdletBinding(SupportsShouldProcess)]
param(
    [switch] $IncludeEditor
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

function Install-WingetPackage {
    param([Parameter(Mandatory)] [string] $Id)

    winget show --id $Id --exact --accept-source-agreements *> $null
    if ($LASTEXITCODE -ne 0) {
        Write-Warning "winget package '$Id' was not found; install it manually."
        return
    }

    winget list --id $Id --exact --accept-source-agreements *> $null
    if ($LASTEXITCODE -eq 0) {
        Write-Host "[skip] $Id is already installed."
        return
    }

    if ($PSCmdlet.ShouldProcess($Id, 'winget install')) {
        winget install --id $Id --exact --silent --accept-package-agreements --accept-source-agreements
        if ($LASTEXITCODE -ne 0) {
            throw "winget install failed for '$Id' (exit code $LASTEXITCODE)."
        }
    }
}

if (-not (Get-Command winget -ErrorAction SilentlyContinue)) {
    throw 'winget is not available. Install "App Installer" from the Microsoft Store first.'
}

$packages = @('Microsoft.DotNet.SDK.8', 'Git.Git')
if ($IncludeEditor) {
    $packages += 'Microsoft.VisualStudioCode'
}

foreach ($package in $packages) {
    Install-WingetPackage -Id $package
}

# A fresh SDK install is not on PATH in the current session.
$dotnet = Get-Command dotnet -ErrorAction SilentlyContinue
if (-not $dotnet) {
    $candidate = Join-Path $env:ProgramFiles 'dotnet\dotnet.exe'
    if (-not (Test-Path $candidate)) {
        throw 'dotnet was not found. Open a new terminal and run the script again.'
    }
    $dotnet = Get-Item $candidate
}

if ($PSCmdlet.ShouldProcess('Microsoft.PowerApps.CLI.Tool', 'dotnet tool update --global')) {
    # "update" installs the tool when it is missing.
    & $dotnet.Source tool update --global Microsoft.PowerApps.CLI.Tool
    if ($LASTEXITCODE -ne 0) {
        throw "Installing the Power Platform CLI failed (exit code $LASTEXITCODE)."
    }
}

Write-Host ''
Write-Host 'Done. Open a new terminal, then for example:'
Write-Host '  pac auth create --environment https://<org>.crm.dynamics.com'
Write-Host '  pac tool prt    # Plugin Registration Tool'
Write-Host '  pac tool cmt    # Configuration Migration tool'
Write-Host '  pac tool pd     # Package Deployer'
