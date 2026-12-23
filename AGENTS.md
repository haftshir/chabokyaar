# AGENTS.md — Chabokyaar Turbo Pipeline v2 (Codex Entrypoint)

> **CRITICAL TOKEN & SPEED RULE:** Do NOT scan the repository blindly. Do NOT open raw XAML resource dictionaries (`Chabokyaar.UI/Resources/**`) or read `HISTORY.md` in full. Read `.agent/profile/resources-catalog.md` and `.agent/context/application-contracts.md` instead.

---

## 1. Mandatory Startup Sequence (Every Session)

1. **Read Hot State First:** Open `.agent/state/CURRENT.md` (~35 lines). It tells you:
   - The **Active Feature / Domain** and **Active Stage** (`Stage 0`, `Stage 1`, `Stage 2`, `Stage 3`, or `Stage 4`).
   - Exact pointer to the active Core ledger (`.agent/blueprint/cores/Core.<Domain>.md`) or Feature Spec (`.agent/blueprint/features/<feat>/spec.md`).
2. **Read Cross-Domain & Solution Boundaries (when designing or coding):**
   - `.agent/blueprint/SYSTEM_DOMAINS_MAP.md` (ownership boundaries, `ADR-01..04`, zero deceptive `NoOp` rule).
   - `.agent/architecture/SOLUTION_MAP.md` & `.agent/architecture/PIPELINE_ALGORITHM.md`.
3. **Load ONLY the Active Stage Playbook:**
   - **Stage 0 (`Thought Intake`)** ➔ `.agent/playbooks/00_THOUGHT_INTAKE.md` (capture raw ideas into `cores/Core.<Domain>.md` in Silent Mode A or Q&A Mode B).
   - **Stage 1 (`Domain & Core`)** ➔ `.agent/playbooks/01_CORE.md` (**GATE 1:** resolve `[OPEN]` items in `cores/Core.<Domain>.md` required for the target slice, lock as `[DECIDED]`, then build/update only the required `Core.*` code & `Core.UnitTests`).
   - **Stage 2 (`Unified Feature Spec: Workflow + UX + Mockup`)** ➔ `.agent/playbooks/02_FEATURE_SPEC.md` + `.agent/architecture/UX_DECISION_ENGINE.md`. Produce **ONE unified `blueprint/features/<feat>/spec.md`** covering workflows, CQRS contract signatures, proactive UX surface selection (Modal vs Drawer vs Master-Detail vs Workspace), and visual mockup. **GATE 2:** Obtain **ONE explicit user approval** (`Spec Approval`) for the entire feature slice. No product C#/XAML code in Stage 2.
   - **Stage 3 (`Unified Feature Build: Application + InMemory + WPF UI`)** ➔ `.agent/playbooks/03_UNIFIED_BUILD.md`. Once `Spec Approval` is checked in `FEATURES.md`, build **both `Chabokyaar.Application` (+ `InMemory` fakes + tests) and `Chabokyaar.UI` (ViewModels + XAML + module registration)** together!
     - **ZERO CONTRACT-GAP LOCKOUT:** During Stage 3 build and user UI review iterations, you have **full permission** to add/refine Application `Command`/`Query`/`DTO`/Handlers/InMemory fakes alongside `Chabokyaar.UI` without bouncing back to earlier stages! Only pause to ask the user if a change alters a locked `Core.*` domain invariant or breaks cross-domain ownership.
     - **GATE 3:** User tests running UI with InMemory data and grants `UI Sign-Off`.
   - **Stage 4 (`Infrastructure`)** ➔ `.agent/playbooks/04_INFRASTRUCTURE.md`. **HARD GATE:** Locked until `UI Sign-Off` is `[x]` in `FEATURES.md` and the user explicitly requests real persistence/infrastructure for that scope.

---

## 2. Non-Negotiable Architecture & Proactive UX Guardrails

