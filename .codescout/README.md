# CodeScout Workspace Directory (.codescout)

This folder contains all configuration, invariant baseline contracts, Git hooks, and scripts for **CodeScout**.

---

### Files in this Directory

| File | Purpose |
| :--- | :--- |
| **`contracts.json`** | The sovereign API contract baseline for this project. Tracks routes, DTOs, data types, and consumer dependencies. |
| **`codescout-agent-guard.yml`** | GitHub Actions CI/CD workflow template to block breaking PRs on GitHub. |
| **`agent-verify.ps1`** | PowerShell script to verify C# code against contract invariants (CS-ERR-001 to CS-ERR-007). |
| **`agent-verify.bat`** | Windows Command Prompt launcher for `agent-verify.ps1`. |
| **`agent-verify.sh`** | Bash script for Linux, macOS, and Git Bash. |
| **`hooks/pre-commit`** | Git hook that intercepts `git commit` if breaking changes are detected. |
| **`hooks/install-hooks.ps1`** | 1-click script to configure `git config core.hooksPath .codescout/hooks`. |
| **`hooks/install-hooks.bat`** | Windows batch installer for the Git pre-commit hook. |
