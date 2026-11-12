import os
import docx
from docx import Document
from docx.shared import Inches, Pt, RGBColor
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.enum.table import WD_TABLE_ALIGNMENT
from docx.oxml import OxmlElement, parse_xml
from docx.oxml.ns import nsdecls, qn

def set_cell_background(cell, hex_color):
    shading_elm = parse_xml(f'<w:shd {nsdecls("w")} w:fill="{hex_color}"/>')
    cell._tc.get_or_add_tcPr().append(shading_elm)

def set_cell_margins(cell, top=80, bottom=80, left=120, right=120):
    tcPr = cell._tc.get_or_add_tcPr()
    tcMar = OxmlElement('w:tcMar')
    for m, val in [('w:top', top), ('w:bottom', bottom), ('w:left', left), ('w:right', right)]:
        node = OxmlElement(m)
        node.set(qn('w:w'), str(val))
        node.set(qn('w:type'), 'dxa')
        tcMar.append(node)
    tcPr.append(tcMar)

def set_table_borders(table, color="D1D5DB", sz="4", val="single"):
    tblPr = table._tbl.tblPr
    borders = parse_xml(
        f'<w:tblBorders {nsdecls("w")}>\n'
        f'  <w:top w:val="{val}" w:sz="{sz}" w:space="0" w:color="{color}"/>\n'
        f'  <w:bottom w:val="{val}" w:sz="{sz}" w:space="0" w:color="{color}"/>\n'
        f'  <w:insideH w:val="{val}" w:sz="{sz}" w:space="0" w:color="{color}"/>\n'
        f'  <w:insideV w:val="none"/>\n'
        f'  <w:left w:val="none"/>\n'
        f'  <w:right w:val="none"/>\n'
        f'</w:tblBorders>'
    )
    tblPr.append(borders)

def make_table_unbreakable(table):
    """Ensures no rows split across pages and headers repeat if needed."""
    for i, row in enumerate(table.rows):
        trPr = row._tr.get_or_add_trPr()
        # Prevent row from splitting across a page break
        trPr.append(parse_xml(f'<w:cantSplit {nsdecls("w")}/>'))
        # Repeat header row on first row
        if i == 0:
            trPr.append(parse_xml(f'<w:tblHeader {nsdecls("w")}/>'))

