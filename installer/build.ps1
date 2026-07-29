<#
.SYNOPSIS
    Publishes the Financial Chat Room services and builds the Windows installer.

.DESCRIPTION
    1. Publishes FinancialChatRoom.Web and FinancialChatRoom.Bot as self-contained
       win-x64 executables into installer\publish\.
    2. Compiles installer\setup.iss with Inno Setup 6 to produce the installer EXE
       in installer\dist\.

.PARAMETER Version
    Version number embedded in the installer filename (default: 1.0.0).

.PARAMETER Configuration
    Build configuration: Release (default) or Debug.

.PARAMETER SkipPublish
    Skip the dotnet publish step and go straight to Inno Setup (useful when the
    publish\ folder is already up to date).

.EXAMPLE
    .\build.ps1
    .\build.ps1 -Version 1.2.0
    .\build.ps1 -SkipPublish
#>
param(
    [string]$Version = "1.0.0",
    [string]$Configuration = "Release",
    [switch]$SkipPublish
)

$ErrorActionPreference = "Stop"

$InstallerDir = $PSScriptRoot
$RepoRoot     = Split-Path -Parent $InstallerDir
$PublishDir   = Join-Path $InstallerDir "publish"
$DistDir      = Join-Path $InstallerDir "dist"

$WebProject = Join-Path $RepoRoot "src\FinancialChatRoom.Web\FinancialChatRoom.Web.csproj"
$BotProject = Join-Path $RepoRoot "src\FinancialChatRoom.Bot\FinancialChatRoom.Bot.csproj"

$IsccPaths = @(
    "C:\Program Files\Inno Setup 7\ISCC.exe",
    "C:\Program Files (x86)\Inno Setup 7\ISCC.exe",
    "C:\Program Files (x86)\Inno Setup 6\ISCC.exe",
    "C:\Program Files\Inno Setup 6\ISCC.exe"
)

function Find-ISCC {
    foreach ($path in $IsccPaths) {
        if (Test-Path $path) { return $path }
    }
    return $null
}

# ── Prerequisites ─────────────────────────────────────────────────────────────
Write-Host ""
Write-Host "=== Financial Chat Room — Installer Build ===" -ForegroundColor Cyan
Write-Host "Version       : $Version"
Write-Host "Configuration : $Configuration"
Write-Host "Repo root     : $RepoRoot"
Write-Host ""

$iscc = Find-ISCC
if (-not $iscc) {
    Write-Error @"
Inno Setup 7 (or 6) not found. Install it from:
  https://jrsoftware.org/isdl.php

Expected locations:
  $($IsccPaths -join "`n  ")
"@
    exit 1
}
Write-Host "Inno Setup    : $iscc" -ForegroundColor Green

# ── Publish ───────────────────────────────────────────────────────────────────
if (-not $SkipPublish) {
    # Clean previous publish output
    if (Test-Path $PublishDir) {
        Write-Host "`nCleaning previous publish output..." -ForegroundColor Yellow
        Remove-Item -Path $PublishDir -Recurse -Force
    }

    $publishArgs = @(
        "--configuration", $Configuration,
        "--runtime",       "win-x64",
        "--self-contained","true",
        "/p:PublishReadyToRun=true"
    )

    Write-Host "`n[1/2] Publishing Web service..." -ForegroundColor Cyan
    dotnet publish $WebProject @publishArgs -o "$PublishDir\web"
    if ($LASTEXITCODE -ne 0) { Write-Error "Web publish failed."; exit 1 }

    Write-Host "`n[2/2] Publishing Bot service..." -ForegroundColor Cyan
    dotnet publish $BotProject @publishArgs -o "$PublishDir\bot"
    if ($LASTEXITCODE -ne 0) { Write-Error "Bot publish failed."; exit 1 }

    Write-Host "`nPublish complete." -ForegroundColor Green
}
else {
    Write-Host "Skipping publish (--SkipPublish was set)." -ForegroundColor Yellow
    if (-not (Test-Path "$PublishDir\web") -or -not (Test-Path "$PublishDir\bot")) {
        Write-Error "publish\web or publish\bot not found. Run without -SkipPublish first."
        exit 1
    }
}

# ── Compile installer ─────────────────────────────────────────────────────────
Write-Host "`nCompiling installer with Inno Setup..." -ForegroundColor Cyan

$issFile = Join-Path $InstallerDir "setup.iss"
& $iscc $issFile "/DMyAppVersion=$Version"
if ($LASTEXITCODE -ne 0) { Write-Error "Inno Setup compilation failed."; exit 1 }

$installer = Get-ChildItem -Path $DistDir -Filter "*.exe" | Sort-Object LastWriteTime | Select-Object -Last 1
Write-Host ""
Write-Host "=== Build successful! ===" -ForegroundColor Green
Write-Host "Installer: $($installer.FullName)"
Write-Host ""
Write-Host "Prerequisites on the target machine:" -ForegroundColor Yellow
Write-Host "  • PostgreSQL 16+  (https://www.postgresql.org/download/windows/)"
Write-Host "  • RabbitMQ 3.x    (https://www.rabbitmq.com/install-windows.html)"
Write-Host "    (Erlang/OTP is required by RabbitMQ)"
