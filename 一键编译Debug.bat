@echo off
setlocal
cd /d "%~dp0"
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0stop-running.ps1"
if errorlevel 1 goto failed
dotnet build HikDoorGuard.csproj -c Debug -o "%~dp0artifacts\debug"
if errorlevel 1 goto failed
echo Debug output: %~dp0artifacts\debug
pause
exit /b 0
:failed
echo Debug build failed.
pause
exit /b 1
