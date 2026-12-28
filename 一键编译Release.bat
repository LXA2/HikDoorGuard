@echo off
setlocal
cd /d "%~dp0"
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0stop-running.ps1"
if errorlevel 1 goto failed
dotnet publish HikDoorGuard.csproj -c Release -r win-x64 --self-contained true -o "%~dp0artifacts\release"
if errorlevel 1 goto failed
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0package.ps1" -Publish "%~dp0artifacts\release"
if errorlevel 1 goto failed
echo Release package created.
pause
exit /b 0
:failed
echo Release build failed.
pause
exit /b 1
