@echo off
setlocal
powershell.exe -NoProfile -File "%~dp0run\msc-ui.ps1" -Action Install
if errorlevel 1 (pause & exit /b 1)
pause
