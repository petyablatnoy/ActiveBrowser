param(
    [string]$Configuration = "Release",
    [string]$Version = "0.2.0",
    [string]$Runtime = "win-x64"
)

$ErrorActionPreference = "Stop"

$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$publishDir = Join-Path $root "publish"
$distDir = Join-Path $root "dist"
$nsiPath = Join-Path $root "installer\ActiveBrowser.nsi"
$setupPath = Join-Path $distDir "ActiveBrowserSetup-$Version.exe"

New-Item -ItemType Directory -Force -Path $distDir | Out-Null
if (Test-Path $setupPath) {
    Remove-Item -LiteralPath $setupPath -Force
}

function Invoke-Checked {
    param(
        [Parameter(Mandatory = $true)]
        [string]$FilePath,
        [Parameter(Mandatory = $true)]
        [string[]]$Arguments
    )

    & $FilePath @Arguments
    if ($LASTEXITCODE -ne 0) {
        throw "$FilePath failed with exit code $LASTEXITCODE"
    }
}

Get-Process ActiveBrowser -ErrorAction SilentlyContinue |
    Where-Object { $_.Path -like "$root\*" } |
    Stop-Process -Force

if (Test-Path $publishDir) {
    Remove-Item -LiteralPath $publishDir -Recurse -Force
}

Invoke-Checked dotnet `
    @(
        "publish",
        (Join-Path $root "BrowserRouter.App\BrowserRouter.App.csproj"),
        "-c",
        $Configuration,
        "-r",
        $Runtime,
        "--self-contained",
        "true",
        "-p:Version=$Version",
        "-p:PublishSingleFile=true",
        "-p:IncludeNativeLibrariesForSelfExtract=true",
        "-p:EnableCompressionInSingleFile=true",
        "-p:DebugType=none",
        "-p:DebugSymbols=false",
        "-o",
        $publishDir
    )

$makeNsisCmd = Get-Command makensis.exe -ErrorAction SilentlyContinue
$makeNsis = if ($makeNsisCmd) { $makeNsisCmd.Source } else { $null }
if (-not $makeNsis) {
    $candidates = @(
        "${env:ProgramFiles}\NSIS\makensis.exe",
        "${env:ProgramFiles(x86)}\NSIS\makensis.exe"
    )

    $makeNsis = $candidates | Where-Object { Test-Path $_ } | Select-Object -First 1
}

if (-not $makeNsis) {
    throw "NSIS was not found. Install NSIS, then run .\build-installer.ps1 again."
}

Invoke-Checked $makeNsis `
    @(
        "/INPUTCHARSET",
        "UTF8",
        "/DVERSION=$Version",
        "/DPUBLISH_DIR=$publishDir",
        "/DOUTPUT_FILE=$setupPath",
        $nsiPath
    )

Write-Host "Installer created: $setupPath"
