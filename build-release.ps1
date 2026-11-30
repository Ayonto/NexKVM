# Builds a single, self-contained NexKVM.exe (no .NET install needed to run it) and zips it.
# Usage:  powershell -ExecutionPolicy Bypass -File build-release.ps1
$ErrorActionPreference = "Stop"

$proj = Join-Path $PSScriptRoot "NexKVM.csproj"
$outDir = Join-Path $PSScriptRoot "publish"
$stage = Join-Path $PSScriptRoot "obj\publish-win-x64"

Write-Host "Publishing self-contained single-file exe..." -ForegroundColor Cyan
dotnet publish $proj -c Release -r win-x64 --self-contained true `
    -p:PublishSingleFile=true `
    -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:EnableCompressionInSingleFile=true `
    -o $stage
if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed (exit $LASTEXITCODE)." }

$stagedExe = Join-Path $stage "NexKVM.exe"
if (-not (Test-Path -LiteralPath $stagedExe)) { throw "Build failed: NexKVM.exe not found." }
$null = New-Item -Path $outDir -ItemType Directory -Force
$exe = Join-Path $outDir "NexKVM.exe"
# Replace the file itself so Explorer sees a new item and reloads its icon.
Move-Item -LiteralPath $stagedExe -Destination $exe -Force
$symbols = Join-Path $stage "NexKVM.pdb"
if (Test-Path -LiteralPath $symbols) { Move-Item -LiteralPath $symbols -Destination $outDir -Force }

$zip = Join-Path $PSScriptRoot "NexKVM-win-x64.zip"
if (Test-Path $zip) { Remove-Item $zip -Force }
$fontLicense = Join-Path $PSScriptRoot "assets\fonts\OFL.txt"
$appLicense = Join-Path $PSScriptRoot "LICENSE"
Compress-Archive -LiteralPath $exe, $appLicense, $fontLicense -DestinationPath $zip
Copy-Item -LiteralPath $zip -Destination (Join-Path $outDir "NexKVM.zip") -Force

$size = [math]::Round((Get-Item $exe).Length / 1MB, 1)
Write-Host "Done." -ForegroundColor Green
Write-Host "  exe: $exe  ($size MB)"
Write-Host "  zip: $zip"
