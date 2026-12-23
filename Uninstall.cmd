@echo off
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0Uninstall.ps1" %*
set result=%ERRORLEVEL%
if not defined EASYCOLOR_NONINTERACTIVE pause
exit /b %result%
