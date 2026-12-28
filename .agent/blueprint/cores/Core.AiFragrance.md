# Core.AiFragrance — Thought Intake & Decision Ledger

> Prefix: `AIF`  
> Foundation Status: `STAGE_1_CORE_BUILT`  
> Open Decisions Count: `0` (Stage 1 decisions locked on 2026-12-28)

## 1. Domain Ownership (Boundary)

`Core.AiFragrance` is the pure domain engine for **offline fragrance blending, vectorization, mood/occasion mapping, and genetic/greedy/random blend search**.
- **Owns:** Reference perfume profile model (`PerfumeProfile`, notes, accords, community votes), `FragranceFamily`/`Mood`/`Occasion` taxonomy, `BlendConstraint`, `BlendResult` (with essence & fixative gram calculations), `FragranceVector`, `Vectorizer`, `IAccordMoodMapper`, and `IBlendingEngine`.
- **Does NOT own:** Shop inventory quantities (`Core.Inventory`), retail pricing/SKUs (`Core.Catalog`), sales orders (`Core.Commerce`), or SQLite persistence (`Chabokyaar.Infrastructure`).

## 2. Confirmed Core Rules & Invariants

- **`AIF-R01` (2026-12-26):** The offline assistant proposes blends of multiple bulk fragrances in specific quantities or proportions, with fixative according to the selected concentration. The proposal can be saved and reused as a formula in Catalog. Commerce coordinates availability checks when the saved formula is used for an order (`COM-R05`).
- **`AIF-R02` (2026-12-28):** Reference perfumes (~144k DB) are modeled as pure Domain Entities/Value Objects (`PerfumeProfile`, `PerfumeNote`, `PerfumeAccord`, `PerfumeVotes`) without ORM/SQLite schema coupling in Core.
- **`AIF-R03` (2026-12-28):** Physical blend quantities (`TotalGrams`, `Grams`, `TotalEssenceGrams`, `FixativeGrams`, `EssenceConcentrationPercent`) MUST use `decimal` (`01_CORE.md` precision rule). Internal normalized scoring/vector similarity (`0..1`) uses `double`.
- **`AIF-R04` (2026-12-28):** Search over shop inventory (typically 200–500 bulk oils) uses a two-phase approach: **Smart Candidate Pre-filtering** (`CandidatePoolSize`, excluding forbidden accords) followed by **`GeneticBeam`** (default), `Greedy`, or `RandomSample` + `SelectDiverseTopK` diversity penalty.
- **`AIF-R05` (2026-12-28):** Rich `Occasion` taxonomy (12 occasions including `SalesMeeting`, `RomanticDate`, `FamilyGathering`, `ExecutiveFormal`, `WeddingSpecial`, etc.) is mapped from accords, mood, longevity, sillage, and day/night scores via `IAccordMoodMapper`.

## 3. Closed Decisions (`[DECIDED]`)

- **`AIF-D01` `[DECIDED — 2026-12-28]`:** Replace `Schema/` POCOs with pure `Domain/` Entities & Value Objects (`PerfumeProfile : Entity<int>`) inheriting from `Core.SharedKernel` primitives, with `AiFragranceDomainException` for Persian invariant errors.
- **`AIF-D02` `[DECIDED — 2026-12-28]`:** Keep `BlendSearchEngine` (`GeneticBeam`, `Greedy`, `RandomSample`) + `Vectorizer` + `DefaultAccordMoodMapper` as the Stage 1 baseline; future refinements (e.g., advanced note-pyramid synergy or custom shop weights) will be added iteratively.

## 4. Core Model Impact Map

- **Entities:** `PerfumeProfile` (`Entity<int>`)
- **Value Objects:** `PerfumeNote`, `PerfumeAccord`, `PerfumeVotes`, `SimilarPerfume`, `BlendConstraint`, `BlendComponent`, `BlendResult`, `MoodProfile`
- **Enums:** `Gender`, `NoteTier`, `Season`, `Daypart`, `SimilarKind`, `FragranceFamily`, `Mood`, `Occasion`, `SearchStrategy`
- **Domain Services / Ports:** `IBlendingEngine`, `BlendSearchEngine`, `IAccordMoodMapper`, `DefaultAccordMoodMapper`, `Vectorizer`, `FragranceVector`
- **Exceptions:** `AiFragranceDomainException` (`DomainException`)
- **External dependencies:** `Core.SharedKernel` only (zero NuGet packages).

## 5. Cross-Core Touchpoints

- Application layer (`Chabokyaar.Application`) will fetch available shop bulk fragrances from `Inventory`/`Catalog`, map them to `PerfumeProfile`s from the reference DB, invoke `IBlendingEngine.SearchBlendsAsync`, and optionally save chosen `BlendResult`s as formulas in `Catalog`.
