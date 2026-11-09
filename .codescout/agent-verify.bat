@echo off
REM CodeScout Agent Intercept Script (Windows Batch)
REM Calls PowerShell agent-verify.ps1 with execution policy bypass

powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0agent-verify.ps1" %*
exit /b %ERRORLEVEL%