def build_srs():
    doc = Document()
    
    # Page Setup (1 inch margins all around)
    section = doc.sections[0]
    section.top_margin = Inches(1.0)
    section.bottom_margin = Inches(1.0)
    section.left_margin = Inches(1.0)
    section.right_margin = Inches(1.0)
    section.page_width = Inches(8.5)
    section.page_height = Inches(11.0)
    
    # First page header/footer separation (Cover page has NO header/footer)
    section.different_first_page_header_footer = True
    
    # Header & Footer for pages 2 onwards
    header = section.header
    hp = header.paragraphs[0]
    hp.alignment = WD_ALIGN_PARAGRAPH.RIGHT
    hrun = hp.add_run("CodeScout — Software Requirements Specification & Project Proposal")
    hrun.font.name = "Segoe UI"
    hrun.font.size = Pt(8.5)
    hrun.font.color.rgb = RGBColor(107, 114, 128)
    
    footer = section.footer
    fp = footer.paragraphs[0]
    fp.alignment = WD_ALIGN_PARAGRAPH.RIGHT
    frun = fp.add_run("PUCIT • Department of Software Engineering  |  Confidential  |  Roll No: BSEF24M529")
    frun.font.name = "Segoe UI"
    frun.font.size = Pt(8.5)
    frun.font.color.rgb = RGBColor(156, 163, 175)

    # Styles Setup
    normal_style = doc.styles['Normal']
    normal_style.font.name = 'Segoe UI'
    normal_style.font.size = Pt(10)
    normal_style.font.color.rgb = RGBColor(31, 41, 55) # Charcoal
    normal_style.paragraph_format.line_spacing = 1.15
    normal_style.paragraph_format.space_after = Pt(5)

    # =========================================================================
    # PAGE 1: DEDICATED COVER / TITLE PAGE ONLY
    # =========================================================================
    
    # Top spacing buffer
    top_spacer = doc.add_paragraph()
    top_spacer.paragraph_format.space_before = Pt(54) # Vertical buffer

    # Heading 1: Document Type
    doc_type_p = doc.add_paragraph()
    doc_type_p.alignment = WD_ALIGN_PARAGRAPH.CENTER
    doc_type_p.paragraph_format.space_after = Pt(10)
    dt_run = doc_type_p.add_run("SOFTWARE REQUIREMENT SPECIFICATION & PROJECT PROPOSAL")
    dt_run.font.name = "Segoe UI"
    dt_run.font.size = Pt(14)
    dt_run.font.bold = True
    dt_run.font.color.rgb = RGBColor(37, 99, 235) # Electric Blue

    # Heading 2: Project Name
    proj_p = doc.add_paragraph()
    proj_p.alignment = WD_ALIGN_PARAGRAPH.CENTER
    proj_p.paragraph_format.space_after = Pt(6)
    pr_run = proj_p.add_run("CodeScout")
    pr_run.font.name = "Segoe UI"
    pr_run.font.size = Pt(36)
    pr_run.font.bold = True
    pr_run.font.color.rgb = RGBColor(17, 24, 39) # Deep Ink

    # Subtitle
    sub_p = doc.add_paragraph()
    sub_p.alignment = WD_ALIGN_PARAGRAPH.CENTER
    sub_p.paragraph_format.space_after = Pt(6)
    sb_run = sub_p.add_run("Real-Time API Contract Sentry & Proactive Blast-Radius Engine")
    sb_run.font.name = "Segoe UI"
    sb_run.font.size = Pt(13)
    sb_run.font.bold = True
    sb_run.font.color.rgb = RGBColor(55, 65, 81)

    # 2026 AI Era Pitch Badge / Tagline
    tag_p = doc.add_paragraph()
    tag_p.alignment = WD_ALIGN_PARAGRAPH.CENTER
    tag_p.paragraph_format.space_after = Pt(30)
    tg_run = tag_p.add_run("Next-Generation Autonomous Invariant Watchdog & API Contract Supervisor for the 2026 AI Coding Agent Era\n")
    tg_run.font.name = "Segoe UI"
    tg_run.font.size = Pt(10)
    tg_run.font.bold = True
    tg_run.font.color.rgb = RGBColor(37, 99, 235)
    
    tg_sub = tag_p.add_run("Governing Human Developers & Autonomous AI Agents (Cursor, Claude Code, GitHub Copilot) Against Silent Cross-Service Drift")
    tg_sub.font.name = "Segoe UI"
    tg_sub.font.size = Pt(9.5)
    tg_sub.font.italic = True
    tg_sub.font.color.rgb = RGBColor(107, 114, 128)

    # Decorative Horizontal Accent Divider
    divider_tbl = doc.add_table(rows=1, cols=1)
    divider_tbl.alignment = WD_TABLE_ALIGNMENT.CENTER
    d_cell = divider_tbl.cell(0, 0)
    set_cell_background(d_cell, "2563EB")
    set_cell_margins(d_cell, top=8, bottom=8, left=0, right=0)
    d_cell.paragraphs[0].paragraph_format.space_after = Pt(0)
    divider_tbl.columns[0].width = Inches(3.2)

    div_spacer = doc.add_paragraph()
    div_spacer.paragraph_format.space_after = Pt(30)

    # Submission Information Card Table (Centered on Cover Page)
    meta_table = doc.add_table(rows=6, cols=2)
    meta_table.alignment = WD_TABLE_ALIGNMENT.CENTER
    meta_table.columns[0].width = Inches(2.3)
    meta_table.columns[1].width = Inches(3.9)

    meta_fields = [
        ("Student Name:", "Muhammad Faraz Tariq"),
        ("Roll Number:", "BSEF24M529"),
        ("Department Name:", "Department of Software Engineering, PUCIT"),
        ("Batch / Degree:", "BS Software Engineering (Session 2023 - 2027)"),
        ("Subject:", "Enterprise Web Application Development"),
        ("Instructor Name:", "Dr. Farooq Ahmad")
    ]

    for r_idx, (label, val) in enumerate(meta_fields):
        # Label cell
        c0 = meta_table.cell(r_idx, 0)
        set_cell_background(c0, "F8FAFC")
        set_cell_margins(c0, top=90, bottom=90, left=130, right=130)
        p0 = c0.paragraphs[0]
        p0.paragraph_format.space_after = Pt(0)
        r0 = p0.add_run(label)
        r0.font.name = "Segoe UI"
        r0.font.size = Pt(10)
        r0.font.bold = True
        r0.font.color.rgb = RGBColor(30, 41, 59)

        # Value cell
        c1 = meta_table.cell(r_idx, 1)
        set_cell_background(c1, "FFFFFF" if r_idx % 2 == 0 else "F8FAFC")
        set_cell_margins(c1, top=90, bottom=90, left=130, right=130)
        p1 = c1.paragraphs[0]
        p1.paragraph_format.space_after = Pt(0)
        r1 = p1.add_run(val)
        r1.font.name = "Segoe UI"
        r1.font.size = Pt(10)
        if label == "Roll Number:":
            r1.font.bold = True
            r1.font.color.rgb = RGBColor(37, 99, 235) # Electric Blue highlight
        else:
            r1.font.color.rgb = RGBColor(51, 65, 85)

    set_table_borders(meta_table, color="CBD5E1", sz="6")
    make_table_unbreakable(meta_table)

    # EXPLICIT PAGE BREAK: Rest of SRS begins on Page 2!
    doc.add_page_break()

    # =========================================================================
    # PAGE 2 ONWARDS: FORMAL SRS BODY CONTENT
    # =========================================================================

    def add_h1(text, page_break_before=False):
        if page_break_before:
            doc.add_page_break()
        p = doc.add_paragraph()
        p.paragraph_format.space_before = Pt(16)
        p.paragraph_format.space_after = Pt(5)
        p.paragraph_format.keep_with_next = True
        run = p.add_run(text)
        run.font.name = "Segoe UI"
        run.font.size = Pt(13)
        run.font.bold = True
        run.font.color.rgb = RGBColor(17, 24, 39)
        return p

    def add_h2(text):
        p = doc.add_paragraph()
        p.paragraph_format.space_before = Pt(10)
        p.paragraph_format.space_after = Pt(3)
        p.paragraph_format.keep_with_next = True
        run = p.add_run(text)
        run.font.name = "Segoe UI"
        run.font.size = Pt(11)
        run.font.bold = True
        run.font.color.rgb = RGBColor(37, 99, 235)
        return p

    def add_bullet(bold_prefix, text):
        p = doc.add_paragraph(style='List Bullet')
        p.paragraph_format.space_after = Pt(3)
        p.paragraph_format.line_spacing = 1.15
        r_bold = p.add_run(bold_prefix)
        r_bold.font.name = "Segoe UI"
        r_bold.font.bold = True
        r_bold.font.color.rgb = RGBColor(17, 24, 39)
        r_text = p.add_run(" " + text)
        r_text.font.name = "Segoe UI"
        r_text.font.color.rgb = RGBColor(55, 65, 81)
        return p

    # Callout: The Core Thesis Banner (Top of Page 2)
    callout_tbl = doc.add_table(rows=1, cols=1)
    callout_tbl.alignment = WD_TABLE_ALIGNMENT.CENTER
    c_cell = callout_tbl.cell(0, 0)
    set_cell_background(c_cell, "EFF6FF")
    set_cell_margins(c_cell, top=100, bottom=100, left=160, right=160)
    
    tcPr = c_cell._tc.get_or_add_tcPr()
    borders = parse_xml(
        f'<w:tcBorders {nsdecls("w")}>\n'
        f'  <w:left w:val="single" w:sz="20" w:space="0" w:color="2563EB"/>\n'
        f'  <w:top w:val="none"/>\n'
        f'  <w:right w:val="none"/>\n'
        f'  <w:bottom w:val="none"/>\n'
        f'</w:tcBorders>'
    )
    tcPr.append(borders)
    
    cp = c_cell.paragraphs[0]
    cp.paragraph_format.space_after = Pt(3)
    c_head = cp.add_run("THE CORE THESIS & 2026 AI ERA PROBLEM STATEMENT\n")
    c_head.font.name = "Segoe UI"
    c_head.font.size = Pt(10)
    c_head.font.bold = True
    c_head.font.color.rgb = RGBColor(30, 64, 175)

    c_body = cp.add_run(
        "\"Standard Version Control (Git & GitHub) was engineered two decades ago (2005) for human typing rhythms, "
        "tracking raw, line-by-line textual character differences (git diff). Modern Enterprise Architecture in 2026 is built on "
        "DISTRIBUTED MICROSERVICE CONTRACTS.\n\n"
        "In this new era of Autonomous AI Coding Agents (Cursor, Claude Code, GitHub Copilot, Devin, SWE-bench agents), "
        "models synthesize, refactor, and apply hundreds of lines of code across microservices in a single second. "
        "While AI-generated code is syntactically pristine and builds cleanly on the local compiler, autonomous agents suffer from systemic "
        "'Architectural Blindness'—refactoring local classes and DTOs in isolation without cross-service context, silently severing contracts, "
        "mutating types, and deleting critical fields.\n\n"
        "Git Diff in 2015 only told an engineer: '300 lines changed from X to Y'. Git is completely BLIND to the fact that an AI agent's "
        "refactor at Line 42 just severed four downstream microservices and corrupted mobile client deserialization.\n\n"
        "CodeScout fills the critical missing architectural layer that Git, Pull Requests, and AI assistants ignore: "
        "Real-Time Semantic Contract Verification & Proactive Blast-Radius Safeguards directly at active keystroke and pre-commit—"
        "serving as an autonomous circuit-breaker and invariant watchdog that dictates contract rules to AI agents and engineers before silent, "
        "catastrophic breaking changes escape into production.\""
    )
    c_body.font.name = "Segoe UI"
    c_body.font.size = Pt(9.5)
    c_body.font.italic = True
    c_body.font.color.rgb = RGBColor(30, 58, 138)
    make_table_unbreakable(callout_tbl)

    # 1. Introduction
    add_h1("1. INTRODUCTION & EXECUTIVE OVERVIEW")
    
    add_h2("1.1 Purpose")
    doc.add_paragraph(
        "This document specifies the software requirements for CodeScout, an enterprise-grade developer infrastructure platform, "
        "API contract sentinel, and autonomous invariant watchdog. CodeScout is engineered to govern both human software engineers "
        "and autonomous AI coding agents (such as Cursor, Claude Code, and GitHub Copilot) operating in distributed microservice architectures. "
        "By shifting structural contract verification from post-deployment crash logs and post-commit Pull Requests directly into the active "
        "editing buffer of the IDE and pre-commit pipeline, CodeScout eliminates silent contract drift and cross-service breakages before "
        "code is committed or merged."
    )

    add_h2("1.2 Problem Statement: The 2026 Autonomous AI Era & The Obsolescence of 2015 Version Control")
    doc.add_paragraph(
        "For two decades, the global software engineering industry has relied on Git, GitHub, GitLab, and CI/CD pipelines as collaboration backbones. "
        "In the 2015 era, human developers wrote code line-by-line, and human reviewers examined Pull Requests over hours or days. However, in 2026, "
        "the velocity of code creation has exponentially outpaced traditional version control due to four fundamental architectural limitations:"
    )
    add_bullet("The Blindness of Character-Based Difference Engines (git diff):", 
               "Git evaluates whether textual lines were added, modified, or removed. It possesses zero semantic awareness of data types, API routes, serialization contracts, or cross-service consumer dependencies.")
    add_bullet("The Collapse of Post-Mortem PR Reviews in the AI Velocity Era:", 
               "On GitHub, changes are reviewed post-facto. When autonomous AI agents generate 400+ lines of multi-file refactored code in a single prompt, human reviewers face severe cognitive overload and cannot mentally verify whether renaming an entity property in Service A will crash an unmentioned background worker in Service B.")
    add_bullet("The Autonomous AI-Agent Multiplier & 'Architectural Blindness':", 
               "AI coding agents (Cursor, Claude Code, Copilot, SWE-bench agents) optimize strictly for local file context. An agent asked to 'clean up user models' will aggressively rename fields (e.g. userId to id), alter types (int to string), or remove unused properties—producing code that compiles locally with zero errors, but silently severs contracts with mobile clients and downstream services.")
    add_bullet("The Absence of an Invariant Supervisor & Autonomous Circuit-Breaker:", 
               "Modern AI agents lack a real-time, deterministic feedback mechanism that dictates API contract boundaries. Without an authoritative sentry enforcing structural invariants at the buffer level, AI agents hallucinate contract changes and commit breaking mutations with zero resistance.")

    add_h2("1.3 Core Architectural Tenets")
    add_bullet("Semantic Analysis over Textual Diffing:", "Inspects code via Abstract Syntax Trees (ASTs) to comprehend the semantic structure of public APIs and Data Transfer Objects (DTOs) rather than raw text diffs.")
    add_bullet("Instant Blast-Radius Computation:", "When an upstream contract is modified (by a human or AI agent), the engine computes the downstream damage radius against a relational dependency graph of registered consumer services in < 100ms.")
    add_bullet("Autonomous Coding Agent Sentry & Circuit-Breaker:", "Acts as an automated invariant watchdog that intercepts bulk edits from AI agents (Cursor, Claude Code, etc.), dictates contract rules, and rejects breaking mutations before git staging.")
    add_bullet("Active-Buffer Scoped Telemetry:", "Telemetry is strictly scoped to the active editor buffer, eliminating costly background file-system scans and ensuring sub-millisecond local responsiveness.")
    add_bullet("Ephemeral Processing & Zero-Code-Retention:", "Transmitted code buffers reside exclusively in volatile server RAM memory. The system extracts lightweight structural schema signatures (~250 bytes) and immediately discards source text, guaranteeing proprietary code privacy and microscopic storage overhead.")
    add_bullet("Keyboard-First Developer Ergonomics:", "Integrates directly into developer muscle memory: non-blocking multi-module refactoring, self-healing diagnostic dismissal, zero-click auto-sync on standard save (Ctrl + S), and forced version promotions via keyboard shortcuts (Alt + Shift + U).")

    # 2. Failure Taxonomy Table (Kept strictly on a single page)
    add_h1("2. COMPREHENSIVE FAILURE TAXONOMY & IMPACT MATRIX", page_break_before=True)
    doc.add_paragraph("CodeScout safeguards distributed architectures against four canonical failure dimensions:")

    tbl_fail = doc.add_table(rows=5, cols=4)
    tbl_fail.alignment = WD_TABLE_ALIGNMENT.CENTER
    headers = ["Failure Category", "Concrete Mechanism", "Real-World Impact Scenario", "CodeScout Safeguard"]

    for c_idx, h_text in enumerate(headers):
        cell = tbl_fail.cell(0, c_idx)
        set_cell_background(cell, "1E3A8A")
        set_cell_margins(cell, top=70, bottom=70, left=90, right=90)
        p = cell.paragraphs[0]
        run = p.add_run(h_text)
        run.font.name = "Segoe UI"
        run.font.size = Pt(9)
        run.font.bold = True
        run.font.color.rgb = RGBColor(255, 255, 255)

    failure_rows = [
        ("1. Deserialization Crashes", "Primitive Type Mutation (int to string, or double to decimal)", 
         "Backend developer alters userId from int to string. Server deploys cleanly, but compiled iOS/Android apps crash on launch due to native JSON deserializer rejection.", 
         "AST parser identifies primitive type mutation and flags fatal alerts for all compiled consumers in RAM before save."),
        
        ("2. Silent Null Cascades", "Field Deletion or Renaming (shippingAddress to deliveryAddress)", 
         "Developer renames a property. Dependent services receive null values silently, corrupting database writes and reports over weeks before detection.", 
         "Relational graph traces consumer dependency and alerts that downstream workers expect the original identifier."),
        
        ("3. Nullability Strictness", "Optional field made non-nullable (string? to [Required])", 
         "Developer marks an optional field required. Existing client microservices sending payloads without this property are rejected with HTTP 400 Bad Request.", 
         "Categorizes mutation as NULLABILITY_STRICTENED and alerts the engineer to retain backward compatibility."),
        
        ("4. Autonomous AI-Agent Bulk Regression & Contract Hallucination", "Mass identifier refactoring, field pruning, or type swapping generated by AI coding agents (Cursor, Claude Code, Devin)", 
         "AI assistant refactors a controller and DTO suite to 'modernize' code. Code compiles locally with 0 errors, but severs contracts with 4 external microservices and mobile clients.", 
         "Engine processes bulk AI drops as atomic candidate trees, traces downstream blast-radius in < 100ms, and injects machine-readable diagnostic errors back into the agent context to halt commit.")
    ]

    for r_idx, row_data in enumerate(failure_rows):
        for c_idx, val in enumerate(row_data):
            cell = tbl_fail.cell(r_idx + 1, c_idx)
            set_cell_background(cell, "FFFFFF" if r_idx % 2 == 0 else "F8FAFC")
            set_cell_margins(cell, top=60, bottom=60, left=90, right=90)
            p = cell.paragraphs[0]
            p.paragraph_format.space_after = Pt(0)
            run = p.add_run(val)
            run.font.name = "Segoe UI"
            run.font.size = Pt(8.5)
            if c_idx == 0:
                run.font.bold = True
                run.font.color.rgb = RGBColor(17, 24, 39)
            else:
                run.font.color.rgb = RGBColor(55, 65, 81)

    set_table_borders(tbl_fail, color="CBD5E1", sz="4")
    make_table_unbreakable(tbl_fail)

    # 3. Supported Languages & Polyglot Specification (Kept intact on same/next page)
    add_h1("3. SUPPORTED LANGUAGES & POLYGLOT ARCHITECTURE SPECIFICATION")
    doc.add_paragraph(
        "To reconcile industrial enterprise depth with modern polyglot microservice environments, CodeScout specifies a "
        "Three-Tier Language and Schema Governance Architecture. This enables native, high-performance compiler static analysis "
        "for core backend services alongside universal contract interoperability across multi-language microservices. Crucially, "
        "this unified contract registry ensures that when autonomous AI agents refactor services across polyglot ecosystems "
        "(e.g., a C# backend, a Python AI microservice, and a TypeScript client), cross-language invariants remain unbroken."
    )

    tbl_lang = doc.add_table(rows=4, cols=4)
    tbl_lang.alignment = WD_TABLE_ALIGNMENT.CENTER
    l_headers = ["Governance Tier", "Target Languages / Stacks", "Underlying Analysis Engine", "Capabilities & Scope"]
    
    for c_idx, h_text in enumerate(l_headers):
        cell = tbl_lang.cell(0, c_idx)
        set_cell_background(cell, "1E3A8A")
        set_cell_margins(cell, top=70, bottom=70, left=90, right=90)
        p = cell.paragraphs[0]
        run = p.add_run(h_text)
        run.font.name = "Segoe UI"
        run.font.size = Pt(9)
        run.font.bold = True
        run.font.color.rgb = RGBColor(255, 255, 255)

    lang_rows = [
        ("Tier 1: Native Compiler Static Analysis", "C# (.NET 8/9/10), ASP.NET Core Web APIs", 
         "Microsoft Roslyn Compiler Platform (Microsoft.CodeAnalysis.CSharp)", 
         "Full-fidelity Abstract Syntax Tree (AST) inspection, DTO extraction, nullability flow analysis, and sub-5ms in-memory verification."),
        
        ("Tier 2: Universal Polyglot Contract Payloads", "Universal JSON Schemas, OpenAPI / Swagger 3.0 (Python, Node.js, Go, Java)", 
         "System.Text.Json Hierarchical Schema Differential Engine", 
         "Language-agnostic contract governance. Inspects payload contracts regardless of whether producers/consumers are written in Python FastAPI, NestJS, Go, or Spring Boot."),
        
        ("Tier 3: Extensible Multi-Language Grammar Layer", "Python, TypeScript, JavaScript, Java, C++ (Source Level)", 
         "Universal Syntax Tokenizer & Tree-Sitter Grammar Bindings", 
         "Architectural readiness for direct multi-language source file tokenization and AST parsing across polyglot microservice repositories.")
    ]

    for r_idx, row_data in enumerate(lang_rows):
        for c_idx, val in enumerate(row_data):
            cell = tbl_lang.cell(r_idx + 1, c_idx)
            set_cell_background(cell, "FFFFFF" if r_idx % 2 == 0 else "F8FAFC")
            set_cell_margins(cell, top=60, bottom=60, left=90, right=90)
            p = cell.paragraphs[0]
            p.paragraph_format.space_after = Pt(0)
            run = p.add_run(val)
            run.font.name = "Segoe UI"
            run.font.size = Pt(8.5)
            if c_idx == 0:
                run.font.bold = True
                run.font.color.rgb = RGBColor(17, 24, 39)
            else:
                run.font.color.rgb = RGBColor(55, 65, 81)

    set_table_borders(tbl_lang, color="CBD5E1", sz="4")
    make_table_unbreakable(tbl_lang)

    # 4. Detailed Functional Requirements
    add_h1("4. DETAILED FUNCTIONAL REQUIREMENTS (MODULE SPECIFICATIONS)", page_break_before=True)

    add_h2("Module 1: Enterprise Web Portal & Showcase Tier")
    add_bullet("FR-1.1 (Product Showcase & 2026 AI-Era Pitch Page):", 
               "Responsive landing page detailing the fundamental limitations of 2005/2015 character-based version control in the 2026 AI era, architectural guardrails, real-time failure prevention models, and live blast-radius visualizers, built using HTML5, CSS3, and responsive Bootstrap components.")
    add_bullet("FR-1.2 (Interactive In-Browser Code Studio):", 
               "An embedded web-based code studio (utilizing the Monaco Editor component or equivalent browser-based code engine) enabling evaluators, engineers, and AI agents to test schema mutations and simulated AI bulk refactors live in the browser with real-time blast-radius visual feedback without local desktop installations.")
    add_bullet("FR-1.3 (Extension Distribution Hub):", 
               "Centralized download and installation gateway providing IDE extension packages (.vsix) alongside direct protocol launchers (vscode:extension/...) and installation guides.")
    add_bullet("FR-1.4 (Interactive Topology & Health Dashboard):", 
               "Enterprise dashboard displaying registered services, active API endpoints, dependency graphs, and contract health status indicators (In-Sync vs. Desynchronized).")
    add_bullet("FR-1.5 (Full Project Contract Health Audit):", 
               "A single-click system-wide diagnostic runner that iterates across all registered project endpoints, executes structural differential audits, computes an aggregated Contract Integrity Score (0–100%), and outputs a comprehensive architectural health report with exportable summaries.")

    add_h2("Module 2: Code Analysis & Contract Extraction Engine")
    add_bullet("FR-2.1 (AST Syntax Tree Processing & Buffer Scoping):", 
               "The engine shall parse code buffers using Abstract Syntax Tree (AST) compiler services or structural lexical tokenizers (e.g., Microsoft Roslyn, universal Tree-Sitter bindings, or custom structural analyzers). Processing shall be strictly scoped to the active editor buffer transmitted from the client, eliminating background file-system scans and disk overhead.")
    add_bullet("FR-2.2 (Dynamic Signature Harvesting & FQN Disambiguation):", 
               "The parser shall dynamically harvest public property identifiers, types, and nullability constraints from target Data Transfer Objects (DTOs) and Controllers without reliance on hardcoded names. To prevent naming collisions across identical class names in different modules (e.g., Admin.UserDto vs. Public.UserDto), the engine shall resolve each entity by its Fully Qualified Name (FQN), combining namespace declarations, class hierarchies, and project workspace context.")
    add_bullet("FR-2.3 (Cross-File & Nested Type Pre-Resolution):", 
               "The extraction layer shall resolve composite and nested models (e.g., an OrderResponse containing a nested CustomerDetails object) through pre-compiled flattened recursive schema trees stored in the metadata catalog, propagating field-level changes without requiring ad-hoc whole-project disk reads during active typing.")
    add_bullet("FR-2.4 (Zero-Code-Retention In-Memory Execution):", 
               "All transient source code transmitted during editing shall be processed strictly within volatile server RAM memory. Source code text shall be immediately garbage-collected upon signature extraction and shall never be written to physical server disk storage, ensuring proprietary data privacy and infinite horizontal scalability.")
    add_bullet("FR-2.5 (Autonomous AI Agent Contract Dictation & Pre-Commit Intercept):", 
               "The engine shall provide an automated interface and pre-commit invariant check designed specifically for autonomous AI coding agents (Cursor, Claude Code, GitHub Copilot, Devin). When an AI agent performs bulk refactoring or automated code modifications, CodeScout shall evaluate candidate changes against registered schema contracts in real time, generate structured machine-readable error manifests, and reject non-backward-compatible contract mutations, instructing the AI agent on exact invariant contradictions so it can autonomously self-correct before committing.")

    add_h2("Module 3: Differential Analysis & Blast Radius Detection")
    add_bullet("FR-3.1 (Immutable Baseline vs. Transient Draft Isolation):", 
               "The differential engine shall evaluate incoming transient editor drafts purely as read-only comparisons against an immutable approved baseline stored in the relational database. Active typing, incomplete syntax states, or draft refactoring shall never overwrite or corrupt the central production metadata.")
    add_bullet("FR-3.2 (Categorical Violation Classification):", 
               "The engine shall evaluate schema differentials into canonical failure modes (FIELD_REMOVED, FIELD_RENAMED, TYPE_MUTATION, NULLABILITY_STRICTENED) through formal deterministic set algebra.")
    add_bullet("FR-3.3 (Relational Dependency Traversal):", 
               "The system shall compute the set intersection of broken fields against consumer-registered dependencies in the database to identify all impacted downstream modules.")
    add_bullet("FR-3.4 (Parameterized Diagnostic Message Formulation & Machine-Readable Payloads):", 
               "The engine shall dynamically synthesize contextual, human-readable alerts specifying the exact file name, line number, mutated property, impacted consumer services, and recommended remediation guidelines. Concurrently, it shall serialize machine-readable JSON payloads formatted for ingestion by IDE language servers and autonomous AI agent prompt contexts.")

    add_h2("Module 4: Client IDE Integration & Ergonomic Workflows")
    add_bullet("FR-4.1 (Real-Time Visual Diagnostics):", 
               "Client interfaces (VS Code, Cursor, JetBrains) shall render contextual diagnostics (inline markers, squiggly underlines, or alert notifications) reflecting backend evaluation within <= 200ms.")
    add_bullet("FR-4.2 (Interactive Governance - Revert vs. Promote):", 
               "The client shall present actionable controls allowing the engineer to instantly revert the local editor buffer to the approved baseline (via native editor undo commands) or promote the candidate mutation to the central registry.")
    add_bullet("FR-4.3 (Non-Blocking Multi-Module In-Flight Refactoring & Self-Healing):", 
               "To accommodate coordinated refactoring where a developer or AI agent modifies an upstream producer and immediately navigates to update companion downstream consumers, the client shall present non-blocking in-flight diagnostics. The engine shall continuously evaluate the relational convergence of all active drafts; the moment downstream consumers are synchronized to match the new schema, the diagnostic warnings shall self-heal and dismiss automatically from the editor without requiring manual user intervention.")
    add_bullet("FR-4.4 (Keyboard-Driven Workflow & AI Pre-Commit Guardrails):", 
               "The client shall support seamless, zero-click contract auto-promotion upon standard document save (Ctrl + S) whenever the workspace modules are internally harmonious. For deliberate breaking updates, the client shall provide dedicated shortcut bindings (e.g., Alt + Shift + U) for manual force promotions directly from the keyboard. For automated AI agents, pre-commit git hooks shall invoke CodeScout CLI / API to block git commit if unacknowledged contract breaks exist.")

    add_h2("Module 5: Multi-Tenancy, Persistence & Audit Governance")
    add_bullet("FR-5.1 (Multi-Tenant Context Partitioning):", 
               "Workspaces and projects shall be strictly partitioned using workspace configuration tokens (.codescout.json) or HTTP request authorization headers (X-Project-Id). In the backend pipeline, tenant resolution middleware shall enforce Global Query Filters at the database layer (e.g., WHERE ProjectId = @CurrentTenant), guaranteeing that cross-project data contamination is mathematically impossible.")
    add_bullet("FR-5.2 (Role-Based Access Management):", 
               "Administrative access, configuration settings, and contract approval rights shall be governed through role-based authorization (e.g., ASP.NET Core Identity).")
    add_bullet("FR-5.3 (Atomic Transactional Versioning & AI Mutation Auditing):", 
               "Contract baseline modifications, version increments (v1.0 to v2.0), and deprecation flags shall be committed within atomic database transactions, archiving previous schemas into an immutable audit history table that records whether mutations were authored by human engineers or automated AI agents.")

    # 5. Non-Functional Requirements
    add_h1("5. NON-FUNCTIONAL REQUIREMENTS (NFR)")
    add_bullet("NFR-1 (Performance & Sub-200ms Latency):", 
               "Because inspection telemetry is scoped strictly to the active editor buffer (~2 KB) and processed in volatile RAM memory, end-to-end round-trip diagnostic latency shall execute within <= 200ms under standard local network conditions, preserving fluid typing ergonomics for humans and rapid tool-use cycles for AI agents.")
    add_bullet("NFR-2 (Determinism & Zero-Hallucination Precision):", 
               "Validation logic shall be strictly deterministic, relying on formal relational set algebra and compiler AST analysis to yield 100% precision with 0% false-positive hallucination—providing a dependable mathematical bedrock that counteracts the non-deterministic hallucinations of generative AI models.")
    add_bullet("NFR-3 (Data Privacy & Storage Scalability):", 
               "The platform shall strictly adhere to an ephemeral processing policy; proprietary source code shall never be written to server persistent storage, enabling a single lightweight relational database instance to comfortably manage millions of schema signatures (~250 bytes each) without disk exhaustion.")
    add_bullet("NFR-4 (Extensibility & Architectural Fallback Agility):", 
               "The architecture shall decouple parser interfaces, data persistence providers, and client communication protocols to allow seamless swapping between primary engines and secondary fallback implementations without system restructuring.")
    add_bullet("NFR-5 (Autonomous Agent Interoperability):", 
               "The system shall provide standardized RESTful API endpoints and CLI exits returning structured error codes (JSON error manifests with file, line, breaking field, and suggested fix) compatible with Agentic workflows (MCP servers, Claude Code hooks, Cursor background rules, and git pre-commit hooks).")

    # 6. Strategic Equivalence Specification Table (Placed cleanly on its own page to avoid splitting!)
    add_h1("6. STRATEGIC ARCHITECTURAL EQUIVALENCE SPECIFICATION", page_break_before=True)
    doc.add_paragraph("To ensure architectural resilience and full SRS compliance, the system decouples functional capabilities from concrete vendor libraries:")

    tbl_strat = doc.add_table(rows=10, cols=3)
    tbl_strat.alignment = WD_TABLE_ALIGNMENT.CENTER
    s_headers = ["Architectural Tier", "Primary Architecture Standard", "Permissible Equivalent Implementation"]
    
    for c_idx, h_text in enumerate(s_headers):
        cell = tbl_strat.cell(0, c_idx)
        set_cell_background(cell, "1E3A8A")
        set_cell_margins(cell, top=70, bottom=70, left=90, right=90)
        p = cell.paragraphs[0]
        run = p.add_run(h_text)
        run.font.name = "Segoe UI"
        run.font.size = Pt(9)
        run.font.bold = True
        run.font.color.rgb = RGBColor(255, 255, 255)

    strat_rows = [
        ("Backend Web Framework", "ASP.NET Core MVC (.NET 8/9/10)", "ASP.NET Core Web API with Razor Engine"),
        ("Static Code Analysis", "Microsoft Roslyn Compiler Platform (Microsoft.CodeAnalysis)", "Universal Tree-Sitter Bindings / Structural Lexical Tokenizer"),
        ("Database Management", "Relational Database Management System (RDBMS) / Microsoft SQL Server", "LocalDB / SQLite / PostgreSQL / Equivalent Relational Engine"),
        ("Data Access Mechanism", "Object-Relational Mapper (Entity Framework Core)", "Native ADO.NET Data Provider (SqlConnection, SqlCommand, SqlDataAdapter) / Dapper ORM"),
        ("Web Presentation", "Razor Views (.cshtml), HTML5, Bootstrap 5 Framework", "Responsive CSS Grid / Flexbox with UI Component Libraries"),
        ("Web Code Studio", "Embedded Monaco Code Editor Component", "Syntax-Highlighted In-Browser Code Sandbox"),
        ("IDE Client Layer", "Visual Studio Code Extension (TypeScript / VS Code API)", "Cursor IDE / LSP (Language Server Protocol) Engine / Standalone Runner"),
        ("Communication Protocol", "Asynchronous HTTP RESTful JSON API Services", "Full-Duplex WebSockets / ASP.NET Core SignalR"),
        ("Deployment Target", "Cloud-Native / Self-Hosted Environment", "Local Workstation Execution / Containerized Environment")
    ]

    for r_idx, row_data in enumerate(strat_rows):
        for c_idx, val in enumerate(row_data):
            cell = tbl_strat.cell(r_idx + 1, c_idx)
            set_cell_background(cell, "FFFFFF" if r_idx % 2 == 0 else "F8FAFC")
            set_cell_margins(cell, top=55, bottom=55, left=80, right=80)
            p = cell.paragraphs[0]
            p.paragraph_format.space_after = Pt(0)
            run = p.add_run(val)
            run.font.name = "Segoe UI"
            run.font.size = Pt(8.5)
            if c_idx == 0:
                run.font.bold = True
                run.font.color.rgb = RGBColor(17, 24, 39)
            else:
                run.font.color.rgb = RGBColor(55, 65, 81)

    set_table_borders(tbl_strat, color="CBD5E1", sz="4")
    make_table_unbreakable(tbl_strat)

    # 7. Milestones
    add_h1("7. PROJECT MILESTONE ROADMAP")
    add_bullet("Milestone 1 (SRS & Database Foundation):", 
               "Formal delivery of Software Requirements Specification & Project Proposal, relational entity-relationship definitions, SQLite/SQL Server schema migrations, and repository setup.")
    add_bullet("Milestone 2 (Web Portal & Interactive UI Delivery):", 
               "Delivery of the ASP.NET Core MVC responsive web portal, featuring the Showcase Landing Page, the In-Browser Monaco Code Studio, the Extension Hub, and Master Layouts.")
    add_bullet("Milestone 3 (Core Engine, IDE Client & Full-System Integration):", 
               "Completion of the AST differential engine, real-time VS Code extension integration, keyboard synchronization workflows, pre-commit invariant checks, and final project defense.")

    # Save to disk in all requested locations
    target_locations = [
        r"C:\Users\User\OneDrive\Desktop\Web",
        r"C:\Users\User\OneDrive\Desktop\Web\CodeScout\docs"
    ]
    
    file_names = [
        "CodeScout_SRS_BSEF24M529.docx",
        "CodeScout_Project_Proposal_BSEF24M529.docx",
        "CodeScout_SRS.docx",
        "CodeScout_SRS_Final.docx"
    ]

    for loc in target_locations:
        os.makedirs(loc, exist_ok=True)
        for fn in file_names:
            out_file = os.path.join(loc, fn)
            try:
                doc.save(out_file)
                print(f"[OK] Saved: {out_file}")
            except Exception as e:
                print(f"[NOTE] Could not overwrite {out_file} (may be open in Word): {e}")

if __name__ == "__main__":
    build_srs()
