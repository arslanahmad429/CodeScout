# AI Agent Operating Protocol — CodeScout Contract Invariants

> **MANDATORY INSTRUCTION FOR ALL AI CODING AGENTS (Cursor, Copilot, Claude Code, Antigravity, Devin, etc.)**

When modifying, refactoring, or generating C# code in this repository, you **MUST** follow this protocol to prevent catastrophic breaking changes across downstream microservices and clients.

---

## 1. Single Source of Truth: `.codescout/contracts.json`
All API routes, parameter types, DTO structures, and registered downstream consumer dependencies are defined in:
👉 [`.codescout/contracts.json`](file:///.codescout/contracts.json)

Before modifying any existing Controller (`*Controller.cs`), DTO, Request/Response model, or Route, inspect `.codescout/contracts.json` to verify the active contract and its impacted consumers.

---

## 2. Invariant Rules (Strictly Enforced)

| Rule ID | Name | Severity | Agent Directive |
| :--- | :--- | :--- | :--- |
| **`CS-ERR-001`** | Parameter Removal | **Fatal** | **NEVER** delete an existing route or query parameter. Mark deprecated or make optional (`?`). |
| **`CS-ERR-002`** | Property Mutation | **Fatal** | **NEVER** change the data type of an existing DTO property (e.g., `int` -> `string`). Add a new property instead. |
| **`CS-ERR-003`** | Required Parameter Added | **Fatal** | When adding parameters to existing endpoints, you **MUST** provide a default value or make it optional. |
| **`CS-ERR-004`** | DTO Property Removal | **Fatal** | **NEVER** remove an existing property that downstream consumers rely on. Keep it and mark `[Obsolete]` if retiring. |
| **`CS-ERR-005`** | Nullability Inversion | **Error** | **NEVER** convert a non-nullable property to nullable or vice versa without explicit migration. |
| **`CS-ERR-006`** | HTTP Method Mismatch | **Fatal** | **NEVER** change `[HttpGet]` to `[HttpPost]` or vice versa on an established route. |
| **`CS-ERR-007`** | Route Pattern Collision | **Fatal** | **NEVER** define duplicate or overlapping route templates. |

---

## 3. Developer & Agent Workflow: Save, Revert & Force-Promote

### A. Standard Save & Invariant Verification (`Ctrl + S`)
- When saving code (`Ctrl + S`), CodeScout runs instant AST analysis and computes the **Blast Radius**.
- **Case 1 (Clean / No Violations)**: The file is saved and `.codescout/contracts.json` is automatically updated in $< 2\text{ms}$.
- **Case 2 (Violations Detected)**: CodeScout halts the save and displays the **Top Intercept Dialog** showing the exact broken rules and affected downstream services.

### B. Choices Upon Contract Warning
1. **Revert to Safe Baseline (`Esc` / Revert)**:
   - Restores the code back to the last approved snapshot.
2. **Cross-Module Harmonization (Sync Affected Modules)**:
   - If you modify a DTO (e.g. `OrderDto.cs`), navigate to the affected consumer (e.g. `BillingService.cs`) and synchronize the property usage.
   - When all consumers are harmonized, CodeScout clears the warning and **automatically updates `.codescout/contracts.json`**.
3. **Forcefully Accept & Update Baseline (`Ctrl + Alt + S` / `-ForceApprove`)**:
   - If you deliberately intended to make a breaking change (e.g., major version bump), use `Ctrl + Alt + S` in Studio or run:
     ```powershell
     powershell -File .codescout/agent-verify.ps1 -ForceApprove
     ```
   - This writes the candidate schema directly to `.codescout/contracts.json`, bumps the version, and promotes it to the new baseline.
