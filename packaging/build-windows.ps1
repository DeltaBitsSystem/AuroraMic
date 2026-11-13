param(
    [string]$Version = "3.0.0",
    [string]$Runtime = "win-x64"
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent (Split-Path -Parent $MyInvocation.MyCommand.Path)
$publish = Join-Path $root "publish\windows-$Runtime"
$zip = Join-Path $root "publish\AuroraMic-$Version-$Runtime.zip"

Write-Host "=== AuroraMic Windows Builder ==="
dotnet publish (Join-Path $root "AuroraMic.Server.Desktop\AuroraMic.Server.Desktop.fsproj") `
    -c Release -r $Runtime -p:Version=$Version -o $publish

Get-ChildItem -Path $publish -Recurse -Filter *.pdb | Remove-Item -Force
if (Test-Path $zip) { Remove-Item $zip }
Compress-Archive -Path (Join-Path $publish "*") -DestinationPath $zip
Write-Host "Output: $zip"
