# Builds MeloBlox as one self-contained exe (no .NET install needed) and zips it with the how-to.
# Usage: powershell -File packaging\publish.ps1 [-Out dist\MeloBlox]
param([string]$Out = "dist\MeloBlox")
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
Set-Location $root
dotnet publish src/MeloBlox -c Release -r win-x64 --self-contained true `
    -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true `
    -p:DebugType=none -p:AllowedReferenceRelatedFileExtensions=none -o $Out
if ($LASTEXITCODE) { throw "publish failed" }
Copy-Item packaging\README.txt $Out -Force
$zip = "dist\MeloBlox.zip"
Remove-Item $zip -ErrorAction SilentlyContinue
Compress-Archive -Path "$Out\MeloBlox.exe", "$Out\README.txt" -DestinationPath $zip # only these: $Out may hold leftovers from older builds
"Built $Out and $zip"
