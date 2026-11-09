# Installs CodeScout Git Hooks
Write-Host "Configuring Git to use .codescout/hooks..." -ForegroundColor Cyan
git config core.hooksPath .codescout/hooks
Write-Host "CodeScout Git hooks active! Pre-commit verification is now enabled." -ForegroundColor Green
