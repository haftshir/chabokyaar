# رادار قراردادهای لایهٔ Application (`application-contracts.md`)

> **تولیدشده به‌صورت خودکار توسط `.agent/scripts/sync-app-contracts.py`**
> **قانون Codex:** برای ساخت ViewModelها فقط از قراردادهای زیر استفاده کن. پوشهٔ `Chabokyaar.Application` برای ایجنتِ UI **فقط خواندنی (Read-Only)** است. اگر فیلدی کم است، `Contract Gap` گزارش بده.

---

## ۱. کوئری‌های خواندن داده (`Queries`) (12 مورد)

| نام قرارداد | فیلدها / امضا | ارث‌بری / خروجی | فایل منبع |
|---|---|---|---|
| `GetWarehousesQuery` | `()` | `—` | `Modules/Inventory/Queries/InventoryQueries.cs` |
| `GetWarehouseDefaultsQuery` | `()` | `—` | `Modules/Inventory/Queries/InventoryQueries.cs` |
| `GetStockDocumentsQuery` | `(Guid? DocumentId = null, int PageNumber = 1, int PageSize = 25)` | `—` | `Modules/Inventory/Queries/InventoryQueries.cs` |
| `GetCountDocumentsQuery` | `(Guid? DocumentId = null, int PageNumber = 1, int PageSize = 25)` | `—` | `Modules/Inventory/Queries/InventoryQueries.cs` |
| `ReviewCountQuery` | `(Guid DocumentId, int PageNumber = 1, int PageSize = 25)` | `—` | `Modules/Inventory/Queries/InventoryQueries.cs` |
| `GetInventoryBalancesQuery` | `(Guid? WarehouseId = null, Guid? ProductId = null, int PageNumber = 1, int PageSize = 25)` | `—` | `Modules/Inventory/Queries/InventoryQueries.cs` |
| `GetStockMovementsQuery` | `(Guid ProductId, Guid? WarehouseId = null, int PageNumber = 1, int PageSize = 25)` | `—` | `Modules/Inventory/Queries/InventoryQueries.cs` |
| `GetReplacementReportQuery` | `(Guid? WarehouseId = null)` | `—` | `Modules/Inventory/Queries/InventoryQueries.cs` |
| `GetStartupStatusQuery` | `(record properties)` | `—` | `Modules/Platform/Queries/PlatformQueries.cs` |
| `GetCurrentSessionQuery` | `(record properties)` | `—` | `Modules/Platform/Queries/PlatformQueries.cs` |
| `GetPlatformDashboardQuery` | `(record properties)` | `—` | `Modules/Platform/Queries/PlatformQueries.cs` |
| `GetFinancialOnboardingReadinessQuery` | `(record properties)` | `—` | `Modules/Treasury/Queries/FinancialOnboardingQueries.cs` |

---

## ۲. فرمان‌های تغییر وضعیت (`Commands`) (15 مورد)

| نام قرارداد | فیلدها / امضا | ارث‌بری / خروجی | فایل منبع |
|---|---|---|---|
| `SetupWarehousesCommand` | `(Guid OperationId, ImmutableArray<WarehouseInputDto> Warehouses, int GeneralIndex = 0, int PurchaseIndex = 0, bool Skip = false)` | `—` | `Modules/Inventory/Commands/InventoryCommands.cs` |
| `SaveWarehouseCommand` | `(WarehouseInputDto Warehouse, Guid? Id = null)` | `—` | `Modules/Inventory/Commands/InventoryCommands.cs` |
| `SetWarehouseDefaultsCommand` | `(Guid GeneralId, Guid PurchaseId)` | `—` | `Modules/Inventory/Commands/InventoryCommands.cs` |
| `SaveStockDraftCommand` | `(Guid DocumentId, StockOperation Operation, ImmutableArray<StockLineInputDto> Lines)` | `—` | `Modules/Inventory/Commands/InventoryCommands.cs` |
| `PostStockDocumentCommand` | `(Guid DocumentId)` | `—` | `Modules/Inventory/Commands/InventoryCommands.cs` |
| `StartCountCommand` | `(Guid DocumentId, Guid WarehouseId)` | `—` | `Modules/Inventory/Commands/InventoryCommands.cs` |
| `SaveCountLineCommand` | `(Guid DocumentId, CountLineInputDto Line, bool Recount = false)` | `—` | `Modules/Inventory/Commands/InventoryCommands.cs` |
| `PostCountCommand` | `(Guid DocumentId)` | `—` | `Modules/Inventory/Commands/InventoryCommands.cs` |
| `InitializePlatformCommand` | `(record properties)` | `—` | `Modules/Platform/Commands/PlatformCommands.cs` |
| `SelectFragranceDatabaseCommand` | `(string Path)` | `—` | `Modules/Platform/Commands/PlatformCommands.cs` |
| `CompleteOnboardingCommand` | `(BusinessProfileInputDto Business, WarehouseSetupInputDto Warehouse, TreasurySetupInputDto Treasury, AdminSetupInputDto Administrator, LogoInputDto? Logo = null)` | `—` | `Modules/Platform/Commands/PlatformCommands.cs` |
| `SignInWithPinCommand` | `(string Username, string Pin)` | `—` | `Modules/Platform/Commands/PlatformCommands.cs` |
| `SignOutCommand` | `(record properties)` | `—` | `Modules/Platform/Commands/PlatformCommands.cs` |
| `CompleteFinancialOnboardingCommand` | `(Guid OperationId, FinancialOnboardingInputDto Input)` | `—` | `Modules/Treasury/Commands/FinancialOnboardingCommands.cs` |
| `RegisterOpeningBalanceCommand` | `(Guid ResourceId, TreasuryResourceKind ResourceKind, decimal AmountRials, Guid ReferenceId, DateOnly EntryDate)` | `—` | `Modules/Treasury/Commands/FinancialOnboardingCommands.cs` |

