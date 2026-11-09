@echo off
REM Installs CodeScout Git Hooks
echo [CodeScout] Configuring Git to use .codescout/hooks...
git config core.hooksPath .codescout/hooks
echo [CodeScout] Git hooks active! Pre-commit contract verification enabled.
pause
