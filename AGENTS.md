# AGENTS.md — Chabokyaar Precision Pipeline v2.1 (Codex Entrypoint)

> **CRITICAL TOKEN, SPEED & ANTI-COMPRESSION RULE:**
> 1. Do NOT scan the repository blindly. Do NOT open raw XAML resource dictionaries (`Chabokyaar.UI/Resources/**`) or read `HISTORY.md` in full. Read `.agent/profile/resources-catalog.md` and `.agent/context/application-contracts.md` instead.
> 2. **NEVER compress or golf code into dense one-liners to fit too many layers into a single turn!** Clean, readable, multi-file enterprise architecture ALWAYS beats cramming everything into one message.

---

## 1. Mandatory Startup Sequence (Every Session)

1. **Read Hot State First:** Open `.agent/state/CURRENT.md` (~35 lines). It tells you:
   - The **Active Feature / Domain** and **Active Stage** (`Stage 0`, `Stage 1`, `Stage 2`, `Stage 3A`, `Stage 3B`, or `Stage 4`).
   - Exact pointer to the active Core ledger (`.agent/blueprint/cores/Core.<Domain>.md`) or Feature Spec (`.agent/blueprint/features/<feat>/spec.md`).
2. **Read Cross-Domain & Solution Boundaries (when designing or coding):**
   - `.agent/blueprint/SYSTEM_DOMAINS_MAP.md` (ownership boundaries, `ADR-01..04`, zero deceptive `NoOp` rule).
   - `.agent/architecture/SOLUTION_MAP.md` & `.agent/architecture/PIPELINE_ALGORITHM.md`.
3. **Load ONLY the Active Stage Playbook:**
   - **Stage 0 (`Thought Intake`)** ➔ `.agent/playbooks/00_THOUGHT_INTAKE.md` (capture raw ideas into `cores/Core.<Domain>.md` in Silent Mode A or Q&A Mode B).
   - **Stage 1 (`Domain & Core`)** ➔ `.agent/playbooks/01_CORE.md` (**GATE 1:** resolve `[OPEN]` items in `cores/Core.<Domain>.md` required for the target slice, lock as `[DECIDED]`, then build/update only the required `Core.*` code & `Core.UnitTests`).
   - **Stage 2 (`Feature Topology + Unified Spec`)** ➔ `.agent/playbooks/02_FEATURE_SPEC.md` + `.agent/architecture/UX_DECISION_ENGINE.md`.
     - **Step 2.1 (Mandatory 5-Line Topology Alignment FIRST):** Before writing `spec.md` for any non-trivial feature, propose the exact **Page/Route & Modal Topology** (1-to-1 `RouteKey` ⇄ `ViewModel` ⇄ `View` + Modals) directly in chat and confirm with the user so you NEVER cram a multi-view domain into a single page!
     - **Step 2.2 (Unified `spec.md` + Visible Chat Summary):** Write `.agent/blueprint/features/<feat>/spec.md` AND paste the **1-to-1 Route/ViewModel Table + ASCII Mockups directly in chat** for **GATE 2 (`Spec Approval`)**. Never ask for Gate 2 approval behind an opaque summary!
   - **Stage 3 (`Split-Turn Precision Build: Stage 3A then Stage 3B`)** ➔ **NEVER cram Application and WPF UI creation into the same turn!**
     - **Stage 3A (`Application + InMemory + UnitTests ONLY`)** ➔ `.agent/playbooks/03A_APPLICATION_BUILD.md`. Build clean, readable, atomic (immutable-state / rollback-safe) CQRS Handlers, Ports, DTOs, Singleton `InMemory` repositories with Persian seed data, and thorough `Application.UnitTests`. Sync `sync-app-contracts.py`, verify `0 Error, 0 Warning`, and finish the turn cleanly.
     - **Stage 3B (`WPF UI Views & ViewModels ONLY`)** ➔ `.agent/playbooks/03B_UI_BUILD.md`. In a dedicated turn with full token budget, build strictly **1 independent `PageViewModelBase` per `RouteKey`** (with direct `IQueryHandler`/`ICommandHandler` DI — **ZERO God-ViewModel, ZERO dummy subclassing, ZERO custom session/locator wrappers!**), `<PageName>ViewModel.DesignData.cs`, full formatted XAML using shell components (`<comp:FormField>`, `<comp:EmptyStateView>`, `<comp:PersianDatePicker>`, 4 states), and `IUIModule` registration.
     - **Stage 3 Feedback Loop:** Small field/DTO/UI tweaks can be fixed together in one turn. **HOWEVER, if user feedback requires splitting or restructuring pages/routes**, STOP, post the updated 1-to-1 Route ⇄ ViewModel table in chat, and build genuinely independent ViewModels (never subclass a shared page ViewModel!).
     - **Mandatory ChabokUI assembly reference:** Read [chabok-ui-catalog.md](.agent/profile/chabok-ui-catalog.md) before writing any Stage 3B XAML. Use `Views/{ModuleName}/` and `ViewModels/{ModuleName}/`. Root pages at a documented page shell and host forms through `IInteractionService`.
     - **GATE 3:** User tests running UI with InMemory data and grants `UI Sign-Off`.
   - **Stage 4 (`Infrastructure`)** ➔ `.agent/playbooks/04_INFRASTRUCTURE.md`. **HARD GATE:** Locked until `UI Sign-Off` is `[x]` in `FEATURES.md` and the user explicitly requests real persistence/infrastructure for that scope.