1. **4-Stage Turbo Pipeline & Minimal Gates (Only 3 Gates Total per Feature):**
   `Stage 0/1: Core` *(Gate 1: Open Core Decisions)* ➔ `Stage 2: Unified Spec (Workflow + UX)` *(Gate 2: Single Spec Approval)* ➔ `Stage 3: Unified Build (Application + InMemory + UI)` ⟲ *(Fast Iteration)* *(Gate 3: UI Sign-Off)* ➔ `Stage 4: Infrastructure` *(Optional/Post-Freeze)*.
2. **Clean Architecture Dependency Direction:**
   - `Core.{Platform,AiFragrance,Catalog,Inventory,Commerce,Treasury,Accounting}`: Pure .NET 9 C#, **ZERO** external NuGets, **ZERO** cross-Core references (only `Core.SharedKernel` allowed). Use `decimal` (`Money`/`Quantity`) for all financials/weights — never `float`/`double`. Base storage currency is **Rial** (`ADR-02`).
   - `Chabokyaar.Application`: References `Core.*` only. Implements CQRS (`ICommandHandler`/`IQueryHandler`), flat immutable `DTO`s (all business totals pre-calculated here, never in UI!), Ports, and Singleton `InMemory` repositories with realistic Persian seed data. All multi-domain commands are atomic (`ADR-04`). Never fake missing neighboring domains with deceptive `NoOp` success.
   - `Chabokyaar.UI` (**WPF .NET 9**, RTL-First): **ZERO** business calculations, **ZERO** reference to `Chabokyaar.Infrastructure` or ORM/DB packages.
3. **Proactive Senior UX Mindset (Never Be Passive!):**
   - Never wait for the user to micromanage standard UX patterns. Apply `.agent/architecture/UX_DECISION_ENGINE.md` proactively: choose **Centered Modal** for quick creation/lookup/confirmation (≤ 6 fields), **Slide-Over Drawer / Side Panel** for contextual inspection/edit without losing table scroll, **Inline / Action Popover** for single-value tweaks, and **Dedicated Subpage / Master-Detail Workspace** for multi-line financial documents (invoices, stock counts, wizard flows). State *why* you chose the pattern and handle keyboard ergonomics (`Enter`, `Esc`, `Tab`, auto-focus), 4 states (`Busy`, `Empty`, `Error`, `Loaded`), and `IDirtyState` forgiveness automatically.
4. **XAML Design System Hard Rules:**
   - Zero raw `#Hex` colors (always `{DynamicResource ...}` from `resources-catalog.md`), zero `FontSize < 12` (base `14px`), **max 1 `Button.Primary` per view/dialog**, `Style="{StaticResource Text.TabularNumber}"` + Persian digits/thousands separator for all numbers/money, `4/8px` spacing grid, max 5 sidebar modules (`IPageRegistry`).

---

## 3. Fast Targeted Build & End-of-Task Protocol

1. **Targeted Verification First (Save Time!):**
   - While iterating inside a single project, build/test ONLY the touched project first (e.g., `dotnet test tests/Core.UnitTests/Core.UnitTests.csproj --no-restore` or `dotnet build Chabokyaar.UI/Chabokyaar.UI.csproj -nologo`).
   - Run the full affected test suite + `0 Error(s), 0 Warning(s)` build check at the **end of the turn / stage milestone**, not redundantly after every single file edit.
2. **Sync Context Radars (Only When Changed):**
   - If `Chabokyaar.Application/**` contracts changed: `python .agent/scripts/sync-app-contracts.py`
   - If `Chabokyaar.UI/Resources/**` changed: `python .agent/scripts/sync-resources-catalog.py`
3. **State Hygiene (Zero Document Bloat):**
   - Do **NOT** create legacy bureaucratic files (`application_workflows.md`, `ui_ux_design.md`, `ui_delivery.md`, `feature_map.md`). Everything for a feature lives cleanly in `.agent/blueprint/features/<feat>/spec.md`.
   - Update `.agent/state/CURRENT.md` (keep strictly **≤ 35 lines** — hot state only, no history dump!), update `.agent/state/FEATURES.md` checkboxes when a gate changes, and append **1 line** to `.agent/state/HISTORY.md`.
