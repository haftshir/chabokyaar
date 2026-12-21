# Application Workflows — ACC-01 Accounting Onboarding

- Version: `v0.1`
- Status: `APPROVED`
- Scope: onboarding of cash boxes, bank accounts, POS terminals, and payment gateways, with Accounting provisioning coordinated through Treasury.
- Out of scope: daily receipts/payments, cheque lifecycle, sales posting, and infrastructure persistence.
- Inputs and evidence: `Core.Accounting.md`, `Core.Treasury.md`, `Core.Platform.md`, `SYSTEM_DOMAINS_MAP.md`, and the decisions recorded below.
- Explicit approval: `v0.1` approved by user on `2026-12-21`; the onboarding slice was subsequently implemented and tested in Stage 2B.

## Workflows

| Identifier / goal | Start, preconditions, and inputs | Ordered steps: Core rule, owner, and port | Successful output and effect | Failure, remaining effect, and continuation |
|---|---|---|---|---|
| ACC-ONB-W01 / provision a bank account | Financial onboarding contains a valid bank name and card number; account number and IBAN are optional; optional opening balance may be supplied here. | Treasury validates and creates `BankAccount`; Application requests the matching ledger subaccount through `IAccountingProvisioningPort`; Accounting returns `LedgerAccountId`; when an opening balance is supplied, Application creates the balanced opening entry. | Bank account DTO with its `LedgerAccountId` and opening-balance reference when applicable. | Invalid bank data or an Accounting failure rolls back the unit of work; no bank is reported as fully ready without its ledger link. Retry is idempotent by operation reference. |
| ACC-ONB-W01C / provision a cash box | Financial onboarding contains a cash-box title and optional opening balance. | Treasury validates and creates `CashBox`; Application requests the matching ledger subaccount through `IAccountingProvisioningPort`; when an opening balance is supplied, Application creates the balanced opening entry. | Cash-box DTO with its `LedgerAccountId` and opening-balance reference when applicable. | Invalid data or an Accounting failure rolls back the unit of work; no cash box is reported as fully ready without its ledger link. |
| ACC-ONB-W02 / complete financial onboarding atomically | One or more cash boxes, bank accounts, POS terminals, and gateways are staged; every POS/gateway selects a bank staged in the same onboarding session. | Application validates the complete batch and returns all validation errors together; Treasury creates the resources; Accounting provisions ledger subaccounts for cash boxes and banks; Application persists all links and optional opening entries in one `IUnitOfWork`. | A completed financial-onboarding result containing all created resource IDs and cash-box/bank ledger links. | Any validation, Treasury, or Accounting failure rolls back the whole batch. No success is returned for a partially completed batch. |
| ACC-ONB-W03 / register POS and gateway source identity | A valid bank exists in the onboarding batch; POS and gateway are independent resources and each requires `BankAccountId`. | Treasury creates each source and returns its `SourceId`; Application stores the source-to-bank relationship. No separate ledger account is created for POS or gateway. | POS/gateway DTOs include `SourceId` and `BankAccountId`, enabling later source-specific inflow reporting. | Missing or inactive bank rejects the source; the batch remains atomic. Source-specific reporting is deferred to a later Treasury/Application workflow and must filter by `SourceId`. |
| ACC-ONB-W04 / support a separate opening-balance workflow | A bank or cash resource already exists and has not received an opening balance; a unique opening reference is supplied. | Treasury validates that the resource has no prior opening balance; Application requests the corresponding balanced Accounting entry; both changes commit atomically. | Opening-balance result with journal reference and resource reference. | Duplicate opening reference or an existing opening balance is rejected without changing state. |
| ACC-ONB-W05 / read financial onboarding readiness | Onboarding resources and their links are available for querying. | Query Treasury resources and their `SourceId`/`BankAccountId`; query Accounting provisioning status and ledger links; return a combined readiness view. | Read-only status showing resources, bank ledger links, missing links, and whether the financial step can complete. | Missing neighbor state is reported explicitly; no `NoOp` success is returned. |

## Dialogue and decisions

| Identifier / topic | User decision or evidence | Alternatives and consequence | Status | Result and reference |
|---|---|---|---|---|
| ACC-ONB-D01 / opening balance paths | Opening balance may be entered during resource creation or through a separate opening workflow. | Supporting both paths requires a unique opening reference and duplicate prevention. | `[DECIDED]` | User decision, 2026-12-21; `TRS-R03`, `TRS-D01`. |
| ACC-ONB-D02 / atomic batch | The complete financial-resource step is one transaction; failure of one item rolls back all items. | Per-resource commits would allow partial onboarding. | `[DECIDED]` | User decision, 2026-12-21; `ACC-R10`, `TRS-R10`, `ADR-04`. |
| ACC-ONB-D03 / POS and gateway accounting identity | POS and gateway remain Treasury sources; reports can be separated by their `SourceId`. | Separate ledger subaccounts are unnecessary for this onboarding scope. | `[DECIDED]` | User decision, 2026-12-21; `TRS-R02`, `TRS` source identity. |
| ACC-ONB-D04 / neighbor availability | Treasury and Accounting Applications are implemented together for this onboarding slice. | A missing neighbor is therefore a build/integration failure, not a successful pending completion. | `[DECIDED]` | User decision, 2026-12-21; anti-deceptive `NoOp` rule. |
| ACC-ONB-D05 / cash box and validation response | Cash boxes are included; batch validation returns all validation errors together. The UI should prevent foreseeable invalid input where possible. | Returning only the first error slows correction; UI prevention does not replace Application validation. | `[DECIDED]` | User decision, 2026-12-21. |
| ACC-ONB-D06 / workflow approval | Version `v0.1` is approved, while implementation remains outside the current step. | Approval unlocks the later Stage 2B gate but does not start it automatically. | `[DECIDED]` | User decision, 2026-12-21; Stage 2B intentionally deferred. |

## Acceptance scenarios for Stage 2B

- A bank with valid required fields is created and receives exactly one linked ledger subaccount.
- A cash box with valid required fields is created and receives exactly one linked ledger subaccount.
- A POS or gateway without a valid bank is rejected.
- A batch containing multiple banks, POS terminals, and gateways commits all resources or none.
- A batch with multiple validation problems returns all validation errors together and persists nothing.
- Opening balance can be supplied during creation or through the separate workflow, but duplicate opening is rejected.
- POS/gateway DTOs preserve `SourceId`; later inflow reporting can filter by source without creating a second ledger account.
- Any missing Treasury/Accounting result is returned as an explicit error; no deceptive success is produced.
