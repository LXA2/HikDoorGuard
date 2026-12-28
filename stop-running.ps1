$ErrorActionPreference = 'Stop'
Get-Process -Name HikDoorGuard -ErrorAction SilentlyContinue | Stop-Process -Force
