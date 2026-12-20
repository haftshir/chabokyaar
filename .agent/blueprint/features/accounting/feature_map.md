# نقشهٔ پیاده‌سازی فیچر — ACC-01 / کدینگ و اسناد حسابداری

- محدوده و نتیجهٔ قابل مشاهده: Stage 1؛ اسکلت حساب‌ها، سال مالی، اسناد روزنامهٔ دوطرفه، خطوط سند، حساب‌های پیش‌فرض، دسته‌های هزینه و ماندهٔ طرف‌حساب در `Core.Accounting`.
- وضعیت نقشه: `VERIFIED`
- آخرین بررسی: 2026-12-19؛ `dotnet build` و `dotnet test` موفق.
- تصمیم‌ها و مشخصات مرتبط: [تصمیم‌نامهٔ هسته](../../cores/Core.Accounting.md)، `ACC-D01..09` و محدودهٔ Stage 1.

## مسیر اجرای سناریوها

| سناریو | Core و قانون | نتیجه و تست |
|---|---|---|
| ثبت سند قطعی | `JournalEntry.Post`؛ برابری جمع بدهکار و بستانکار | `PostedEntryRequiresBalancedDebitsAndCredits` |
| قفل دوره | `FiscalYear.Close` و `EnsureOpen` | `ClosedFiscalYearRejectsNewEntryAndPosting` |
| ممنوعیت تغییر سند قطعی | `JournalEntry.EnsureDraft` | `PostedEntryCannotBeChanged` |
| حساب‌ها و دسته‌های پیش‌فرض | `AccountingDefaults.Create` و `AddExpenseCategory` | `DefaultsContainSystemAccountsAndExtensibleExpenseCategories` |

## فهرست فایل‌ها

| لایه | مسیر | نمادها |
|---|---|---|
| Core | `Core.Accounting/Entities/Account.cs`, `FiscalYear.cs`, `JournalEntry.cs`, `JournalLine.cs`, `PartyBalance.cs`, `ExpenseCategory.cs` | مدل‌های دامنه و invariantها |
| Core | `Core.Accounting/Services/AccountingDefaults.cs` | حساب‌ها و دسته‌های پیش‌فرض |
| Tests | `tests/Core.UnitTests/Accounting/AccountingDomainTests.cs` | تست‌های واحد ACC-01 |

## راست‌آزمایی

- `dotnet build Core.Accounting/Core.Accounting.csproj --no-restore`: بدون خطا و هشدار.
- `dotnet test tests/Core.UnitTests/Core.UnitTests.csproj --no-restore`: ۵۹ تست موفق.
- Accounting scope validation: 12 focused tests pass, including reversal/adjustment, treasury subaccounts, profit reporting, party balances, and Auto-Posting contracts.
- هیچ ارجاع مستقیمی به `Core.Treasury`، `Core.Commerce` یا `Core.Inventory` در Accounting ایجاد نشده است.

## Application Stage 2B — Onboarding

| Workflow | Contracts and handlers | Ports/Fakes | Tests |
|---|---|---|---|
| `ACC-ONB-W01`, `ACC-ONB-W01C` | `CompleteFinancialOnboardingCommand`, `CompleteFinancialOnboardingCommandHandler` | `IFinancialOnboardingRepository`, `InMemoryFinancialOnboardingRepository` | `CompleteOnboardingCreatesResourcesLedgerLinksAndOpeningJournals` |
| `ACC-ONB-W02`, `ACC-ONB-W03` | `FinancialOnboardingResultDto`, `FinancialOnboardingReadinessDto`, `GetFinancialOnboardingReadinessQueryHandler` | Atomic in-memory onboarding state; POS/gateway `SourceId` preserved | `InvalidBatchReturnsAllValidationErrorsAndPersistsNothing`, `ReplayingOperationReturnsSameResultWithoutDuplicatingResources` |
| `ACC-ONB-W04` | `RegisterOpeningBalanceCommand`, `RegisterOpeningBalanceCommandHandler` | Accounting ledger provisioning and opening journal creation | `SeparateOpeningBalanceCreatesOneJournalForExistingResource` |

- Application contracts are synchronized in `.agent/context/application-contracts.md`.
- Scope remains limited to Onboarding; UI and Infrastructure are not implemented.
