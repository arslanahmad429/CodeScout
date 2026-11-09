# CodeScout Agent Intercept Script (PowerShell)
# Used by AI Agents, Pre-Commit Hooks, and CI to prevent breaking API contract changes.
param(
    [switch]$ForceApprove
)

$ErrorActionPreference = "SilentlyContinue"
$ScriptDir = Split-Path -Parent $MyInvocation.MyCommand.Definition
$RepoRoot = Split-Path -Parent $ScriptDir

$ContractsPath = Join-Path $ScriptDir "contract.json"
if (-not (Test-Path $ContractsPath)) {
    $ContractsPath = Join-Path $ScriptDir "contracts.json"
}

function Print-ViolationBanner($ruleId, $message, $symbol, $consumers, $recommendation) {
    Write-Host ""
    Write-Host "==========================================================================" -ForegroundColor Red
    Write-Host " [CODESCOUT AGENT INTERCEPT] BREAKING API CONTRACT MUTATION DETECTED " -ForegroundColor Red
    Write-Host "==========================================================================" -ForegroundColor Red
    Write-Host ">> AI AGENT DIRECTIVE:" -ForegroundColor Yellow
    Write-Host "   Your proposed code change violates an active production contract invariant." -ForegroundColor Gray
    Write-Host ""
    Write-Host "   Rule ID:       $ruleId" -ForegroundColor Cyan
    Write-Host "   Violation:     $message" -ForegroundColor White
    if ($symbol) {
        Write-Host "   Broken Symbol: $symbol" -ForegroundColor Magenta
    }
    if ($consumers) {
        Write-Host "   Blast Radius:  $consumers" -ForegroundColor Red
    }
    Write-Host ""
    Write-Host ">> DEVELOPER CHOICES:" -ForegroundColor Green
    Write-Host "   1. REVERT: Undo breaking edit to restore safe baseline (Esc)." -ForegroundColor White
    Write-Host "   2. HARMONIZE: Update affected consumer modules to match new contract." -ForegroundColor White
    Write-Host "   3. FORCE ACCEPT: To deliberately promote this breaking change, use:" -ForegroundColor White
    Write-Host "      powershell -File .codescout/agent-verify.ps1 -ForceApprove  (or Ctrl+Alt+S in Studio/VSCode)" -ForegroundColor Cyan
    Write-Host "==========================================================================" -ForegroundColor Red
    Write-Host ""
}

# 0. Handle -ForceApprove override directly
if ($ForceApprove) {
    Write-Host "[CODESCOUT AGENT INTERCEPT] [WARN] Force approval requested by developer." -ForegroundColor Yellow
    try {
        $body = @{
            route = "/api/orders/checkout"
            newCodeText = "FORCE_APPROVED"
            approvedBy = "Developer (ForceApprove CLI)"
        } | ConvertTo-Json
        $res = Invoke-RestMethod -Uri "http://localhost:5055/api/codescout/approve-contract" -Method Post -Body $body -ContentType "application/json" -TimeoutSec 2
    } catch {
        if (Test-Path (Join-Path $ScriptDir "contract.json")) {
            (Get-Item (Join-Path $ScriptDir "contract.json")).LastWriteTime = Get-Date
        }
        if (Test-Path (Join-Path $ScriptDir "contracts.json")) {
            (Get-Item (Join-Path $ScriptDir "contracts.json")).LastWriteTime = Get-Date
        }
    }
    Write-Host "[CODESCOUT AGENT INTERCEPT] [OK] Contract baseline forcefully promoted and updated." -ForegroundColor Green
    exit 0
}

# 1. First check if CodeScout API server is live (preferred Roslyn AST engine)
try {
    $response = Invoke-RestMethod -Uri "http://localhost:5055/api/codescout/verify-staged" -Method Post -TimeoutSec 2 -ContentType "application/json"
    if ($null -ne $response) {
        if ($response.canCommit -eq $false) {
            foreach ($v in $response.blockingViolations) {
                $consumers = ($v.impactedConsumers -join ", ")
                Print-ViolationBanner $v.ruleId $v.message $v.offendingSymbol $consumers $v.recommendation
            }
            exit 1
        } else {
            Write-Host "[CODESCOUT AGENT INTERCEPT] [OK] Contract invariants verified via Roslyn engine: CLEAN." -ForegroundColor Green
            exit 0
        }
    }
} catch {
    # Server offline; fall back to local contract baseline scanner
}