---

## 2. Non-Negotiable Architecture & Anti-Garbage Code Guardrails

1. **Clean Architecture & Atomic Application State (`ADR-04`):**
   - `Core.{Platform,AiFragrance,Catalog,Inventory,Commerce,Treasury,Accounting}`: Pure .NET 9 C#, **ZERO** external NuGets, **ZERO** cross-Core references (only `Core.SharedKernel` allowed). Use `decimal` (`Money`/`Quantity`) for all financials/weights — never `float`/`double`. Base storage currency is **Rial** (`ADR-02`).
   - `Chabokyaar.Application`: References `Core.*` only. Implements CQRS (`ICommandHandler`/`IQueryHandler`), flat immutable `DTO`s (all business totals pre-calculated here, never in UI!), Ports, and Singleton `InMemory` repositories.
   - **ATOMICITY & READABILITY HARD RULE:** Never mutate live `InMemory` dictionaries in-place before external ports (e.g., accounting/inventory) succeed! Follow the clean immutable snapshot/staging pattern (like `FinancialOnboardingWorkflows.cs`): validate all Core invariants & call cross-domain ports *before* committing the new state snapshot, so any failure leaves state 100% untouched. Separate command handlers cleanly by responsibility — **dense 80-line one-liner God-handlers are strictly forbidden**.
2. **Strict 1-to-1 MVVM & WPF Shell Guardrails (`Chabokyaar.UI`):**
   - **STRICT 1-TO-1 PAGE VIEWMODEL RULE:** Every `RouteKey` registered in `IPageRegistry` MUST have its own independent ViewModel, inheriting directly from `PageViewModelBase` or a documented framework `PagedPageViewModelBase` variant, with only its own state and commands. **Inheriting multiple page ViewModels from a shared God-ViewModel (`class PageAViewModel : GodViewModel`) is STRICTLY FORBIDDEN.**
   - **DIRECT CQRS DI ONLY:** Inject `IQueryHandler<TQuery, TResult>`, `ICommandHandler<TCommand, TResult>`, and shell services (`INavigationService`, `IToastService`, `IConfirmationService`, `IModuleEventBus`) directly into each ViewModel constructor (max 5–6 dependencies). **Inventing wrapper/service-locator facades like `*Session` to bypass handler DI is FORBIDDEN.**
   - **XAML Design System & Shell Components:** Zero raw `#Hex` colors (always `{DynamicResource ...}` from `resources-catalog.md`), zero `FontSize < 12` (base `14px`), **max 1 `Button.Primary` per active view/modal**, `Style="{StaticResource Text.TabularNumber}"` + Persian digits/thousands separator for all numbers/money, mandatory `<comp:FormField>`, `<comp:EmptyStateView>`, 4 mandatory states (`IsBusy`, `IsEmpty`, `HasError`, `Loaded`), `<PageName>ViewModel.DesignData.cs`, and formatted multi-line XAML (never minified single-line XAML!).

---

## 3. Sequential Build & End-of-Task Protocol

1. **NEVER Run Concurrent `dotnet build` / `dotnet test` Commands:**
   - Running two `dotnet` commands in parallel locks shared output DLLs (`CS2012` / file-lock errors) and wastes minutes! Always run `dotnet` build/test commands **strictly sequentially** (one at a time, or chained with `&&`).
2. **Targeted Verification:**
   - Stage 1: `dotnet test tests/Core.UnitTests/Core.UnitTests.csproj -nologo`
   - Stage 3A: `dotnet test tests/Chabokyaar.Application.UnitTests/Chabokyaar.Application.UnitTests.csproj -nologo`
   - Stage 3B: `python .agent/scripts/verify-chabok-ui.py` and `dotnet build Chabokyaar.UI/Chabokyaar.UI.csproj -nologo`
   - Always verify `0 Error(s), 0 Warning(s)` before handing off.
3. **Sync Context Radars (When Changed):**
   - If `Chabokyaar.Application/**` contracts changed: `python .agent/scripts/sync-app-contracts.py` (use `PYTHONIOENCODING=utf-8` on Windows consoles if needed).
   - If `Chabokyaar.UI/Resources/**` changed: `python .agent/scripts/sync-resources-catalog.py`
4. **State Hygiene (Zero Document Bloat):**
   - Keep feature design in `.agent/blueprint/features/<feat>/spec.md` (no legacy 5-file sprawl).
   - Keep `.agent/state/CURRENT.md` strictly **≤ 35 lines**, update `.agent/state/FEATURES.md` checkboxes at milestones, and append **1 line** to `.agent/state/HISTORY.md`.
