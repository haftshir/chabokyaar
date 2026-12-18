# AGENTS.md — Chabokyaar AI Router (Codex Entrypoint)

> **CRITICAL TOKEN & ARCHITECTURE RULE:** Do NOT scan the repository blindly. Do NOT read XAML resource files (`Chabokyaar.UI/Resources/**`) or `HISTORY.md` in full. Always follow the Progressive Disclosure sequence below.

## 1. Mandatory Startup Sequence (Every Session)
1. **Read Hot State First:** Open `.agent/state/CURRENT.md` (~30 lines). It tells you:
   - Which **Bounded Context / Feature** is active.
   - Which **Pipeline Stage** (`1: CORE`, `2: APPLICATION`, `3: UI UX Creation`, `4: UI + InMemory`, or `5: INFRASTRUCTURE`) you are executing.
   - The exact path to the user's requirements in `.agent/blueprint/`.
2. **Read Architecture & Cross-Domain Map (when designing Core/App or creating/moving files):**
   - `.agent/blueprint/SYSTEM_DOMAINS_MAP.md` (cross-domain ownership boundaries, integration rules, anti-deceptive `NoOp` rule, two-wave roadmap & open ADRs `ADR-01..04`).
   - `.agent/architecture/SOLUTION_MAP.md` & `.agent/architecture/PIPELINE_ALGORITHM.md`.
3. **Load ONLY the Active Stage Playbook:**
   - Stage 0 (`Thought Intake / Core Brain-Dump`) ➔ Read `.agent/playbooks/00_THOUGHT_INTAKE.md` + `.agent/blueprint/SYSTEM_DOMAINS_MAP.md` + target `.agent/blueprint/cores/Core.<Domain>.md` (supports **Mode A: Silent Capture** & **Mode B: Capture & Ask**).
   - Stage 1 (`Core.*`) ➔ Read `.agent/playbooks/01_CORE.md` + `.agent/blueprint/SYSTEM_DOMAINS_MAP.md` + **`.agent/blueprint/cores/Core.<Domain>.md`** (+ `Core.SharedKernel.md` if touched) + active `domain_rules.md`. **HARD GATE:** Reconcile all Core considerations & ask user about every `[OPEN]` decision BEFORE writing `Core.*` code!
   - Stage 2 (`Chabokyaar.Application`) ➔ Read `.agent/playbooks/02_APPLICATION.md` + `.agent/blueprint/SYSTEM_DOMAINS_MAP.md` + `.agent/blueprint/cores/Core.<Domain>.md` + active `domain_rules.md` (+ `views_spec.md` for DTO coverage)
   - Stage 3 (`UI UX Creation`) ➔ Read `.agent/playbooks/03_UI_UX_CREATION.md` and follow its focused discovery, design and approval steps. No production code.
   - Stage 4 (`Chabokyaar.UI`) ➔ **STOP** unless the active feature has an explicitly approved `ui_ux_design.md` and a checked `UI UX Design Approval` in `FEATURES.md`. Read `.agent/playbooks/04_UI_VIEWS.md`, the approved design, the resources catalog, the Application contracts and `views_spec.md`.
   - Stage 5 (`Chabokyaar.Infrastructure`) ➔ **STOP** unless the active feature has `UI Sign-Off` checked in `FEATURES.md` after review of the running UI. Then read `.agent/playbooks/05_INFRASTRUCTURE.md`.

## 2. Non-Negotiable Architecture Guardrails
1. **Pipeline Order is Strictly:** `0. Core Thought Ledger (.agent/blueprint/cores/Core.<Domain>.md)` ➔ **[PRE-CODING CORE RECONCILIATION & Q&A GATE]** ➔ `1. Core.*` ➔ `2. Chabokyaar.Application` ➔ `3. UI UX Creation` ➔ **[HUMAN DESIGN APPROVAL]** ➔ `4. Chabokyaar.UI (+ In-Memory Fakes)` ⟲ *(User UI Iteration Loop)* ➔ **[HUMAN UI SIGN-OFF]** ➔ `5. Chabokyaar.Infrastructure`.
2. **Dependency Direction & Cross-Domain Coordination:**
   - `Core.{Catalog,Inventory,Commerce,Treasury,Accounting}` have **ZERO** external NuGet dependencies and **ZERO** cross-project references between `Core.*` modules (only `Core.SharedKernel` is allowed for approved primitives). Cross-domain references inside `Core.*` use value IDs + immutable historical snapshots only.
   - `Chabokyaar.Application` references `Core.*` projects ONLY. Defines CQRS `Commands`, `Queries`, `DTOs`, Repository/Cross-Domain `Ports` (Interfaces), and **In-Memory Fake Repositories** for Stage 4 UI testing. **Never use deceptive `NoOp` adapters** that fake completion of unbuilt neighboring domains in UI.
   - `Chabokyaar.UI` (**WPF .NET 9**, RTL-First) has **ZERO** business logic and **ZERO** reference to `Chabokyaar.Infrastructure` or DB/ORM packages. Talks only via `IQueryHandler<TQuery, TResult>` and `ICommandHandler<TCommand, TResult>`.
   - **XAML Hard Rules:** Zero raw `#Hex` colors, zero `FontSize < 12` (base is `14px`), max **1** `Button.Primary` per view, `Text.TabularNumber` + Persian digits for all numbers/money, `4/8px` grid spacing, max 5 sidebar modules (`IPageRegistry` enforces this).
3. **Human Blueprint, Core Decision Ledgers & Open ADR Authority:** Never invent business rules, cross-domain policies, or UI fields silently. Source of truth is `.agent/blueprint/` (`SYSTEM_DOMAINS_MAP.md`, per-Core ledgers in `.agent/blueprint/cores/Core.*.md`, and per-feature specs in `features/`). Before coding any `Core.<Domain>`, you **MUST** read its `cores/Core.<Domain>.md`, reconcile all rules/considerations, ask the user to resolve every `[OPEN]` decision (and any relevant open `ADR-01..04`), lock the user's answers as `[DECIDED]` in that file, and ONLY THEN write `Core.<Domain>` code.

## 3. End-of-Task State & Verification Protocol
Before finishing your turn:
1. If `Chabokyaar.UI/Resources/**` changed: `python .agent/scripts/sync-resources-catalog.py`
2. If `Chabokyaar.Application/**` contracts changed: `python .agent/scripts/sync-app-contracts.py`
3. Build & test affected projects (`0 Error(s), 0 Warning(s)`): `dotnet build` / `dotnet test`
4. Update `.agent/state/CURRENT.md` (and `.agent/state/FEATURES.md` if stage changed), and **append** 1 single-line summary to `.agent/state/HISTORY.md` (never read full `HISTORY.md`).
