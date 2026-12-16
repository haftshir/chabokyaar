# AGENTS.md — Chabokyaar AI Router (Codex Entrypoint)

> **CRITICAL TOKEN & ARCHITECTURE RULE:** Do NOT scan the repository blindly. Do NOT read XAML resource files (`Chabokyaar.UI/Resources/**`) or `HISTORY.md` in full. Always follow the Progressive Disclosure sequence below.

## 1. Mandatory Startup Sequence (Every Session)
1. **Read Hot State First:** Open `.agent/state/CURRENT.md` (~30 lines). It tells you:
   - Which **Bounded Context / Feature** is active.
   - Which **Pipeline Stage** (`1: CORE`, `2: APPLICATION`, `3: UI + InMemory`, or `4: INFRASTRUCTURE`) you are executing.
   - The exact path to the user's requirements in `.agent/blueprint/`.
2. **Read Architecture Map (if creating/moving files):** `.agent/architecture/SOLUTION_MAP.md` & `.agent/architecture/PIPELINE_ALGORITHM.md`.
3. **Load ONLY the Active Stage Playbook:**
   - Stage 1 (`Core.*`) ➔ Read `.agent/playbooks/01_CORE.md` + active `domain_rules.md`
   - Stage 2 (`Chabokyaar.Application`) ➔ Read `.agent/playbooks/02_APPLICATION.md` + active `domain_rules.md`
   - Stage 3 (`Chabokyaar.UI`) ➔ Read `.agent/playbooks/03_UI_VIEWS.md` + `.agent/profile/resources-catalog.md` + `.agent/context/application-contracts.md` + active `views_spec.md`
   - Stage 4 (`Chabokyaar.Infrastructure`) ➔ **STOP** unless `UI Sign-Off` is `[x] APPROVED` in `.agent/state/FEATURES.md`. Then read `.agent/playbooks/04_INFRASTRUCTURE.md`.

## 2. Non-Negotiable Architecture Guardrails
1. **Pipeline Order is Strictly:** `1. Core.*` ➔ `2. Chabokyaar.Application` ➔ `3. Chabokyaar.UI (+ In-Memory Fakes)` ⟲ *(User UI Iteration Loop)* ➔ **[HUMAN SIGN-OFF GATE]** ➔ `4. Chabokyaar.Infrastructure`.
2. **Dependency Direction:**
   - `Core.{Catalog,Inventory,Commerce,Treasury,Accounting}` have **ZERO** external NuGet dependencies and **ZERO** cross-project references (unless explicitly shared via `Core.SharedKernel` if introduced).
   - `Chabokyaar.Application` references `Core.*` projects ONLY. Defines CQRS `Commands`, `Queries`, `DTOs`, Repository/Service `Ports` (Interfaces), and **In-Memory Fake Repositories** for Stage 3 UI testing.
   - `Chabokyaar.UI` (**WPF .NET 9**, RTL-First) has **ZERO** business logic and **ZERO** reference to `Chabokyaar.Infrastructure` or DB/ORM packages. Talks only via `IQueryHandler<TQuery, TResult>` and `ICommandHandler<TCommand, TResult>`.
   - **XAML Hard Rules:** Zero raw `#Hex` colors, zero `FontSize < 12` (base is `14px`), max **1** `Button.Primary` per view, `Text.TabularNumber` + Persian digits for all numbers/money, `4/8px` grid spacing, max 5 sidebar modules (`IPageRegistry` enforces this).
3. **Human Blueprint Authority:** Never invent business rules or UI fields silently. Source of truth is `.agent/blueprint/`. If a requirement is ambiguous, ask the user or log an open question in `CURRENT.md`.

## 3. End-of-Task State & Verification Protocol
Before finishing your turn:
1. If `Chabokyaar.UI/Resources/**` changed: `python .agent/scripts/sync-resources-catalog.py`
2. If `Chabokyaar.Application/**` contracts changed: `python .agent/scripts/sync-app-contracts.py`
3. Build & test affected projects (`0 Error(s), 0 Warning(s)`): `dotnet build` / `dotnet test`
4. Update `.agent/state/CURRENT.md` (and `.agent/state/FEATURES.md` if stage changed), and **append** 1 single-line summary to `.agent/state/HISTORY.md` (never read full `HISTORY.md`).
