param([string]$Publish = (Join-Path $PSScriptRoot 'artifacts\release'))
$ErrorActionPreference = 'Stop'
$package = Join-Path (Split-Path -Parent $publish) 'HikDoorGuard-win-x64.zip'
$files = @(Get-ChildItem -LiteralPath $publish -File | Where-Object {
    $_.Extension -in '.exe', '.dll'
} | Select-Object -ExpandProperty FullName)
$com = Join-Path $publish 'HCNetSDKCom'
if (!(Test-Path (Join-Path $publish 'HikDoorGuard.exe'))) { throw 'Missing executable' }
if (!(Test-Path $com)) { throw 'Missing SDK components' }
$files += $com
Compress-Archive -LiteralPath $files -DestinationPath $package -Force
Write-Host "Package created: $package"
