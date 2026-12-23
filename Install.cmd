@echo off
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0Install.ps1" %*
set result=%ERRORLEVEL%
if not defined EASYCOLOR_NONINTERACTIVE pause
exit /b %result%
