@echo off
setlocal
powershell.exe -NoProfile -File "%~dp0run\msc-ui.ps1" -Action Restore
if errorlevel 1 (pause & exit /b 1)
pause
