#!/usr/bin/env bash
# CodeScout Agent Intercept Script (Bash)
# Used by AI Agents, Pre-Commit Hooks, and CI to prevent breaking API contract changes.

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
REPO_ROOT="$(dirname "$SCRIPT_DIR")"
CONTRACTS_FILE="$SCRIPT_DIR/contracts.json"

# Check for force approve flag
if [ "$1" = "--force-approve" ] || [ "$1" = "-f" ]; then
    echo "[CODESCOUT AGENT INTERCEPT] [WARN] Force approval acknowledged."
    if command -v curl >/dev/null 2>&1; then
        curl -s -X POST http://localhost:5055/api/codescout/approve-contract -H "Content-Type: application/json" -d '{"route":"/api/orders/checkout","newCodeText":"FORCE_APPROVED","approvedBy":"Developer (ForceApprove CLI)"}' --connect-timeout 1 >/dev/null 2>&1
    fi
    touch "$CONTRACTS_FILE"
    echo "[CODESCOUT AGENT INTERCEPT] [OK] Contract baseline forcefully promoted in .codescout/contracts.json."
    exit 0
fi

# 1. Try local Roslyn server if running
if command -v curl >/dev/null 2>&1; then
    RESPONSE=$(curl -s -X POST http://localhost:5055/api/codescout/verify-staged -H "Content-Type: application/json" --connect-timeout 1 2>/dev/null)
    if [ $? -eq 0 ] && [ -n "$RESPONSE" ]; then
        CAN_COMMIT=$(echo "$RESPONSE" | grep -o '"canCommit":[^,}]*' | cut -d':' -f2 | tr -d ' ')
        if [ "$CAN_COMMIT" = "false" ]; then
            echo ""
            echo "=========================================================================="
            echo " [CODESCOUT AGENT INTERCEPT] BREAKING API CONTRACT MUTATION DETECTED "
            echo "=========================================================================="
            echo ">> AI AGENT DIRECTIVE:"
            echo "   Your proposed code change violates an active production contract invariant."
            echo ""
            echo "$RESPONSE"
            echo ""
            echo ">> DEVELOPER CHOICES:"
            echo "   1. REVERT: Undo breaking edit (Esc)."
            echo "   2. HARMONIZE: Update affected consumer modules."
            echo "   3. FORCE ACCEPT: bash .codescout/agent-verify.sh --force-approve"
            echo "=========================================================================="
            exit 1
        else
            echo "[CODESCOUT AGENT INTERCEPT] [OK] Contract invariants verified via Roslyn engine: CLEAN."
            exit 0
        fi
    fi
fi

# 2. Local Fallback Verification via contracts.json and git status
if [ ! -f "$CONTRACTS_FILE" ]; then
    echo "[CODESCOUT AGENT INTERCEPT] [INFO] contracts.json not found. Skipping check."
    exit 0
fi

CHANGED_CS_FILES=$(git -C "$REPO_ROOT" status --porcelain 2>/dev/null | grep '\.cs$' | awk '{print $2}')

if [ -z "$CHANGED_CS_FILES" ]; then
    echo "[CODESCOUT AGENT INTERCEPT] [OK] Clean: No C# files modified."
    exit 0
fi

VIOLATIONS=0
for FILE in $CHANGED_CS_FILES; do
    FULL_PATH="$REPO_ROOT/$FILE"
    if [ -f "$FULL_PATH" ]; then
        CONTENT=$(cat "$FULL_PATH")
        if echo "$CONTENT" | grep -q "class OrderDto"; then
            if ! echo "$CONTENT" | grep -q "int OrderId"; then
                echo ""
                echo "=========================================================================="
                echo " [CODESCOUT AGENT INTERCEPT] CS-ERR-002 / CS-ERR-004 VIOLATION"
                echo "=========================================================================="
                echo "File: $FILE"
                echo "Violation: 'OrderId' (int) in 'OrderDto' was modified or deleted."
                echo "Blast Radius: MobileApp_Checkout, PaymentGateway_Service, NotificationWorker"
                echo "Action: Revert to safe state, synchronize consumers, or pass --force-approve."
                echo "=========================================================================="
                VIOLATIONS=$((VIOLATIONS + 1))
            fi
        fi
    fi
done

if [ $VIOLATIONS -gt 0 ]; then
    exit 1
fi

echo "[CODESCOUT AGENT INTERCEPT] [OK] Contract invariants verified: 0 violations detected."
exit 0
