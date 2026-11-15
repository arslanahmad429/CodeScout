<#
.SYNOPSIS
    Automated IIS Publication & Deployment Script for CodeScoutWeb
    Course: Enterprise Web Application Development (PUCIT)
    Roll Number: BSEF24M529
#>

Write-Host "==========================================================" -ForegroundColor Cyan
Write-Host "   CodeScoutWeb — Local IIS Publication Script" -ForegroundColor Cyan
Write-Host "==========================================================" -ForegroundColor Cyan

$scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Definition
$publishDir = Join-Path $scriptDir "bin\Release\net10.0\publish"

Write-Host "[1/4] Cleaning previous publish output..." -ForegroundColor Yellow
if (Test-Path $publishDir) {
    Remove-Item -Path $publishDir -Recurse -Force -ErrorAction SilentlyContinue
}

Write-Host "[2/4] Compiling and publishing ASP.NET Core MVC application..." -ForegroundColor Yellow
dotnet publish "$scriptDir\CodeScoutWeb.csproj" -c Release -o $publishDir --nologo

if ($LASTEXITCODE -ne 0) {
    Write-Host "[ERROR] dotnet publish failed. Check compiler errors." -ForegroundColor Red
    exit 1
}

Write-Host "[3/4] Ensuring IIS runtime directories and web.config are present..." -ForegroundColor Yellow
$logsDir = Join-Path $publishDir "logs"
if (!(Test-Path $logsDir)) {
    New-Item -ItemType Directory -Path $logsDir -Force | Out-Null
}

# Verify web.config presence
$webConfigFile = Join-Path $publishDir "web.config"
if (Test-Path $webConfigFile) {
    Write-Host "[OK] web.config successfully copied to publish root." -ForegroundColor Green
} else {
    Write-Host "[WARNING] web.config was not automatically copied. Copying from project root..." -ForegroundColor Yellow
    Copy-Item -Path (Join-Path $scriptDir "web.config") -Destination $publishDir -Force
}

Write-Host "[4/4] Publish succeeded!" -ForegroundColor Green
Write-Host ""
Write-Host "----------------------------------------------------------" -ForegroundColor DarkCyan
Write-Host "PHYSICAL PUBLISH PATH FOR IIS:" -ForegroundColor White
Write-Host "  $publishDir" -ForegroundColor Yellow
Write-Host "----------------------------------------------------------" -ForegroundColor DarkCyan
Write-Host ""
Write-Host "QUICK IIS SETUP INSTRUCTIONS (FOR TEACHER DEMO):" -ForegroundColor Cyan
Write-Host "1. Open IIS Manager (Win + R -> inetmgr)." -ForegroundColor White
Write-Host "2. In Application Pools -> Add Application Pool:" -ForegroundColor White
Write-Host "   - Name: CodeScoutPool" -ForegroundColor Gray
Write-Host "   - .NET CLR Version: 'No Managed Code' (Crucial for ASP.NET Core In-Process)" -ForegroundColor Gray
Write-Host "   - Managed pipeline mode: Integrated" -ForegroundColor Gray
Write-Host "3. In Sites -> Add Website:" -ForegroundColor White
Write-Host "   - Site name: CodeScoutWeb" -ForegroundColor Gray
Write-Host "   - Application pool: CodeScoutPool" -ForegroundColor Gray
Write-Host "   - Physical path: $publishDir" -ForegroundColor Gray
Write-Host "   - Port: 8080 (or any free port, e.g. 5031)" -ForegroundColor Gray
Write-Host "4. Folder Permissions:" -ForegroundColor White
Write-Host "   - Right-click '$publishDir' -> Properties -> Security -> Edit" -ForegroundColor Gray
Write-Host "   - Add 'IIS_IUSRS' and grant Read & Execute, List, and Write permissions (for SQLite codescout.db)." -ForegroundColor Gray
Write-Host "5. Open in browser: http://localhost:8080" -ForegroundColor Green
Write-Host "==========================================================" -ForegroundColor Cyan
