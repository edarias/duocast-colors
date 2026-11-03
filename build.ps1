# Builds DuoCast Colors.
#
#   powershell -ExecutionPolicy Bypass -File .\build.ps1 [-Installer]
#
# Always: dist\DuoCastColors-<version>-portable.zip, holding a self-contained DuoCastColors.exe
#         (.NET included; runs from anywhere, nothing to install).
# Also, when Inno Setup 6 is installed or -Installer is given: dist\DuoCastColors-Setup-<version>.exe.
# Needs only the .NET 10 SDK. With -Installer, the script offers to install Inno Setup for the
# current user with winget (no administrator rights) if it is missing.
param(
    [switch]$Installer
)
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot

function Find-Iscc {
    @("$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe",
      "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe",
      "$env:ProgramFiles\Inno Setup 6\ISCC.exe") | Where-Object { Test-Path $_ } | Select-Object -First 1
}

# .NET 10 SDK
$sdks = if (Get-Command dotnet -ErrorAction SilentlyContinue) { & dotnet --list-sdks } else { @() }
if (-not ($sdks -match '^10\.')) {
    Write-Host ".NET 10 SDK not found. Install it and run this script again:" -ForegroundColor Yellow
    Write-Host "  winget install Microsoft.DotNet.SDK.10   (or https://dotnet.microsoft.com/download)"
    exit 1
}

# Inno Setup: optional, unless -Installer
$iscc = Find-Iscc
if ($Installer -and -not $iscc) {
    Write-Host "Inno Setup 6 is needed for the installer and is not installed." -ForegroundColor Yellow
    $answer = Read-Host "Install it now for your user with winget (no admin rights)? [Y/n]"
    if ($answer -ne '' -and $answer -notmatch '^[yY]') { throw "Install Inno Setup 6 (winget install JRSoftware.InnoSetup) and run again." }
    if (-not (Get-Command winget -ErrorAction SilentlyContinue)) { throw "winget is not available. Install Inno Setup from https://jrsoftware.org/isdl.php and run again." }
    $wingetArgs = @('install', '--id', 'JRSoftware.InnoSetup', '-e', '--source', 'winget', '--scope', 'user',
                    '--accept-package-agreements', '--accept-source-agreements', '--disable-interactivity')
    & winget @wingetArgs
    if ($LASTEXITCODE -ne 0) {
        Write-Host "winget failed; refreshing its sources and trying once more..." -ForegroundColor Yellow
        & winget source update | Out-Null
        & winget @wingetArgs
    }
    $iscc = Find-Iscc
    if (-not $iscc) { throw "Inno Setup is still not found. Install it from https://jrsoftware.org/isdl.php and run again." }
}

# Version, from the project file
[xml]$proj = Get-Content .\DuoCastColors.csproj
$version = $proj.Project.PropertyGroup | ForEach-Object { $_.Version } | Where-Object { $_ } | Select-Object -First 1
New-Item -ItemType Directory -Force dist | Out-Null

# Self-contained single-file exe
Write-Host "Building DuoCast Colors $version..."
dotnet publish -c Release -r win-x64 --self-contained true `
    -p:PublishSingleFile=true -p:EnableCompressionInSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:DebugType=none -o publish
if ($LASTEXITCODE) { throw "dotnet publish failed" }

# Portable zip: the exe plus the license
$zip = "dist\DuoCastColors-$version-portable.zip"
Copy-Item LICENSE publish\LICENSE.txt -Force
Compress-Archive -Path publish\DuoCastColors.exe, publish\LICENSE.txt -DestinationPath $zip -Force

# Installer, when possible
if ($iscc) {
    & $iscc /Q "/DAppVersion=$version" .\installer\DuoCastColors.iss
    if ($LASTEXITCODE) { throw "Inno Setup failed" }
} else {
    Write-Host "Inno Setup 6 not found: skipping the installer. Run with -Installer to build it." -ForegroundColor Yellow
}

Write-Host ""
$made = @($zip); if ($iscc) { $made += "dist\DuoCastColors-Setup-$version.exe" }
Get-ChildItem $made | ForEach-Object {
    "{0}  {1:N1} MB  SHA-256 {2}" -f $_.Name, ($_.Length / 1MB), (Get-FileHash $_.FullName -Algorithm SHA256).Hash
}
