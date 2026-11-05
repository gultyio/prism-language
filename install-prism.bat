@echo off
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0install-prism.ps1" %*
exit /b %ERRORLEVEL%
