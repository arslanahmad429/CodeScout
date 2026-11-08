# CodeScout

> **A Proactive API Contract Sentinel and Architectural Impact Analysis Engine**  
> *Intercepting breaking API changes, schema drifts, and transitive blast radius in the active IDE buffer — before Git commit.*

[![.NET 10](https://img.shields.io/badge/.NET-10.0-512BD4?logo=dotnet)](https://dotnet.microsoft.com/)
[![C# 13](https://img.shields.io/badge/C%23-13.0-239120?logo=csharp)](https://docs.microsoft.com/en-us/dotnet/csharp/)
[![Roslyn AST](https://img.shields.io/badge/Roslyn-Compiler%20AST-blue?logo=visualstudio)](https://github.com/dotnet/roslyn)
[![Architecture](https://img.shields.io/badge/Architecture-AST%20Static%20Analysis-orange)](#system-architecture)
[![License](https://img.shields.io/badge/License-Proprietary-red)](#license)

---

## 📌 Executive Summary & Core Thesis

In modern microservice and distributed enterprise architectures, **API contracts are fragile agreements**. When a backend engineer renames a property in a Data Transfer Object (DTO), alters an HTTP verb, or mutates an endpoint route, the local build often succeeds because internal references compile cleanly. 

However, **downstream consumers (web frontends, mobile clients, external integrations, partner APIs)** break catastrophically in production.

### The Fundamental Flaw of Traditional Tools
Traditional Developer Tooling suffers from **Architectural Blindness**:
1. **Git Diff is purely textual**: Git views code as lines of text with green additions and red deletions. It cannot differentiate between a harmless comment edit and a breaking semantic schema contract alteration.
2. **CI/CD Pipelines are too late**: Running Postman/Newman contract assertions or Spectral lint checks inside GitHub Actions takes minutes to fire. By then, the developer has already context-switched or pushed broken code to remote branches.

### The CodeScout Solution
**CodeScout operates inside the developer's edit loop.** By tapping directly into the compiler's Abstract Syntax Tree (**Roslyn AST**), CodeScout parses code in memory as the developer types. In sub-millisecond intervals, it extracts API routes, HTTP verbs, parameters, and payload schemas, compares them against the canonical contract baseline, and instantly computes the **Transitive Blast Radius**.

```
┌─────────────────────────────────────────────────────────────┐
│                       Developer Types                       │
│  [ OrderController.cs : public IActionResult Get(string id) ]
└──────────────────────────────┬──────────────────────────────┘
                               │ (Keystroke / Save)
                               ▼
┌─────────────────────────────────────────────────────────────┐
│             CodeScout Roslyn AST Parser Engine              │
│       • In-Memory Syntax Tree Extraction (<5ms)             │
│       • Semantic Model Parameter & Route Introspection       │
└──────────────────────────────┬──────────────────────────────┘
                               │
                               ▼
┌─────────────────────────────────────────────────────────────┐
│                  Contract Semantic Diff                     │
│       Baseline: [id: int] ──► Buffer: [id: string]          │
│       Result: ⚠️ BREAKING CHANGE (Parameter Type Shift)      │
└──────────────────────────────┬──────────────────────────────┘
                               │
                               ▼
┌─────────────────────────────────────────────────────────────┐
│                Transitive Blast-Radius Graph                │
│    ├── 🛑 MobileApp_Checkout (Android/iOS Client)           │
│    ├── 🛑 Web_PaymentGateway (Payment Microservice)         │
│    └── ⚠️ Analytics_Worker (Event Stream Ingestion)         │
└─────────────────────────────────────────────────────────────┘
```

---

## ✨ Key Capabilities

- **⚡ Zero-Latency In-Memory AST Extraction**: Uses `Microsoft.CodeAnalysis.CSharp` (Roslyn) to introspect controllers, action methods, attributes (`[HttpGet]`, `[HttpPost]`, `[Route]`), and model classes without requiring project compilation.
- **🛡️ Contract Baseline Diffing**: Compares active buffer schemas against a known baseline registry to detect:
  - Route deletions and path modifications
  - HTTP Verb changes (e.g., `POST` -> `PUT`)
  - Route, query, and header parameter deletions or type conversions
  - DTO property deletions and renames
  - Required vs. optional field mutations
- **🌐 Transitive Blast-Radius Radar**: Tracks upstream and downstream service dependencies and produces a real-time impact graph showing every service compromised by a change.
- **💻 Mini VS Code Interactive Playground**: Fully integrated browser-based Monaco editor with file tree, diagnostics problems panel, and live blast-radius visualizer.
- **🩺 Enterprise Contract Audit Dashboard**: High-level telemetry calculating system-wide **API Contract Health Scores**, pending breaking changes, and risk velocity.

---

## 🏗️ System Architecture

CodeScout is architected into four decoupled subsystems:

```mermaid
flowchart TD
    subgraph IDE ["Active Developer Buffer"]
        Monaco["Monaco Web Editor / VS Code"]
        Buffer["In-Memory Code Stream"]
    end

    subgraph Core ["CodeScout Sentinel Core"]
        Roslyn["AstParserService (Roslyn AST)"]
        Registry["ContractRegistryService (Baseline)"]
        Diff["ContractDiffEngine (Semantic Evaluator)"]
        Radar["DiagnosticMessageFactory (Blast Radius)"]
    end

    subgraph UI ["Presentation & Analytics"]
        API["CodeScoutApiController (/api/sentinel)"]
        PlaygroundView["Playground (Mini-VS Code)"]
        AuditView["Audit Dashboard (Health Score)"]
    end

    Buffer -->|"POST Source Code"| API
    API --> Roslyn
    Roslyn -->|"Extracted Contract"| Diff
    Registry -->|"Canonical Baseline"| Diff
    Diff -->|"Detected Violations"| Radar
    Radar -->|"JSON Diagnostic Payload"| API
    API -->|"Real-Time Squiggles & Radar"| PlaygroundView
    API --> AuditView
```

### Diagnostics Codes
| Code | Severity | Description |
| :--- | :---: | :--- |
| `CS-ERR-001` | **Breaking** | API Endpoint Route Modified or Removed |
| `CS-ERR-002` | **Breaking** | HTTP Verb / Action Method Mismatch |
| `CS-ERR-003` | **Breaking** | Parameter Removed from Existing Contract |
| `CS-ERR-004` | **Breaking** | Parameter Type Changed (e.g., `int` -> `string`) |
| `CS-ERR-005` | **Warning** | New Required Parameter Added to Existing Endpoint |
| `CS-ERR-006` | **Breaking** | DTO Property Removed or Renamed |
| `CS-ERR-007` | **Info** | Non-breaking Contract Addition (New Optional Field) |
| `CS-ERR-008` | **Warning** | Deprecated Endpoint Still Receiving Traffic |

---

## 📂 Repository Structure

```
CodeScout/
├── .gitignore                      # Tailored .NET, Visual Studio & OS ignore rules
├── README.md                       # Architectural specification and documentation
├── CodeScoutWeb/                   # Core ASP.NET Core MVC Application
│   ├── Controllers/
│   │   ├── HomeController.cs       # View routing (Landing, Playground, Audit, Extensions)
│   │   └── CodeScoutApiController.cs # REST API for live AST analysis & diffing
│   ├── Models/
│   │   └── ContractModels.cs       # AST contracts, DTO representations & diagnostics
│   ├── Services/
│   │   ├── AstParserService.cs     # Roslyn SyntaxTree & Node Visitor implementations
│   │   ├── ContractRegistryService.cs # Baseline contract catalog & mock downstream consumers
│   │   ├── ContractDiffEngine.cs   # Semantic breaking-change comparator
│   │   └── DiagnosticMessageFactory.cs # Blast-radius & remediation guidance generator
│   ├── Views/
│   │   ├── Home/
│   │   │   ├── Index.cshtml        # Pitch landing page with Git Diff comparison
│   │   │   ├── Playground.cshtml   # Interactive Mini VS Code Monaco workbench
│   │   │   ├── Audit.cshtml        # System-wide contract health & impact audit
│   │   │   └── Extensions.cshtml   # VS Code marketplace gateway & installation guide
│   │   └── Shared/
│   │       ├── _Layout.cshtml      # Obsidian DevTools master frame
│   │       └── _ValidationScriptsPartial.cshtml
│   ├── Properties/
│   │   └── launchSettings.json     # Local development endpoints (Port 5055)
│   ├── wwwroot/                    # Static assets, CSS tokens, and Monaco scripts
│   ├── appsettings.json            # Runtime application configuration
│   ├── CodeScoutWeb.csproj         # Project manifest with Roslyn dependencies
│   └── Program.cs                  # Dependency injection container & middleware pipeline
```

---

## 🚀 Quick Start Guide

### Prerequisites
- [.NET 10.0 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) or later
- Visual Studio 2022 / VS Code / JetBrains Rider

### Local Setup & Execution

1. **Clone the Private Repository**:
   ```bash
   git clone https://github.com/arslanahmad429/CodeScout.git
   cd CodeScout/CodeScoutWeb
   ```

2. **Restore NuGet Packages**:
   ```bash
   dotnet restore
   ```

3. **Build the Solution**:
   ```bash
   dotnet build
   ```

4. **Launch the Sentinel Application**:
   ```bash
   dotnet run --urls "http://localhost:5055"
   ```

5. **Open in Browser**:
   - **Landing Page**: [http://localhost:5055](http://localhost:5055)
   - **Interactive Monaco Playground**: [http://localhost:5055/playground](http://localhost:5055/playground)
   - **Contract Health Audit**: [http://localhost:5055/audit](http://localhost:5055/audit)
   - **Extension Hub**: [http://localhost:5055/extensions](http://localhost:5055/extensions)

---

## 🗺️ Polyglot Multi-Language Roadmap

CodeScout is designed with a three-tier language strategy:

```mermaid
timeline
    title CodeScout Language Support Expansion
    Tier 1 (Current) : C# & ASP.NET Core : Microsoft Roslyn AST Engine : Controller & Minimal API Interception
    Tier 2 (Phase 2) : TypeScript & Node.js : TypeScript Compiler API / Babel AST : Express, NestJS, Next.js Routes
    Tier 3 (Phase 3) : Python & FastAPI : Tree-Sitter & Pydantic AST : FastAPI & Django REST Framework
```

---

## 🎓 Academic Metadata

- **Project**: CodeScout (API Contract Sentinel & Architectural Impact Analysis Engine)
- **Course**: Enterprise Web Application Development / Software Engineering
- **Department**: Department of Software Engineering
- **Institution**: Punjab University College of Information Technology (PUCIT), University of the Punjab
- **Author**: Arslan Ahmad (Roll No: `BSEF24M529`)

---

## 📄 License
Confidential & Proprietary. All rights reserved. Developed for academic submission and enterprise intellectual property.