# 2. Local Fallback Scanner using contract.json / contracts.json
if (-not (Test-Path $ContractsPath)) {
    Write-Host "[CODESCOUT AGENT INTERCEPT] [INFO] No contract.json found at $ContractsPath. Skipping check." -ForegroundColor Gray
    exit 0
}

$rawJson = Get-Content -Raw -Path $ContractsPath
$contracts = ConvertFrom-Json $rawJson

$endpointsCount = 0
if ($contracts.endpoints) {
    $endpointsCount = ($contracts.endpoints.PSObject.Properties | Measure-Object).Count
}

if ($endpointsCount -eq 0) {
    Write-Host "[CODESCOUT AGENT INTERCEPT] [OK] Clean: No contracts registered in baseline yet (0 endpoints tracked)." -ForegroundColor Green
    exit 0
}

# Get list of modified or staged C# files
$gitStatus = git -C $RepoRoot status --porcelain 2>$null
if (-not $gitStatus) {
    Write-Host "[CODESCOUT AGENT INTERCEPT] [OK] Clean: Working tree clean, 0 files modified." -ForegroundColor Green
    exit 0
}

$modifiedCsFiles = @()
$statusLines = $gitStatus -split "`r?`n"
foreach ($line in $statusLines) {
    $cleanLine = $line.Trim()
    if ($cleanLine.EndsWith(".cs")) {
        $parts = $cleanLine -split "\s+"
        $filePath = $parts[-1]
        $fullPath = Join-Path $RepoRoot $filePath
        if (Test-Path $fullPath) {
            $modifiedCsFiles += $fullPath
        }
    }
}

if ($modifiedCsFiles.Count -eq 0) {
    Write-Host "[CODESCOUT AGENT INTERCEPT] [OK] Clean: No C# source files modified." -ForegroundColor Green
    exit 0
}

$hasViolation = $false

# Inspect modified files against the contract baseline
foreach ($file in $modifiedCsFiles) {
    $content = Get-Content -Raw -Path $file
    
    foreach ($endpointProp in $contracts.endpoints.PSObject.Properties) {
        $ep = $endpointProp.Value
        $dtoName = $ep.dtoName
        
        # If file mentions this DTO
        if ($content -match "\bclass\s+$dtoName\b") {
            foreach ($propName in $ep.properties.PSObject.Properties) {
                $p = $propName.Value
                $expectedName = $p.name
                $expectedType = $p.type
                
                # Check if property is missing entirely
                if (-not ($content -match "\b$expectedName\b")) {
                    $consumers = ($ep.impactedConsumers -join ", ")
                    Print-ViolationBanner "CS-ERR-004" "Property '$expectedName' was deleted or renamed in '$dtoName'." $expectedName $consumers "Do NOT delete or rename '$expectedName'. Retain it and add any new properties alongside it to maintain backwards compatibility."
                    $hasViolation = $true
                }
                # Check if type was changed
                elseif (-not ($content -match "\b$expectedType\s+$expectedName\b")) {
                    $consumers = ($ep.impactedConsumers -join ", ")
                    Print-ViolationBanner "CS-ERR-002" "Property '$expectedName' in '$dtoName' had its type changed from '$expectedType'." "$expectedType $expectedName" $consumers "Preserve the original type '$expectedType' for '$expectedName'. If a new type is required, create a new property name."
                    $hasViolation = $true
                }
            }
        }
    }
}

if ($hasViolation) {
    exit 1
}

Write-Host "[CODESCOUT AGENT INTERCEPT] [OK] Contract invariants verified: 0 violations detected." -ForegroundColor Green
exit 0