---

## ۳. مدل‌های انتقال داده و خروجی‌ها (`DTOs & Results`) (44 مورد)

| نام قرارداد | فیلدها / امضا | ارث‌بری / خروجی | فایل منبع |
|---|---|---|---|
| `PagedResult<T>` | `( IReadOnlyList<T> Items, int TotalCount, int PageNumber, int PageSize)` | `—` | `Common/Results.cs` |
| `InventoryResult<T>` | `(T? Value, AppError? Error = null, int? Line = null)` | `—` | `Modules/Inventory/DTOs/InventoryDtos.cs` |
| `WarehouseInputDto` | `(string Name, string? Description = null, string? Code = null)` | `—` | `Modules/Inventory/DTOs/InventoryDtos.cs` |
| `WarehouseDto` | `(Guid Id, string Code, string Name, string? Description, bool IsDefault)` | `—` | `Modules/Inventory/DTOs/InventoryDtos.cs` |
| `WarehouseDefaultsDto` | `(Guid? GeneralId, Guid? PurchaseId)` | `—` | `Modules/Inventory/DTOs/InventoryDtos.cs` |
| `StockLineInputDto` | `(Guid ProductId, decimal Quantity, Guid? WarehouseId = null, Guid? DestinationId = null, decimal? UnitCostTomans = null, StockLossReason? LossReason = null, string? Description = null, Guid? OriginalMovementId = null)` | `—` | `Modules/Inventory/DTOs/InventoryDtos.cs` |
| `StockDocumentDto` | `(Guid Id, StockOperation Operation, ImmutableArray<StockLineInputDto> Lines, ImmutableArray<Guid> MovementIds, DateTimeOffset? PostedAt)` | `—` | `Modules/Inventory/DTOs/InventoryDtos.cs` |
| `CountLineInputDto` | `(Guid ProductId, decimal Quantity, string? ShortageReason = null, decimal? SurplusUnitCostTomans = null, long? CountedThrough = null)` | `—` | `Modules/Inventory/DTOs/InventoryDtos.cs` |
| `CountLineDto` | `(CountLineInputDto Input, long CountedThrough, Guid? MovementId = null)` | `—` | `Modules/Inventory/DTOs/InventoryDtos.cs` |
| `CountDocumentDto` | `(Guid Id, Guid WarehouseId, ImmutableArray<CountLineDto> Lines, DateTimeOffset? PostedAt)` | `—` | `Modules/Inventory/DTOs/InventoryDtos.cs` |
| `CountReviewRowDto` | `(Guid ProductId, string Name, StockUnit Unit, decimal Recorded, decimal? Counted, decimal? Effective, decimal? Difference, bool RequiresReason, bool RequiresCost, bool RequiresReview, long CurrentCursor)` | `—` | `Modules/Inventory/DTOs/InventoryDtos.cs` |
| `InventoryBalanceDto` | `(Guid ProductId, string Name, StockUnit Unit, decimal Quantity, decimal? AverageUnitCostTomans, Guid? WarehouseId)` | `—` | `Modules/Inventory/DTOs/InventoryDtos.cs` |
| `MovementDto` | `(Guid Id, Guid ProductId, StockMovementKind Kind, Guid? WarehouseSourceId, Guid? WarehouseDestinationId, decimal Quantity, decimal? UnitCostTomans, DateTimeOffset PostedAt, Guid? ReversesMovementId, StockReversalStatus ReversalStatus, StockLossReason? LossReason, string? Description)` | `—` | `Modules/Inventory/DTOs/InventoryDtos.cs` |
| `ReplacementReportDto` | `(int ProductTypes, IReadOnlyDictionary<StockUnit, decimal> AmountsByUnit, decimal PricedValueTomans, IReadOnlyList<Guid> UnpricedProducts)` | `—` | `Modules/Inventory/DTOs/InventoryDtos.cs` |
| `InventoryItemDto` | `(Guid Id, string Name, StockUnit Unit, decimal? ReplacementPriceTomans)` | `—` | `Modules/Inventory/Ports/InventoryPorts.cs` |
| `InventoryItemsResult` | `(bool Available, ImmutableArray<InventoryItemDto> Items)` | `—` | `Modules/Inventory/Ports/InventoryPorts.cs` |
| `StartupStatusDto` | `(bool IsRegistered, string FragranceDatabasePath, DependencyHealth FragranceDatabaseHealth, StartupDestination Destination, OnboardingStep? NextOnboardingStep, string? DefaultUsername = null)` | `—` | `Modules/Platform/DTOs/PlatformDtos.cs` |
| `InitializationResult` | `(StartupStatusDto Startup, DependencyHealth PocketBaseHealth, AppError? Error)` | `—` | `Modules/Platform/DTOs/PlatformDtos.cs` |
| `FragranceDatabaseSelectionResult` | `(StartupStatusDto Startup, AppError? Error)` | `—` | `Modules/Platform/DTOs/PlatformDtos.cs` |
| `BusinessProfileInputDto` | `(string Name, string? Address = null, string? PhoneNumber = null)` | `—` | `Modules/Platform/DTOs/PlatformDtos.cs` |
| `LogoInputDto` | `(string FileName, ImmutableArray<byte> Content)` | `—` | `Modules/Platform/DTOs/PlatformDtos.cs` |
| `BankAccountInputDto` | `(string Name, string CardNumber, string? Iban = null, string? AccountNumber = null)` | `—` | `Modules/Platform/DTOs/PlatformDtos.cs` |
| `TreasurySetupInputDto` | `( bool Skip, BankAccountInputDto? BankAccount = null, ImmutableArray<CashBoxInputDto> CashBoxes = default, ImmutableArray<Chabokyaar.Application.Modules.Treasury.DTOs.BankAccountInputDto> BankAccounts = default, ImmutableArray<PosTerminalInputDto> PosTerminals = default, ImmutableArray<PaymentGatewayInputDto> PaymentGateways = default, DateOnly? OpeningDate = null)` | `—` | `Modules/Platform/DTOs/PlatformDtos.cs` |
| `WarehouseSetupInputDto` | `(bool Skip, string? Name = null, ImmutableArray<Chabokyaar.Application.Modules.Inventory.DTOs.WarehouseInputDto> Warehouses = default, int GeneralIndex = 0, int PurchaseIndex = 0)` | `—` | `Modules/Platform/DTOs/PlatformDtos.cs` |
| `AdminSetupInputDto` | `(string FullName, string Username, string Pin)` | `—` | `Modules/Platform/DTOs/PlatformDtos.cs` |
| `OnboardingResult` | `(OnboardingStep NextStep, CurrentSessionDto? Session, AccountingSetupStatus Accounting, AppError? Error)` | `—` | `Modules/Platform/DTOs/PlatformDtos.cs` |
| `CurrentSessionDto` | `(Guid UserId, string FullName, string Username, string Role)` | `—` | `Modules/Platform/DTOs/PlatformDtos.cs` |
| `SignInResult` | `(CurrentSessionDto? Session, DateTimeOffset? LockedUntil, AppError? Error)` | `—` | `Modules/Platform/DTOs/PlatformDtos.cs` |
| `SignOutResult` | `(bool IsSignedOut)` | `—` | `Modules/Platform/DTOs/PlatformDtos.cs` |
| `BusinessLogoDto` | `(string FileName, ImmutableArray<byte> Content)` | `—` | `Modules/Platform/DTOs/PlatformDtos.cs` |
| `PlatformDashboardDto` | `(string? BusinessName, BusinessLogoDto? Logo, int? ProductCount, bool ShowFirstProductBanner, AppError? Error)` | `—` | `Modules/Platform/DTOs/PlatformDtos.cs` |
| `CashBoxInputDto` | `(string Title, decimal OpeningBalanceRials = 0m, bool IsDefault = false)` | `—` | `Modules/Treasury/DTOs/FinancialOnboardingDtos.cs` |
| `BankAccountInputDto` | `(string BankName, string Title, string CardNumber, string? AccountNumber = null, string? Iban = null, decimal OpeningBalanceRials = 0m)` | `—` | `Modules/Treasury/DTOs/FinancialOnboardingDtos.cs` |
| `PosTerminalInputDto` | `(string Title, string TerminalNumber, int BankIndex, bool IsDefault = false)` | `—` | `Modules/Treasury/DTOs/FinancialOnboardingDtos.cs` |
| `PaymentGatewayInputDto` | `(string Title, string GatewayCode, int BankIndex)` | `—` | `Modules/Treasury/DTOs/FinancialOnboardingDtos.cs` |
| `FinancialOnboardingInputDto` | `( ImmutableArray<CashBoxInputDto> CashBoxes, ImmutableArray<BankAccountInputDto> BankAccounts, ImmutableArray<PosTerminalInputDto> PosTerminals, ImmutableArray<PaymentGatewayInputDto> PaymentGateways, DateOnly OpeningDate)` | `—` | `Modules/Treasury/DTOs/FinancialOnboardingDtos.cs` |
| `CashBoxDto` | `(Guid Id, string Title, decimal BalanceRials, Guid LedgerAccountId, bool IsDefault)` | `—` | `Modules/Treasury/DTOs/FinancialOnboardingDtos.cs` |
| `BankAccountDto` | `(Guid Id, string BankName, string Title, string CardNumber, string? AccountNumber, string? Iban, decimal BalanceRials, Guid LedgerAccountId)` | `—` | `Modules/Treasury/DTOs/FinancialOnboardingDtos.cs` |
| `PosTerminalDto` | `(Guid Id, string Title, string TerminalNumber, Guid BankAccountId, Guid SourceId, bool IsDefault)` | `—` | `Modules/Treasury/DTOs/FinancialOnboardingDtos.cs` |
| `PaymentGatewayDto` | `(Guid Id, string Title, string GatewayCode, Guid BankAccountId, Guid SourceId)` | `—` | `Modules/Treasury/DTOs/FinancialOnboardingDtos.cs` |
| `FinancialOnboardingResultDto` | `( ImmutableArray<CashBoxDto> CashBoxes, ImmutableArray<BankAccountDto> BankAccounts, ImmutableArray<PosTerminalDto> PosTerminals, ImmutableArray<PaymentGatewayDto> PaymentGateways, ImmutableArray<Guid> OpeningJournalIds)` | `—` | `Modules/Treasury/DTOs/FinancialOnboardingDtos.cs` |
| `FinancialOnboardingReadinessDto` | `( int CashBoxCount, int BankAccountCount, int PosTerminalCount, int PaymentGatewayCount, int BanksMissingLedgerLinks, int CashBoxesMissingLedgerLinks, bool CanComplete)` | `—` | `Modules/Treasury/DTOs/FinancialOnboardingDtos.cs` |
| `OpeningBalanceResultDto` | `(Guid ResourceId, Guid JournalId, decimal AmountRials)` | `—` | `Modules/Treasury/DTOs/FinancialOnboardingDtos.cs` |
| `FinancialOnboardingResult<T>` | `(T? Value, ImmutableArray<AppError> Errors)` | `—` | `Modules/Treasury/DTOs/FinancialOnboardingDtos.cs` |

---

## ۴. شمارش‌ها (`Enums`) (6 مورد)

| نام قرارداد | فیلدها / امضا | ارث‌بری / خروجی | فایل منبع |
|---|---|---|---|
| `StockOperation` | `Opening \| Purchase \| Sale \| Transfer \| Loss \| Reverse` | `enum` | `Modules/Inventory/DTOs/InventoryDtos.cs` |
| `StartupDestination` | `SelectFragranceDatabase \| Onboarding \| SignIn` | `enum` | `Modules/Platform/DTOs/PlatformDtos.cs` |
| `OnboardingStep` | `BusinessProfile \| Warehouse \| Treasury \| Administrator \| Finalize \| Complete` | `enum` | `Modules/Platform/DTOs/PlatformDtos.cs` |
| `AccountingSetupStatus` | `NotPrepared \| SampleOnly` | `enum` | `Modules/Platform/DTOs/PlatformDtos.cs` |
| `DependencyHealth` | `NotChecked \| Available \| Missing \| Unavailable` | `enum` | `Modules/Platform/DTOs/PlatformDtos.cs` |
| `TreasuryResourceKind` | `CashBox \| BankAccount` | `enum` | `Modules/Treasury/DTOs/FinancialOnboardingDtos.cs` |
