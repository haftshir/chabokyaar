# AGENTS.md — Chabokyaar AI Router (Codex Entrypoint)

> **CRITICAL TOKEN & ARCHITECTURE RULE:** Do NOT scan the repository blindly. Do NOT read XAML resource files (`Chabokyaar.UI/Resources/**`) or `HISTORY.md` in full. Always follow the Progressive Disclosure sequence below.

## 1. Mandatory Startup Sequence (Every Session)
1. **Read Hot State First:** Open `.agent/state/CURRENT.md` (~30 lines). It tells you:
   - Which **Bounded Context / Feature** is active.
   - Which **Pipeline Stage** (`0: Blueprint`, `1: Core`, `2A: Application Workflow Design`, `2B: Application Implementation`, `3: UI UX Creation`, `4: UI + InMemory`, or `5: Infrastructure`) you are executing.
   - The exact path to the user's requirements in `.agent/blueprint/`.
2. **Read Architecture & Cross-Domain Map (when designing Core/App or creating/moving files):**
   - `.agent/blueprint/SYSTEM_DOMAINS_MAP.md` (cross-domain ownership boundaries, integration rules, anti-deceptive `NoOp` rule, two-wave roadmap & open ADRs `ADR-01..04`).
   - `.agent/architecture/SOLUTION_MAP.md` & `.agent/architecture/PIPELINE_ALGORITHM.md`.
3. **Load ONLY the Active Stage Playbook:**
   - Stage 0 (`Thought Intake / Core Brain-Dump`) ➔ Read `.agent/playbooks/00_THOUGHT_INTAKE.md` + `.agent/blueprint/SYSTEM_DOMAINS_MAP.md` + target `.agent/blueprint/cores/Core.<Domain>.md` (supports **Mode A: Silent Capture** & **Mode B: Capture & Ask**).
   - Stage 1 (`Core.*`) ➔ Read `.agent/playbooks/01_CORE.md` + `.agent/blueprint/SYSTEM_DOMAINS_MAP.md` + **`.agent/blueprint/cores/Core.<Domain>.md`** (+ `Core.SharedKernel.md` if touched) + active `domain_rules.md`. **HARD GATE:** Reconcile all Core considerations & ask user about every `[OPEN]` decision BEFORE writing `Core.*` code!
   - Stage 2A ➔ Read `.agent/playbooks/02A_APPLICATION_WORKFLOWS.md`; discuss and document the workflow. No product code.
   - Stage 2B ➔ **STOP** unless the active workflow version and scope are explicitly approved in `application_workflows.md` and `Application Workflow Approval` is checked in `FEATURES.md`. Follow `.agent/playbooks/02_APPLICATION.md` and its listed inputs.
   - Stage 3 ➔ Read `.agent/playbooks/03_UI_UX_CREATION.md`; discuss and show the design for approval. No product code.
   - Stage 4 ➔ Read `.agent/playbooks/04_UI_VIEWS.md`. Before coding, verify the scoped `UI UX Design Approval` and obtain approval of the UI implementation scope; review the running UI for separate `UI Sign-Off`.
   - Stage 5 ➔ **STOP** unless `UI Sign-Off` is checked in `.agent/state/FEATURES.md` for the active scope. Follow `.agent/playbooks/05_INFRASTRUCTURE.md` to agree on the infrastructure plan before coding and obtain acceptance after verification.
   - Stages 2A, 3, 4 and 5 follow `.agent/architecture/STAGE_DECISIONS.md`: ask, restate the user's intent as verifiable behavior, log decisions, and obtain explicit approval of the scope and version.

## 2. Non-Negotiable Architecture Guardrails
1. **Pipeline Order is Strictly:** `0. Blueprint and Core Thought Ledger` ➔ **[CORE Q&A]** ➔ `1. Core.*` ➔ `2A. Application Workflow Design` ➔ **[WORKFLOW APPROVAL]** ➔ `2B. Chabokyaar.Application` ➔ `3. UI UX Creation` ➔ **[DESIGN APPROVAL]** ➔ `4. Chabokyaar.UI (+ In-Memory Fakes)` ⟲ *(User UI Iteration)* ➔ **[UI SIGN-OFF]** ➔ `5. Chabokyaar.Infrastructure` ➔ **[VERIFIED DELIVERY ACCEPTANCE]**.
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
4. Create or update the active feature's `blueprint/features/<feat>/feature_map.md` when its implementation changes, using the [feature map template](blueprint/_templates/feature_map.template.md). Verify it before marking the feature complete in Stage 5, or in Stage 4 when infrastructure is explicitly out of scope.
5. Update `.agent/state/CURRENT.md` (and `.agent/state/FEATURES.md` if stage changed), and **append** 1 single-line summary to `.agent/state/HISTORY.md` (never read full `HISTORY.md`).
