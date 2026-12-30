# رادار قراردادهای لایهٔ Application (`application-contracts.md`)

> **تولیدشده به‌صورت خودکار توسط `.agent/scripts/sync-app-contracts.py`**
> **قانون Codex (Precision v2.1):** پیش از ساخت ViewModelها در **Stage 3B**، قراردادهای ساخته‌شده در **Stage 3A** را از این رادار بخوان و هندلرهای `IQueryHandler` / `ICommandHandler` را مستقیم به سازندهٔ ViewModel تزریق کن (ساخت کلاس واسط `*Session` ممنوع است). هر زمان در Stage 3A یا حلقهٔ بازخورد Stage 3 قراردادی در `Chabokyaar.Application` اضافه یا ویرایش شد، این اسکریپت را اجرا کن تا رادار به‌روز بماند.

---

## ۱. کوئری‌های خواندن داده (`Queries`) (57 مورد)

| نام قرارداد | فیلدها / امضا | ارث‌بری / خروجی | فایل منبع |
|---|---|---|---|
| `GetAtelierDashboardQuery` | `()` | `—` | `Modules/AiFragrance/Queries/AiFragranceQueries.cs` |
| `GetSmartProposalBootstrapQuery` | `(int? BasePerfumeId = null)` | `—` | `Modules/AiFragrance/Queries/AiFragranceQueries.cs` |
| `SearchSmartBlendsQuery` | `(SmartBlendRequestDto Request)` | `—` | `Modules/AiFragrance/Queries/AiFragranceQueries.cs` |
| `GetWorkbenchBootstrapQuery` | `()` | `—` | `Modules/AiFragrance/Queries/AiFragranceQueries.cs` |
| `AnalyzeManualBlendQuery` | `(AnalyzeManualBlendRequestDto Request)` | `—` | `Modules/AiFragrance/Queries/AiFragranceQueries.cs` |
| `NormalizeWorkbenchSharesQuery` | `( IReadOnlyList<int> Shares, int? StepPercent = null)` | `—` | `Modules/AiFragrance/Queries/AiFragranceQueries.cs` |
| `GetPerfumeShowcaseFilterOptionsQuery` | `()` | `—` | `Modules/AiFragrance/Queries/AiFragranceQueries.cs` |
| `GetPerfumeShowcaseQuery` | `( PageRequest Page, IReadOnlyList<string>? Brands = null, IReadOnlyList<string>? NoteSlugs = null, IReadOnlyList<string>? AccordSlugs = null, bool PopularWithImageOnly = true, bool InStockOnly = false, Gender? GenderFilter = null)` | `—` | `Modules/AiFragrance/Queries/AiFragranceQueries.cs` |
| `GetPerfumeProfileDetailQuery` | `( int PerfumeId, decimal? DefaultBottleGrams = null, decimal? DefaultConcentrationPercent = null)` | `—` | `Modules/AiFragrance/Queries/AiFragranceQueries.cs` |
| `GetCustomerFormulasQuery` | `( PageRequest Page, FormulaStockFilter StockFilter = FormulaStockFilter.All)` | `—` | `Modules/AiFragrance/Queries/AiFragranceQueries.cs` |
| `CalculateFormulaRefillPreviewQuery` | `( Guid FormulaId, decimal BottleGrams, decimal ConcentrationPercent)` | `—` | `Modules/AiFragrance/Queries/AiFragranceQueries.cs` |
| `GetWorkshopSettingsQuery` | `()` | `—` | `Modules/AiFragrance/Queries/AiFragranceQueries.cs` |
| `SearchReferenceFragrancesQuery` | `(string? SearchTerm = null, int PageNumber = 1, int PageSize = 20)` | `—` | `Modules/Catalog/Queries/CatalogQueries.cs` |
| `GetReferenceFragranceDetailsQuery` | `(long Id)` | `—` | `Modules/Catalog/Queries/CatalogQueries.cs` |
| `GetCatalogImageQuery` | `(string ImageKey)` | `—` | `Modules/Catalog/Queries/CatalogQueries.cs` |
| `GetCatalogCategoriesQuery` | `(record properties)` | `—` | `Modules/Catalog/Queries/CatalogQueries.cs` |
| `GetStoreCatalogItemsQuery` | `(string? SearchTerm = null, Guid? CategoryId = null, string? Brand = null, int PageNumber = 1, int PageSize = 20)` | `—` | `Modules/Catalog/Queries/CatalogQueries.cs` |
| `GetTransactionHistoryQuery` | `( PageRequest Page, DateOnly? From = null, DateOnly? To = null, InvoiceKind? Kind = null, PartyId? PersonId = null, InvoiceStatus? Status = null)` | `—` | `Modules/Commerce/Queries/GetTransactionHistoryQuery.cs` |
| `GetPurchaseBootstrapQuery` | `()` | `—` | `Modules/Commerce/Queries/PurchaseAndReturnQueries.cs` |
| `SearchPurchaseCatalogQuery` | `( CatalogItemKind CategoryKind, string? SearchText, string? BrandFilter = null)` | `—` | `Modules/Commerce/Queries/PurchaseAndReturnQueries.cs` |
| `SearchPurchaseSuppliersQuery` | `( string? SearchText, int Limit = 25)` | `—` | `Modules/Commerce/Queries/PurchaseAndReturnQueries.cs` |
| `GetInvoiceForReturnQuery` | `( Guid InvoiceId)` | `—` | `Modules/Commerce/Queries/PurchaseAndReturnQueries.cs` |
| `GetSalesBootstrapQuery` | `()` | `—` | `Modules/Commerce/Queries/SalesQueries.cs` |
| `SearchSalesCatalogQuery` | `( SalesCatalogGroup Group, PageRequest Page, string? SearchTerm = null, string? Brand = null, string? FragranceFamily = null)` | `—` | `Modules/Commerce/Queries/SalesQueries.cs` |
| `GetSalesBottlesQuery` | `()` | `—` | `Modules/Commerce/Queries/SalesQueries.cs` |
| `CalculatePerfumeSalePreviewQuery` | `( Guid EssenceCatalogItemId, Guid BottleCatalogItemId, int Quantity = 1)` | `—` | `Modules/Commerce/Queries/SalesQueries.cs` |
| `CalculateCustomBlendPreviewQuery` | `( Guid BottleCatalogItemId, IReadOnlyList<CustomBlendIngredientInputDto> Ingredients, bool FillWithFixative, int Quantity = 1)` | `—` | `Modules/Commerce/Queries/SalesQueries.cs` |
| `SearchAiFormulasQuery` | `( Guid BottleCatalogItemId, string? SearchTerm = null)` | `—` | `Modules/Commerce/Queries/SalesQueries.cs` |
| `SearchSalesCustomersQuery` | `( string? SearchTerm = null, int Limit = 25)` | `—` | `Modules/Commerce/Queries/SalesQueries.cs` |
| `SearchTransactionPeopleQuery` | `(string SearchText, int Limit = 25)` | `—` | `Modules/Commerce/Queries/SearchTransactionPeopleQuery.cs` |
| `GetReplacementDashboardQuery` | `(record properties)` | `—` | `Modules/Inventory/Queries/GetReplacementDashboardQuery.cs` |
| `GetInitialStockDraftQuery` | `(Guid BatchId)` | `—` | `Modules/Inventory/Queries/InitialStockQueries.cs` |
| `CheckInitialStockCardQuery` | `(InitialStockCardDto Card)` | `—` | `Modules/Inventory/Queries/InitialStockQueries.cs` |
| `GetStoreInventoryProductsQuery` | `(string? SearchTerm = null, Guid? CategoryId = null, string? Brand = null, ImmutableArray<Guid> WarehouseIds = default, int PageNumber = 1, int PageSize = 20)` | `—` | `Modules/Inventory/Queries/InitialStockQueries.cs` |
| `GetWarehousesQuery` | `(bool ActiveOnly = false)` | `—` | `Modules/Inventory/Queries/InventoryQueries.cs` |
| `GetWarehouseDefaultsQuery` | `()` | `—` | `Modules/Inventory/Queries/InventoryQueries.cs` |
| `GetStockDocumentsQuery` | `(Guid? DocumentId = null, int PageNumber = 1, int PageSize = 25)` | `—` | `Modules/Inventory/Queries/InventoryQueries.cs` |
| `GetCountDocumentsQuery` | `(Guid? DocumentId = null, int PageNumber = 1, int PageSize = 25)` | `—` | `Modules/Inventory/Queries/InventoryQueries.cs` |
| `ReviewCountQuery` | `(Guid DocumentId, int PageNumber = 1, int PageSize = 25, string? SearchTerm = null)` | `—` | `Modules/Inventory/Queries/InventoryQueries.cs` |
| `GetCountSummaryQuery` | `(Guid DocumentId)` | `—` | `Modules/Inventory/Queries/InventoryQueries.cs` |
| `GetInventoryBalancesQuery` | `(Guid? WarehouseId = null, Guid? ProductId = null, int PageNumber = 1, int PageSize = 25)` | `—` | `Modules/Inventory/Queries/InventoryQueries.cs` |
| `GetStockMovementsQuery` | `(Guid ProductId, Guid? WarehouseId = null, int PageNumber = 1, int PageSize = 25, DateTimeOffset? From = null, DateTimeOffset? To = null, StockMovementKind? Kind = null)` | `—` | `Modules/Inventory/Queries/InventoryQueries.cs` |
| `GetReplacementReportQuery` | `(Guid? WarehouseId = null)` | `—` | `Modules/Inventory/Queries/InventoryQueries.cs` |
| `GetStockThresholdQuery` | `(Guid ProductId)` | `—` | `Modules/Inventory/Queries/StockAlertQueries.cs` |
| `GetInventoryAlertSummaryQuery` | `()` | `—` | `Modules/Inventory/Queries/StockAlertQueries.cs` |
| `GetInventoryAlertProductsQuery` | `(InventoryAlertKind? Kind = null, int PageNumber = 1, int PageSize = 20, string? SearchTerm = null, Guid? CategoryId = null, string? Brand = null, Guid? WarehouseId = null)` | `—` | `Modules/Inventory/Queries/StockAlertQueries.cs` |
| `GetStartupStatusQuery` | `(record properties)` | `—` | `Modules/Platform/Queries/PlatformQueries.cs` |
| `GetCurrentSessionQuery` | `(record properties)` | `—` | `Modules/Platform/Queries/PlatformQueries.cs` |
| `GetPlatformDashboardQuery` | `(record properties)` | `—` | `Modules/Platform/Queries/PlatformQueries.cs` |
| `GetFinancialOnboardingReadinessQuery` | `(record properties)` | `—` | `Modules/Treasury/Queries/FinancialOnboardingQueries.cs` |
| `GetTreasuryDashboardQuery` | `(record properties)` | `—` | `Modules/Treasury/Queries/TreasuryQueries.cs` |
| `GetTreasuryAccountsQuery` | `(string? SearchTerm = null, bool ActiveOnly = false)` | `—` | `Modules/Treasury/Queries/TreasuryQueries.cs` |
| `GetTreasuryLedgerQuery` | `( Guid? ResourceId = null, DateTimeOffset? From = null, DateTimeOffset? To = null, string? SearchTerm = null, int PageNumber = 1, int PageSize = 25)` | `—` | `Modules/Treasury/Queries/TreasuryQueries.cs` |
| `GetTreasuryEntryDetailsQuery` | `(Guid EntryId)` | `—` | `Modules/Treasury/Queries/TreasuryQueries.cs` |
| `GetTreasuryTransferHistoryQuery` | `(int PageNumber = 1, int PageSize = 25)` | `—` | `Modules/Treasury/Queries/TreasuryQueries.cs` |
| `GetTreasuryReceiptsPaymentsQuery` | `( TreasuryEntryKind? Kind = null, Guid? ResourceId = null, Guid? PartyId = null, DateTimeOffset? From = null, DateTimeOffset? To = null, int PageNumber = 1, int PageSize = 25)` | `—` | `Modules/Treasury/Queries/TreasuryQueries.cs` |
| `GetTreasuryPartiesQuery` | `(record properties)` | `—` | `Modules/Treasury/Queries/TreasuryQueries.cs` |

---

## ۲. فرمان‌های تغییر وضعیت (`Commands`) (50 مورد)

| نام قرارداد | فیلدها / امضا | ارث‌بری / خروجی | فایل منبع |
|---|---|---|---|
| `SaveCustomerFormulaCommand` | `( Guid? FormulaId, string Title, Guid? CustomerPartyId, string? CustomerName, string? CustomerPhone, decimal DefaultBottleGrams, decimal DefaultConcentrationPercent, IReadOnlyList<FormulaPartInputDto> Parts, string? SellerNote = null)` | `—` | `Modules/AiFragrance/Commands/AiFragranceCommands.cs` |
| `RecordFormulaRefillCommand` | `( Guid FormulaId, decimal BottleGrams, decimal ConcentrationPercent)` | `—` | `Modules/AiFragrance/Commands/AiFragranceCommands.cs` |
| `SaveWorkshopSettingsCommand` | `( WorkshopSettingsInputDto Input)` | `—` | `Modules/AiFragrance/Commands/AiFragranceCommands.cs` |
| `ResetWorkshopSettingsCommand` | `()` | `—` | `Modules/AiFragrance/Commands/AiFragranceCommands.cs` |
| `SetCatalogItemActiveCommand` | `(Guid ProductId, bool IsActive)` | `—` | `Modules/Catalog/Commands/CatalogItemCommands.cs` |
| `SetGroupCatalogItemsActiveCommand` | `(ImmutableArray<CatalogItemActiveInputDto> Lines)` | `—` | `Modules/Catalog/Commands/CatalogItemCommands.cs` |
| `SetReplacementPriceCommand` | `(Guid ProductId, decimal PriceRials)` | `—` | `Modules/Catalog/Commands/SetReplacementPriceCommand.cs` |
| `SavePurchaseDraftCommand` | `( Guid? DraftId, string InvoiceNumber, DateOnly InvoiceDate, Guid? SupplierPartyId, IReadOnlyList<PurchaseLineInputDto> Lines)` | `—` | `Modules/Commerce/Commands/PurchaseAndReturnCommands.cs` |
| `QuickCreateSupplierCommand` | `( string FullName, string PhoneNumber)` | `—` | `Modules/Commerce/Commands/PurchaseAndReturnCommands.cs` |
| `QuickCreateCatalogItemForPurchaseCommand` | `( CatalogItemKind CategoryKind, string Name, string BrandName, string? QualityGrade, decimal InitialQuantity, decimal UnitPurchasePriceRials, decimal? OptionalReplacementPriceRials, string? Barcode = null, decimal? VolumeMl = null, PerfumeEdition? Edition = null)` | `—` | `Modules/Commerce/Commands/PurchaseAndReturnCommands.cs` |
| `FinalizePurchaseInvoiceCommand` | `( string InvoiceNumber, DateOnly InvoiceDate, Guid SupplierPartyId, IReadOnlyList<PurchaseLineInputDto> Lines, IReadOnlyList<PurchasePaymentLineDto> Payments, bool AllowAdvancePrepayment = false)` | `—` | `Modules/Commerce/Commands/PurchaseAndReturnCommands.cs` |
| `RecordPartialReturnCommand` | `( Guid SourceInvoiceId, IReadOnlyList<ReturnLineInputDto> Lines, ReturnSettlementMode SettlementMode, decimal CashOrBankRefundedRials, Guid? RefundTreasuryResourceId = null)` | `—` | `Modules/Commerce/Commands/PurchaseAndReturnCommands.cs` |
| `RecordFullReturnCommand` | `( Guid SourceInvoiceId, IReadOnlyList<ReturnLineInputDto> Lines, ReturnSettlementMode SettlementMode, decimal CashOrBankRefundedRials, Guid? RefundTreasuryResourceId = null)` | `—` | `Modules/Commerce/Commands/PurchaseAndReturnCommands.cs` |
| `QuickCreateCustomerCommand` | `( string FullName, string? PhoneNumber = null)` | `—` | `Modules/Commerce/Commands/SalesCommands.cs` |
| `SaveSalesDraftCommand` | `( Guid? DraftId, string InvoiceNumber, DateOnly InvoiceDate, Guid CustomerPartyId, IReadOnlyList<SalesInvoiceLineInputDto> Lines, Guid? TaxRateId = null, decimal? DiscountFixedRials = null, decimal? DiscountPercent = null)` | `—` | `Modules/Commerce/Commands/SalesCommands.cs` |
| `FinalizeSalesInvoiceCommand` | `( Guid OperationId, string InvoiceNumber, DateOnly InvoiceDate, Guid CustomerPartyId, IReadOnlyList<SalesInvoiceLineInputDto> Lines, Guid TaxRateId, decimal? DiscountFixedRials, decimal? DiscountPercent, IReadOnlyList<SalesPaymentAllocationInputDto> Payments)` | `—` | `Modules/Commerce/Commands/SalesCommands.cs` |
| `SaveInitialStockCardCommand` | `(Guid BatchId, InitialStockCardDto Card)` | `—` | `Modules/Inventory/Commands/InitialStockCommands.cs` |
| `RemoveInitialStockCardCommand` | `(Guid BatchId, Guid CardId)` | `—` | `Modules/Inventory/Commands/InitialStockCommands.cs` |
| `CommitInitialStockBatchCommand` | `(Guid BatchId)` | `—` | `Modules/Inventory/Commands/InitialStockCommands.cs` |
| `SetupWarehousesCommand` | `(Guid OperationId, ImmutableArray<WarehouseInputDto> Warehouses, int GeneralIndex = 0, int PurchaseIndex = 0, bool Skip = false)` | `—` | `Modules/Inventory/Commands/InventoryCommands.cs` |
| `SaveWarehouseCommand` | `(WarehouseInputDto Warehouse, Guid? Id = null, bool? IsActive = null)` | `—` | `Modules/Inventory/Commands/InventoryCommands.cs` |
| `SetWarehouseDefaultsCommand` | `(Guid GeneralId, Guid PurchaseId)` | `—` | `Modules/Inventory/Commands/InventoryCommands.cs` |
| `SaveStockDraftCommand` | `(Guid DocumentId, StockOperation Operation, ImmutableArray<StockLineInputDto> Lines)` | `—` | `Modules/Inventory/Commands/InventoryCommands.cs` |
| `PostStockDocumentCommand` | `(Guid DocumentId)` | `—` | `Modules/Inventory/Commands/InventoryCommands.cs` |
| `SaveTransferReversalDraftCommand` | `(Guid DocumentId, Guid OriginalMovementId, decimal Quantity)` | `—` | `Modules/Inventory/Commands/InventoryCommands.cs` |
| `PostTransferReversalCommand` | `(Guid DocumentId)` | `—` | `Modules/Inventory/Commands/InventoryCommands.cs` |
| `StartCountCommand` | `(Guid DocumentId, Guid WarehouseId)` | `—` | `Modules/Inventory/Commands/InventoryCommands.cs` |
| `SaveCountLineCommand` | `(Guid DocumentId, CountLineInputDto Line, bool Recount = false)` | `—` | `Modules/Inventory/Commands/InventoryCommands.cs` |
| `PostCountCommand` | `(Guid DocumentId)` | `—` | `Modules/Inventory/Commands/InventoryCommands.cs` |
| `FillUncountedPageCommand` | `(Guid DocumentId, ImmutableArray<Guid> ProductIds)` | `—` | `Modules/Inventory/Commands/InventoryCommands.cs` |
| `SaveGroupTransferDraftCommand` | `(Guid DocumentId, Guid SourceId, Guid DestinationId, ImmutableArray<TransferQuantityDto> Lines)` | `—` | `Modules/Inventory/Commands/StockAlertCommands.cs` |
| `SetStockThresholdCommand` | `(Guid ProductId, decimal? CustomQuantity, bool IsEnabled)` | `—` | `Modules/Inventory/Commands/StockAlertCommands.cs` |
| `SetGroupStockThresholdCommand` | `(ImmutableArray<StockThresholdInputDto> Lines)` | `—` | `Modules/Inventory/Commands/StockAlertCommands.cs` |
| `SetCategoryStockThresholdDefaultCommand` | `(Guid CategoryId, StockUnit Unit, decimal Quantity)` | `—` | `Modules/Inventory/Commands/StockAlertCommands.cs` |
| `InitializePlatformCommand` | `(record properties)` | `—` | `Modules/Platform/Commands/PlatformCommands.cs` |
| `SelectFragranceDatabaseCommand` | `(string Path)` | `—` | `Modules/Platform/Commands/PlatformCommands.cs` |
| `CompleteOnboardingCommand` | `(BusinessProfileInputDto Business, WarehouseSetupInputDto Warehouse, TreasurySetupInputDto Treasury, AdminSetupInputDto Administrator, LogoInputDto? Logo = null)` | `—` | `Modules/Platform/Commands/PlatformCommands.cs` |
| `SignInWithPinCommand` | `(string Username, string Pin)` | `—` | `Modules/Platform/Commands/PlatformCommands.cs` |
| `SignOutCommand` | `(record properties)` | `—` | `Modules/Platform/Commands/PlatformCommands.cs` |
| `CompleteFinancialOnboardingCommand` | `(Guid OperationId, FinancialOnboardingInputDto Input)` | `—` | `Modules/Treasury/Commands/FinancialOnboardingCommands.cs` |
| `RegisterOpeningBalanceCommand` | `(Guid ResourceId, TreasuryResourceKind ResourceKind, decimal AmountRials, Guid ReferenceId, DateOnly EntryDate)` | `—` | `Modules/Treasury/Commands/FinancialOnboardingCommands.cs` |
| `SaveCashBoxCommand` | `(CashBoxInputDto Input, Guid? Id = null)` | `—` | `Modules/Treasury/Commands/TreasuryCommands.cs` |
| `SaveBankAccountCommand` | `(BankAccountInputDto Input, Guid? Id = null)` | `—` | `Modules/Treasury/Commands/TreasuryCommands.cs` |
| `SavePosTerminalCommand` | `(TreasuryPosTerminalInputDto Input, Guid? Id = null)` | `—` | `Modules/Treasury/Commands/TreasuryCommands.cs` |
| `SavePaymentGatewayCommand` | `(TreasuryPaymentGatewayInputDto Input, Guid? Id = null)` | `—` | `Modules/Treasury/Commands/TreasuryCommands.cs` |
| `SetTreasuryResourceActiveCommand` | `(Guid ResourceId, TreasuryResourceKind Kind, bool IsActive)` | `—` | `Modules/Treasury/Commands/TreasuryCommands.cs` |
| `CreateTreasuryTransferCommand` | `(CreateTreasuryTransferInputDto Input)` | `—` | `Modules/Treasury/Commands/TreasuryCommands.cs` |
| `CreateTreasuryReceiptCommand` | `(CreateTreasuryReceiptInputDto Input)` | `—` | `Modules/Treasury/Commands/TreasuryCommands.cs` |
| `CreateTreasuryPaymentCommand` | `(CreateTreasuryPaymentInputDto Input)` | `—` | `Modules/Treasury/Commands/TreasuryCommands.cs` |
| `ReverseTreasuryDocumentCommand` | `(Guid OriginalDocumentId, string Reason)` | `—` | `Modules/Treasury/Commands/TreasuryCommands.cs` |

---

## ۳. مدل‌های انتقال داده و خروجی‌ها (`DTOs & Results`) (155 مورد)

| نام قرارداد | فیلدها / امضا | ارث‌بری / خروجی | فایل منبع |
|---|---|---|---|
| `PagedResult<T>` | `( IReadOnlyList<T> Items, int TotalCount, int PageNumber, int PageSize)` | `—` | `Common/Pagination/PagedResult.cs` |
| `PagedResult<TItem, TSummary>` | `( IReadOnlyList<TItem> Items, int TotalCount, int PageNumber, int PageSize, TSummary Summary) : PagedResult<TItem>(Items, TotalCount, PageNumber, PageSize)` | `—` | `Common/Pagination/PagedResult.cs` |
| `PageRequest` | `( int PageNumber = 1, int PageSize = 25, string? SearchTerm = null, string? SortBy = null, bool SortDescending = false)` | `—` | `Common/Pagination/PageRequest.cs` |
| `AiFragranceResult<T>` | `(T? Value, AppError? Error = null)` | `—` | `Modules/AiFragrance/DTOs/AiFragranceDtos.cs` |
| `AtelierDashboardDto` | `( int ReadyEssenceCount, int PerfumesWithImageCount, int SavedFormulasCount, int TotalReferencePerfumesCount = 0, int FormulasWithShortageCount = 0)` | `—` | `Modules/AiFragrance/DTOs/AiFragranceDtos.cs` |
| `WorkshopSettingsDto` | `( decimal DefaultBottleGrams, decimal DefaultConcentrationPercent, int ShareStepPercent, int MaxEssencesInBlend, SearchSpeedMode SearchSpeed, ProposalVarietyMode ProposalVariety, bool IsOfflineDatabaseReady, int ReferencePerfumeCount, int ReferencePerfumesWithImageCount)` | `—` | `Modules/AiFragrance/DTOs/AiFragranceDtos.cs` |
| `WorkshopSettingsInputDto` | `( decimal DefaultBottleGrams, decimal DefaultConcentrationPercent, int ShareStepPercent, int MaxEssencesInBlend, SearchSpeedMode SearchSpeed, ProposalVarietyMode ProposalVariety)` | `—` | `Modules/AiFragrance/DTOs/AiFragranceDtos.cs` |
| `AccordOptionDto` | `( string Slug, string TitleFa)` | `—` | `Modules/AiFragrance/DTOs/AiFragranceDtos.cs` |
| `OccasionOptionDto` | `( Occasion Occasion, string TitleFa, string SubtitleFa)` | `—` | `Modules/AiFragrance/DTOs/AiFragranceDtos.cs` |
| `MoodFamilyOptionDto` | `( string Key, string TitleFa, FragranceFamily? Family, Mood? Mood)` | `—` | `Modules/AiFragrance/DTOs/AiFragranceDtos.cs` |
| `BasePerfumeBannerDto` | `( int PerfumeId, string NameFa, string BrandName, Gender Gender, Season RecommendedSeason, Daypart RecommendedDaypart, IReadOnlyList<Occasion> SuggestedOccasions, IReadOnlyList<FragranceFamily> SuggestedFamilies, IReadOnlyList<Mood> SuggestedMoods)` | `—` | `Modules/AiFragrance/DTOs/AiFragranceDtos.cs` |
| `SmartProposalBootstrapDto` | `( WorkshopSettingsDto Settings, IReadOnlyList<AccordOptionDto> AvailableAccords, BasePerfumeBannerDto? BasePerfume, IReadOnlyList<OccasionOptionDto> AvailableOccasions, IReadOnlyList<MoodFamilyOptionDto> AvailableMoodFamilies)` | `—` | `Modules/AiFragrance/DTOs/AiFragranceDtos.cs` |
| `SmartBlendRequestDto` | `( Gender? Gender, Season? Season, Daypart? Daypart, IReadOnlyList<Occasion> TargetOccasions, IReadOnlyList<FragranceFamily> PreferredFamilies, IReadOnlyList<Mood> TargetMoods, decimal BottleGrams, decimal ConcentrationPercent, IReadOnlyList<string> ExcludedAccordSlugs, int? BasePerfumeId = null, int ProposalCount = 3)` | `—` | `Modules/AiFragrance/DTOs/AiFragranceDtos.cs` |
| `SensoryCharacterDto` | `( int WarmthPercent, int FreshnessPercent, int SweetnessPercent, string LongevityLabelFa, string SillageLabelFa, int LongevityOutOfTen, int SillageOutOfTen, string TemperamentTitleFa)` | `—` | `Modules/AiFragrance/DTOs/AiFragranceDtos.cs` |
| `NotePyramidSummaryDto` | `( IReadOnlyList<string> TopNotesFa, IReadOnlyList<string> HeartNotesFa, IReadOnlyList<string> BaseNotesFa, string FamilyTitleFa)` | `—` | `Modules/AiFragrance/DTOs/AiFragranceDtos.cs` |
| `OccasionChipDto` | `( Occasion Occasion, string TitleFa, int AffinityPercent, string ExplanationFa)` | `—` | `Modules/AiFragrance/DTOs/AiFragranceDtos.cs` |
| `BlendProposalIngredientDto` | `( int EssencePerfumeId, Guid? CatalogItemId, string EssenceTitleFa, string BrandName, int SharePercent, decimal Grams, decimal AvailableGrams, decimal PricePerGramRials, decimal LinePriceRials)` | `—` | `Modules/AiFragrance/DTOs/AiFragranceDtos.cs` |
| `BlendProposalCardDto` | `( int Rank, bool IsHero, string TitleFa, string DistinctionBadgeFa, int HarmonyPercent, string TemperamentSummaryFa, string LongevityLabelFa, string SillageLabelFa, decimal BottleGrams, decimal ConcentrationPercent, decimal TotalEssenceGrams, decimal FixativeGrams, decimal EstimatedPriceRials, SensoryCharacterDto Character, IReadOnlyList<BlendProposalIngredientDto> Ingredients)` | `—` | `Modules/AiFragrance/DTOs/AiFragranceDtos.cs` |
| `SmartBlendSearchResultDto` | `( IReadOnlyList<BlendProposalCardDto> Proposals, string? EmptyReason)` | `—` | `Modules/AiFragrance/DTOs/AiFragranceDtos.cs` |
| `ShopEssenceOptionDto` | `( int EssencePerfumeId, Guid? CatalogItemId, string TitleFa, string BrandName, string DominantAccordFa, decimal AvailableGrams, decimal PricePerGramRials, bool IsInStock)` | `—` | `Modules/AiFragrance/DTOs/AiFragranceDtos.cs` |
| `WorkbenchBootstrapDto` | `( WorkshopSettingsDto Settings, IReadOnlyList<ShopEssenceOptionDto> AvailableEssences)` | `—` | `Modules/AiFragrance/DTOs/AiFragranceDtos.cs` |
| `WorkbenchPartInputDto` | `( int EssencePerfumeId, int SharePercent)` | `—` | `Modules/AiFragrance/DTOs/AiFragranceDtos.cs` |
| `AnalyzeManualBlendRequestDto` | `( IReadOnlyList<WorkbenchPartInputDto> Parts, decimal BottleGrams, decimal ConcentrationPercent)` | `—` | `Modules/AiFragrance/DTOs/AiFragranceDtos.cs` |
| `WorkbenchLineCalculatedDto` | `( int EssencePerfumeId, Guid? CatalogItemId, string EssenceTitleFa, string BrandName, int SharePercent, decimal Grams, decimal AvailableGrams, decimal PricePerGramRials, decimal LinePriceRials, bool HasSufficientStock)` | `—` | `Modules/AiFragrance/DTOs/AiFragranceDtos.cs` |
| `ManualBlendAnalysisDto` | `( bool IsBalanced, int TotalPercent, string? BalanceWarningFa, decimal BottleGrams, decimal ConcentrationPercent, decimal TotalEssenceGrams, decimal FixativeGrams, decimal EstimatedPriceRials, int HarmonyPercent, IReadOnlyList<WorkbenchLineCalculatedDto> Lines, SensoryCharacterDto Character, NotePyramidSummaryDto Notes, IReadOnlyList<OccasionChipDto> BestOccasions)` | `—` | `Modules/AiFragrance/DTOs/AiFragranceDtos.cs` |
| `TagFilterOptionDto` | `( string Slug, string TitleFa)` | `—` | `Modules/AiFragrance/DTOs/AiFragranceDtos.cs` |
| `PerfumeShowcaseFilterOptionsDto` | `( IReadOnlyList<string> Brands, IReadOnlyList<TagFilterOptionDto> Notes, IReadOnlyList<TagFilterOptionDto> Accords)` | `—` | `Modules/AiFragrance/DTOs/AiFragranceDtos.cs` |
| `PerfumeShowcaseCardDto` | `( int PerfumeId, string NameFa, string LatinName, string BrandName, Gender Gender, string GenderTitleFa, int? Year, string TemperamentAndKeyNoteFa, bool HasImage, string? ImageKey, bool IsEssenceInStock, decimal AvailableEssenceGrams, string StockBadgeFa, IReadOnlyList<string> TopAccordTitlesFa)` | `—` | `Modules/AiFragrance/DTOs/AiFragranceDtos.cs` |
| `PerfumeProfileDetailDto` | `( int PerfumeId, string NameFa, string LatinName, string BrandName, Gender Gender, string GenderTitleFa, int? Year, string ShortNarrativeFa, bool HasImage, string? ImageKey, bool IsEssenceInStock, int? DirectShopEssencePerfumeId, decimal AvailableEssenceGrams, string StockStatusBadgeFa, string TemperamentTitleFa, string BestSeasonTitleFa, int LongevityOutOfTen, int SillageOutOfTen, SensoryCharacterDto Character, NotePyramidSummaryDto Notes, IReadOnlyList<OccasionChipDto> TopOccasions, string? UnsuitableOccasionWarningFa, decimal PreviewBottleGrams, decimal PreviewConcentrationPercent, IReadOnlyList<BlendProposalCardDto> SimilarReadyFormulas)` | `—` | `Modules/AiFragrance/DTOs/AiFragranceDtos.cs` |
| `FormulaPartInputDto` | `( int EssencePerfumeId, int SharePercent)` | `—` | `Modules/AiFragrance/DTOs/AiFragranceDtos.cs` |
| `CustomerFormulaPartDto` | `( int EssencePerfumeId, Guid? CatalogItemId, string EssenceTitleFa, int SharePercent, decimal DefaultGrams, decimal AvailableGrams, bool HasSufficientStock)` | `—` | `Modules/AiFragrance/DTOs/AiFragranceDtos.cs` |
| `CustomerFormulaRowDto` | `( Guid FormulaId, string Title, Guid? CustomerPartyId, string CustomerDisplayName, string? CustomerPhone, bool IsPublicShowcase, decimal DefaultBottleGrams, decimal DefaultConcentrationPercent, decimal DefaultEssenceGrams, decimal DefaultFixativeGrams, decimal EstimatedPriceRials, IReadOnlyList<CustomerFormulaPartDto> Parts, string PartsSummaryFa, bool AllInStock, string StockStatusBadgeFa, IReadOnlyList<string> ShortageItems, int RefillCount, DateOnly? LastRefilledOn, DateTimeOffset UpdatedAt, string? SellerNote)` | `—` | `Modules/AiFragrance/DTOs/AiFragranceDtos.cs` |
| `CustomerFormulasSummaryDto` | `( int TotalFormulasCount, int ReadyToRefillCount, int ShortageCount)` | `—` | `Modules/AiFragrance/DTOs/AiFragranceDtos.cs` |
| `RefillIngredientLineDto` | `( int EssencePerfumeId, Guid? CatalogItemId, string EssenceTitleFa, int SharePercent, decimal RequiredGrams, decimal AvailableGrams, decimal PricePerGramRials, decimal LinePriceRials, bool HasSufficientStock)` | `—` | `Modules/AiFragrance/DTOs/AiFragranceDtos.cs` |
| `FormulaRefillPreviewDto` | `( Guid FormulaId, string FormulaTitle, IReadOnlyList<RefillIngredientLineDto> Lines, decimal TotalEssenceGrams, decimal FixativeGrams, decimal TotalBottleGrams, decimal ConcentrationPercent, decimal EstimatedPriceRials, bool AllInStock, IReadOnlyList<string> ShortageItems)` | `—` | `Modules/AiFragrance/DTOs/AiFragranceDtos.cs` |
| `CatalogItemActiveInputDto` | `(Guid ProductId, bool IsActive)` | `—` | `Modules/Catalog/DTOs/CatalogDtos.cs` |
| `ReferenceFragranceDto` | `(long Id, string Name, string Brand, string? ImageKey)` | `—` | `Modules/Catalog/DTOs/CatalogDtos.cs` |
| `ReferenceFragranceDetailsDto` | `(ReferenceFragranceDto Summary, FragranceSource Source, FragranceDetails Details, ImmutableArray<FragranceNote> Notes, ImmutableArray<FragranceAccord> Accords, ImmutableArray<SimilarFragrance> Similar)` | `—` | `Modules/Catalog/DTOs/CatalogDtos.cs` |
| `CatalogItemDto` | `(Guid Id, string Code, string Name, string? Brand, Guid CategoryId, string Category, CatalogUnit Unit, decimal ReplacementPriceRials, bool IsActive, Guid? ProfileId, string? ImageKey)` | `—` | `Modules/Catalog/DTOs/CatalogDtos.cs` |
| `CatalogCategoryDto` | `(Guid Id, string Name, Guid? ParentId)` | `—` | `Modules/Catalog/DTOs/CatalogDtos.cs` |
| `CatalogProfileInputDto` | `(long? ReferenceId, string Name, string Brand, string? Model = null)` | `—` | `Modules/Catalog/DTOs/CatalogDtos.cs` |
| `CatalogVariantInputDto` | `(Guid Id, string Title, Guid CategoryId, CatalogItemKind Kind, decimal? VolumeMl = null, PerfumeEdition? Edition = null, string? Quality = null, string? Scent = null, string? PackageType = null, string? FixativeType = null, string? Barcode = null)` | `—` | `Modules/Catalog/DTOs/CatalogDtos.cs` |
| `PurchaseWarehouseOptionDto` | `( Guid WarehouseId, string Code, string Name, bool IsDefaultPurchase)` | `—` | `Modules/Commerce/DTOs/PurchaseAndReturnDtos.cs` |
| `PurchaseTreasuryAccountOptionDto` | `( Guid ResourceId, TreasuryResourceKind Kind, string Title, decimal BalanceRials, bool IsDefault)` | `—` | `Modules/Commerce/DTOs/PurchaseAndReturnDtos.cs` |
| `PurchaseBootstrapDto` | `( string SuggestedInvoiceNumber, DateOnly InvoiceDate, Guid? DefaultPurchaseWarehouseId, IReadOnlyList<PurchaseWarehouseOptionDto> Warehouses, IReadOnlyList<PurchaseTreasuryAccountOptionDto> TreasuryAccounts)` | `—` | `Modules/Commerce/DTOs/PurchaseAndReturnDtos.cs` |
| `PurchaseCatalogItemDto` | `( Guid CatalogItemId, string Title, string BrandName, CatalogItemKind CategoryKind, string UnitTitle, string? QualityGrade, decimal CurrentStockQuantity, decimal ReplacementPriceRials, bool IsActive)` | `—` | `Modules/Commerce/DTOs/PurchaseAndReturnDtos.cs` |
| `PurchaseSupplierCardDto` | `( Guid PartyId, string FullName, string? PhoneNumber, decimal PreviousDebtRials)` | `—` | `Modules/Commerce/DTOs/PurchaseAndReturnDtos.cs` |
| `PurchaseLineInputDto` | `( Guid CatalogItemId, string Title, string UnitTitle, string? QualityGrade, decimal Quantity, decimal UnitPurchasePriceRials, decimal? OptionalReplacementPriceRials, Guid? DestinationWarehouseId)` | `—` | `Modules/Commerce/DTOs/PurchaseAndReturnDtos.cs` |
| `PurchasePaymentLineDto` | `( PurchasePaymentMethodKind Kind, Guid? ResourceId, decimal AmountRials, string? ChequeNumber = null, DateOnly? ChequeDueDate = null)` | `—` | `Modules/Commerce/DTOs/PurchaseAndReturnDtos.cs` |
| `PurchaseDraftDto` | `( Guid DraftId, string InvoiceNumber, DateOnly InvoiceDate, Guid? SupplierPartyId, string? SupplierName, IReadOnlyList<PurchaseLineInputDto> Lines, DateTimeOffset SavedAt)` | `—` | `Modules/Commerce/DTOs/PurchaseAndReturnDtos.cs` |
| `PurchaseInvoiceSummaryDto` | `( decimal TotalPayableRials, decimal CashOrBankPaidRials, decimal PayableChequeRials, decimal CreditRemainingRials, decimal ExcessDebtPaymentRials, decimal NewSupplierDebtRials)` | `—` | `Modules/Commerce/DTOs/PurchaseAndReturnDtos.cs` |
| `FinalizedPurchaseDto` | `( Guid InvoiceId, string InvoiceNumber, string SupplierName, PurchaseInvoiceSummaryDto Summary, IReadOnlyList<Guid> InventoryMovementIds, IReadOnlyList<Guid> TreasuryEntryIds, Guid JournalEntryId, DateTimeOffset ConfirmedAt)` | `—` | `Modules/Commerce/DTOs/PurchaseAndReturnDtos.cs` |
| `ReturnSourceLineDto` | `( Guid SourceLineId, Guid CatalogItemId, string ItemTitle, string UnitTitle, decimal OriginalQuantity, decimal PreviouslyReturnedQuantity, decimal RemainingReturnableQuantity, decimal UnitPriceRials, decimal LineTotalRials, bool IsFragranceBlend)` | `—` | `Modules/Commerce/DTOs/PurchaseAndReturnDtos.cs` |
| `ReturnInvoiceDetailDto` | `( Guid InvoiceId, string InvoiceNumber, InvoiceKind Kind, InvoiceStatus Status, Guid PartyId, string PartyName, bool IsWalkIn, DateOnly InvoiceDate, decimal SubtotalRials, decimal DiscountAmountRials, decimal TaxAmountRials, decimal TotalPayableRials, bool HasUnclearedCheque, IReadOnlyList<ReturnSourceLineDto> Lines)` | `—` | `Modules/Commerce/DTOs/PurchaseAndReturnDtos.cs` |
| `ReturnLineInputDto` | `( Guid SourceLineId, decimal ReturnedQuantity, ReturnLineDisposition Disposition, bool IsFragranceBlend = false)` | `—` | `Modules/Commerce/DTOs/PurchaseAndReturnDtos.cs` |
| `InvoiceReturnResultDto` | `( Guid ReturnDocumentId, Guid SourceInvoiceId, ReturnScope Scope, decimal TotalNetRefundRials, decimal CashOrBankRefundedRials, decimal BalanceAdjustmentRials, ReturnSettlementMode SettlementMode, IReadOnlyList<Guid> InventoryMovementIds, IReadOnlyList<Guid> TreasuryEntryIds, Guid JournalEntryId, DateTimeOffset ReturnedOn)` | `—` | `Modules/Commerce/DTOs/PurchaseAndReturnDtos.cs` |
| `SalesResult<T>` | `(T? Value, AppError? Error = null)` | `—` | `Modules/Commerce/DTOs/SalesDtos.cs` |
| `TaxRateOptionDto` | `(Guid Id, string Title, decimal Percentage, bool IsDefault)` | `—` | `Modules/Commerce/DTOs/SalesDtos.cs` |
| `SalesPaymentChannelDto` | `( SalesPaymentMethodKind Kind, string Title, Guid? DefaultResourceId, string? ResourceTitle, bool IsEnabled, string? DisabledReason)` | `—` | `Modules/Commerce/DTOs/SalesDtos.cs` |
| `SalesCustomerCardDto` | `( Guid PartyId, string FullName, string? PhoneNumber, decimal AccountBalanceRials, bool IsWalkIn)` | `—` | `Modules/Commerce/DTOs/SalesDtos.cs` |
| `SalesBootstrapDto` | `( string NextInvoiceNumber, DateOnly Today, Guid DefaultSaleWarehouseId, string DefaultSaleWarehouseName, decimal DefaultProfitMarginPercent, IReadOnlyList<TaxRateOptionDto> TaxRates, IReadOnlyList<SalesPaymentChannelDto> PaymentChannels, SalesCustomerCardDto WalkInCustomer)` | `—` | `Modules/Commerce/DTOs/SalesDtos.cs` |
| `SalesEssenceQualityDto` | `( Guid CatalogItemId, string Quality, decimal AvailableGrams, decimal ReplacementPriceRials, decimal SalePricePerGramRials)` | `—` | `Modules/Commerce/DTOs/SalesDtos.cs` |
| `SalesCatalogCardDto` | `( Guid PrimaryCatalogItemId, long? ProfileId, string Title, string Brand, string FragranceFamily, SalesCatalogGroup Group, string? ImageKey, bool HasImage, decimal MinPriceRials, decimal TotalAvailableQuantity, IReadOnlyList<SalesEssenceQualityDto> Qualities, decimal? VolumeMl)` | `—` | `Modules/Commerce/DTOs/SalesDtos.cs` |
| `SalesBottleOptionDto` | `( Guid CatalogItemId, string Title, decimal VolumeMl, decimal ReplacementPriceRials, decimal AvailableCount)` | `—` | `Modules/Commerce/DTOs/SalesDtos.cs` |
| `SalesConcentrationPriceDto` | `( string Id, string Title, decimal Percentage, decimal RequiredEssenceGrams, decimal RequiredFixativeMl, decimal UnitPriceRials, bool IsAvailable, string? UnavailableReason)` | `—` | `Modules/Commerce/DTOs/SalesDtos.cs` |
| `SalesPerfumePreviewDto` | `( Guid EssenceItemId, Guid BottleItemId, string EssenceTitle, string Quality, decimal BottleVolumeMl, IReadOnlyList<SalesConcentrationPriceDto> Concentrations)` | `—` | `Modules/Commerce/DTOs/SalesDtos.cs` |
| `CustomBlendIngredientInputDto` | `( Guid CatalogItemId, string Quality, decimal Grams)` | `—` | `Modules/Commerce/DTOs/SalesDtos.cs` |
| `CustomBlendIngredientPreviewDto` | `( Guid CatalogItemId, string Title, string Quality, decimal Grams, decimal AvailableGrams, decimal UnitSalePriceRials, decimal LineSalePriceRials, bool HasSufficientStock)` | `—` | `Modules/Commerce/DTOs/SalesDtos.cs` |
| `CustomBlendPreviewDto` | `( Guid BottleItemId, string BottleTitle, decimal BottleVolumeMl, decimal TotalEssenceGrams, decimal FixativeMl, decimal UnitPriceRials, bool IsAvailable, IReadOnlyList<string> Warnings, IReadOnlyList<CustomBlendIngredientPreviewDto> Ingredients)` | `—` | `Modules/Commerce/DTOs/SalesDtos.cs` |
| `AiFormulaIngredientDto` | `( Guid CatalogItemId, string EssenceTitle, string Quality, decimal WeightPercent, decimal SuggestedGrams, decimal AvailableGrams, bool HasSufficientStock)` | `—` | `Modules/Commerce/DTOs/SalesDtos.cs` |
| `AiFormulaDto` | `( Guid Id, string Title, string Description, IReadOnlyList<AiFormulaIngredientDto> Ingredients, bool IsAvailable)` | `—` | `Modules/Commerce/DTOs/SalesDtos.cs` |
| `SalesInvoiceLineInputDto` | `( Guid CatalogItemId, string Title, string UnitTitle, decimal Quantity, decimal UnitPriceRials, SalesLineKind Kind, Guid? BottleCatalogItemId = null, decimal BottleCount = 0m, Guid? FixativeCatalogItemId = null, decimal FixativeMl = 0m, IReadOnlyList<CustomBlendIngredientInputDto>? BlendIngredients = null)` | `—` | `Modules/Commerce/DTOs/SalesDtos.cs` |
| `SalesPaymentAllocationInputDto` | `( SalesPaymentMethodKind Kind, Guid? ResourceId, decimal AmountRials)` | `—` | `Modules/Commerce/DTOs/SalesDtos.cs` |
| `SalesInvoiceSummaryDto` | `( decimal SubtotalRials, decimal TaxPercentage, decimal TaxAmountRials, decimal DiscountAmountRials, decimal TotalPayableRials, decimal PaidRials, decimal CreditRials)` | `—` | `Modules/Commerce/DTOs/SalesDtos.cs` |
| `FinalizedSaleDto` | `( Guid InvoiceId, string InvoiceNumber, string CustomerName, SalesInvoiceSummaryDto Summary, ImmutableArray<Guid> InventoryMovementIds, ImmutableArray<Guid> TreasuryEntryIds, Guid AccountingJournalId, DateTimeOffset ConfirmedAt)` | `—` | `Modules/Commerce/DTOs/SalesDtos.cs` |
| `SalesDraftDto` | `( Guid DraftId, string InvoiceNumber, DateOnly InvoiceDate, Guid CustomerPartyId, string CustomerName, ImmutableArray<SalesInvoiceLineInputDto> Lines, Guid? TaxRateId, decimal? DiscountFixedRials, decimal? DiscountPercent, DateTimeOffset SavedAt)` | `—` | `Modules/Commerce/DTOs/SalesDtos.cs` |
| `TransactionHistoryRowDto` | `( InvoiceId InvoiceId, PartyId PersonId, string PersonNameSnapshot, InvoiceKind Kind, DateOnly TransactionDate, decimal TotalRials, InvoiceStatus Status)` | `—` | `Modules/Commerce/DTOs/TransactionHistoryRowDto.cs` |
| `TransactionPersonCardDto` | `( PartyId PersonId, string DisplayName, bool HasSales, bool HasPurchases, bool IsWalkIn)` | `—` | `Modules/Commerce/DTOs/TransactionPersonCardDto.cs` |
| `TransactionHistoryReadModel` | `( InvoiceId InvoiceId, PartyId PersonId, string PersonNameSnapshot, InvoiceKind Kind, DateOnly TransactionDate, decimal TotalRials, InvoiceStatus Status, bool IsWalkIn = false)` | `—` | `Modules/Commerce/Ports/ITransactionHistoryReadRepository.cs` |
| `OpeningAllocationDto` | `(Guid WarehouseId, decimal Quantity)` | `—` | `Modules/Inventory/DTOs/InitialStockDtos.cs` |
| `InitialStockVariantDto` | `(CatalogVariantInputDto Item, decimal? PurchasePriceRials, decimal? ReplacementPriceRials, ImmutableArray<OpeningAllocationDto> Allocations)` | `—` | `Modules/Inventory/DTOs/InitialStockDtos.cs` |
| `InitialStockCardDto` | `(Guid Id, CatalogProfileInputDto Profile, ImmutableArray<InitialStockVariantDto> Variants)` | `—` | `Modules/Inventory/DTOs/InitialStockDtos.cs` |
| `InitialStockDraftDto` | `(Guid BatchId, ImmutableArray<InitialStockCardDto> Cards, int SchemaVersion = 1)` | `—` | `Modules/Inventory/DTOs/InitialStockDtos.cs` |
| `InitialStockItemResult` | `(Guid CardId, Guid VariantId, Guid ItemId, bool AlreadyExists, ImmutableArray<Guid> MovementIds)` | `—` | `Modules/Inventory/DTOs/InitialStockDtos.cs` |
| `InitialStockBatchResult` | `(Guid BatchId, ImmutableArray<InitialStockItemResult> Items, AppError? Error = null, Guid? CardId = null, Guid? VariantId = null, Guid? WarehouseId = null)` | `—` | `Modules/Inventory/DTOs/InitialStockDtos.cs` |
| `StoreInventoryProductDto` | `(CatalogItemDto Item, decimal Quantity, decimal? AverageUnitCostRials)` | `—` | `Modules/Inventory/DTOs/InitialStockDtos.cs` |
| `InitialStockDuplicateDto` | `(Guid VariantId, Guid ExistingItemId, bool IsActive)` | `—` | `Modules/Inventory/DTOs/InitialStockDtos.cs` |
| `InventoryResult<T>` | `(T? Value, AppError? Error = null, int? Line = null)` | `—` | `Modules/Inventory/DTOs/InventoryDtos.cs` |
| `WarehouseInputDto` | `(string Name, string? Description = null, string? Code = null)` | `—` | `Modules/Inventory/DTOs/InventoryDtos.cs` |
| `WarehouseDto` | `(Guid Id, string Code, string Name, string? Description, bool IsDefault, bool IsActive = true)` | `—` | `Modules/Inventory/DTOs/InventoryDtos.cs` |
| `WarehouseDefaultsDto` | `(Guid? GeneralId, Guid? PurchaseId)` | `—` | `Modules/Inventory/DTOs/InventoryDtos.cs` |
| `StockLineInputDto` | `(Guid ProductId, decimal Quantity, Guid? WarehouseId = null, Guid? DestinationId = null, decimal? UnitCostTomans = null, StockLossReason? LossReason = null, string? Description = null, Guid? OriginalMovementId = null)` | `—` | `Modules/Inventory/DTOs/InventoryDtos.cs` |
| `StockDocumentDto` | `(Guid Id, StockOperation Operation, ImmutableArray<StockLineInputDto> Lines, ImmutableArray<Guid> MovementIds, DateTimeOffset? PostedAt, bool IsTransferReversal = false)` | `—` | `Modules/Inventory/DTOs/InventoryDtos.cs` |
| `CountLineInputDto` | `(Guid ProductId, decimal Quantity, string? ShortageReason = null, decimal? SurplusUnitCostTomans = null, long? CountedThrough = null)` | `—` | `Modules/Inventory/DTOs/InventoryDtos.cs` |
| `CountLineDto` | `(CountLineInputDto Input, long CountedThrough, Guid? MovementId = null)` | `—` | `Modules/Inventory/DTOs/InventoryDtos.cs` |
| `CountDocumentDto` | `(Guid Id, Guid WarehouseId, ImmutableArray<CountLineDto> Lines, DateTimeOffset? PostedAt)` | `—` | `Modules/Inventory/DTOs/InventoryDtos.cs` |
| `CountReviewRowDto` | `(Guid ProductId, string Name, StockUnit Unit, decimal Recorded, decimal? Counted, decimal? Effective, decimal? Difference, bool RequiresReason, bool RequiresCost, bool RequiresReview, long CurrentCursor)` | `—` | `Modules/Inventory/DTOs/InventoryDtos.cs` |
| `CountSummaryDto` | `(int Total, int Counted, int Uncounted, int Shortage, int Surplus, int Equal)` | `—` | `Modules/Inventory/DTOs/InventoryDtos.cs` |
| `InventoryBalanceDto` | `(Guid ProductId, string Name, StockUnit Unit, decimal Quantity, decimal? AverageUnitCostTomans, Guid? WarehouseId)` | `—` | `Modules/Inventory/DTOs/InventoryDtos.cs` |
| `MovementDto` | `(Guid Id, Guid ProductId, StockMovementKind Kind, Guid? WarehouseSourceId, Guid? WarehouseDestinationId, decimal Quantity, decimal? UnitCostTomans, DateTimeOffset PostedAt, Guid? ReversesMovementId, StockReversalStatus ReversalStatus, StockLossReason? LossReason, string? Description, decimal BalanceAfter = 0, decimal RemainingTransferReversalQuantity = 0)` | `—` | `Modules/Inventory/DTOs/InventoryDtos.cs` |
| `ReplacementReportDto` | `(int ProductTypes, IReadOnlyDictionary<StockUnit, decimal> AmountsByUnit, decimal PricedValueTomans, IReadOnlyList<Guid> UnpricedProducts)` | `—` | `Modules/Inventory/DTOs/InventoryDtos.cs` |
| `ReplacementWarehouseDto` | `( Guid WarehouseId, string WarehouseName, decimal CountedQuantity, decimal EssenceMilliliters, decimal ReplacementValueTomans, decimal EstimatedSaleValueTomans, int UnpricedProductCount)` | `—` | `Modules/Inventory/DTOs/ReplacementDashboardDtos.cs` |
| `ReplacementDashboardDto` | `( int ProductTypes, decimal CountedQuantity, decimal LiquidMilliliters, decimal ReplacementValueTomans, int UnpricedProductCount, IReadOnlyList<ReplacementWarehouseDto> Warehouses)` | `—` | `Modules/Inventory/DTOs/ReplacementDashboardDtos.cs` |
| `StockThresholdSettingsDto` | `(decimal? CustomQuantity, bool IsEnabled)` | `—` | `Modules/Inventory/DTOs/StockAlertDtos.cs` |
| `StockThresholdDto` | `(Guid ProductId, StockUnit Unit, decimal? CustomQuantity, decimal? DefaultQuantity, decimal? EffectiveQuantity, ThresholdSource Source, bool IsEnabled, bool IsProductActive, decimal TotalQuantity, bool IsLowStock)` | `—` | `Modules/Inventory/DTOs/StockAlertDtos.cs` |
| `InventoryAlertSummaryDto` | `(int LowStockCount, int OutOfStockCount)` | `—` | `Modules/Inventory/DTOs/StockAlertDtos.cs` |
| `InventoryAlertWarehouseBalanceDto` | `(Guid WarehouseId, string WarehouseName, decimal Quantity)` | `—` | `Modules/Inventory/DTOs/StockAlertDtos.cs` |
| `InventoryAlertProductDto` | `(CatalogItemDto Item, string Group, string CategoryPath, CatalogItemKind Kind, decimal? VolumeMl, PerfumeEdition? Edition, string? Quality, string? Scent, string? PackageType, string? FixativeType, string? Model, decimal TotalQuantity, decimal? EffectiveThreshold, InventoryAlertKind AlertKind, ImmutableArray<InventoryAlertWarehouseBalanceDto> WarehouseBalances)` | `—` | `Modules/Inventory/DTOs/StockAlertDtos.cs` |
| `TransferQuantityDto` | `(Guid ProductId, decimal Quantity)` | `—` | `Modules/Inventory/DTOs/StockAlertDtos.cs` |
| `StockThresholdInputDto` | `(Guid ProductId, decimal? CustomQuantity, bool IsEnabled)` | `—` | `Modules/Inventory/DTOs/StockAlertDtos.cs` |
| `CategoryStockThresholdDefaultDto` | `(Guid CategoryId, StockUnit Unit, decimal Quantity)` | `—` | `Modules/Inventory/DTOs/StockAlertDtos.cs` |
| `InventoryItemDto` | `(Guid Id, string Name, StockUnit Unit, decimal? ReplacementPriceTomans, bool IsActive = true, bool IsFragranceEssence = false)` | `—` | `Modules/Inventory/Ports/InventoryPorts.cs` |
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
| `TreasuryResourceDto` | `( Guid Id, TreasuryResourceKind Kind, string Title, string? BankName, string? CardNumber, string? AccountNumber, string? Iban, decimal BalanceRials, Guid LedgerAccountId, bool IsActive, bool IsDefault, Guid? BankAccountId)` | `—` | `Modules/Treasury/DTOs/TreasuryDtos.cs` |
| `TreasuryDashboardDto` | `( decimal TotalBalanceRials, ImmutableArray<TreasuryResourceDto> Resources, ImmutableArray<TreasuryLedgerRowDto> RecentEntries)` | `—` | `Modules/Treasury/DTOs/TreasuryDtos.cs` |
| `TreasuryLedgerRowDto` | `( Guid Id, TreasuryEntryKind Kind, Guid? SourceResourceId, Guid? TargetResourceId, Guid PartyId, decimal AmountRials, DateTimeOffset OccurredOnUtc, decimal? BalanceAfterSourceRials, decimal? BalanceAfterTargetRials, Guid? JournalEntryId, bool IsReversal, Guid? OriginalEntryId, string Description, string? SourceResourceTitle = null, string? TargetResourceTitle = null, string? PartyName = null)` | `—` | `Modules/Treasury/DTOs/TreasuryDtos.cs` |
| `TreasuryEntryDetailsDto` | `( TreasuryLedgerRowDto Entry, TreasuryResourceDto? Source, TreasuryResourceDto? Target)` | `—` | `Modules/Treasury/DTOs/TreasuryDtos.cs` |
| `TreasuryTransferRowDto` | `( Guid Id, Guid SourceResourceId, Guid TargetResourceId, decimal AmountRials, Guid PartyId, DateTimeOffset OccurredOnUtc, Guid? JournalEntryId, string SourceResourceTitle = "", string TargetResourceTitle = "", string PartyName = "")` | `—` | `Modules/Treasury/DTOs/TreasuryDtos.cs` |
| `TreasuryReceiptPaymentRowDto` | `( Guid Id, TreasuryEntryKind Kind, Guid ResourceId, Guid PartyId, decimal AmountRials, Guid? ReferenceDocumentId, DateTimeOffset OccurredOnUtc, Guid? JournalEntryId, string ResourceTitle = "", string PartyName = "")` | `—` | `Modules/Treasury/DTOs/TreasuryDtos.cs` |
| `TreasuryPartyDto` | `(Guid Id, string Name)` | `—` | `Modules/Treasury/DTOs/TreasuryDtos.cs` |
| `TreasuryPosTerminalInputDto` | `(string Title, string TerminalNumber, Guid BankAccountId, bool IsDefault = false)` | `—` | `Modules/Treasury/DTOs/TreasuryDtos.cs` |
| `TreasuryPaymentGatewayInputDto` | `(string Title, string GatewayCode, Guid BankAccountId)` | `—` | `Modules/Treasury/DTOs/TreasuryDtos.cs` |
| `CreateTreasuryTransferInputDto` | `( Guid SourceResourceId, Guid TargetResourceId, decimal AmountRials, Guid PartyId, string Description = "")` | `—` | `Modules/Treasury/DTOs/TreasuryDtos.cs` |
| `CreateTreasuryReceiptInputDto` | `( Guid ResourceId, Guid PartyId, decimal AmountRials, Guid? ReferenceDocumentId = null, string Description = "")` | `—` | `Modules/Treasury/DTOs/TreasuryDtos.cs` |
| `CreateTreasuryPaymentInputDto` | `( Guid ResourceId, Guid PartyId, decimal AmountRials, Guid? ReferenceDocumentId = null, string Description = "")` | `—` | `Modules/Treasury/DTOs/TreasuryDtos.cs` |
| `TreasuryResult<T>` | `(T? Value, ImmutableArray<Common.AppError> Errors)` | `—` | `Modules/Treasury/DTOs/TreasuryDtos.cs` |
| `TreasuryPostingRequest` | `( Guid OperationId, TreasuryEntryKind Kind, decimal AmountRials, Guid? SourceResourceId, Guid? TargetResourceId, Guid PartyId, Guid? ReferenceDocumentId, DateTimeOffset OccurredOnUtc, string Description)` | `—` | `Modules/Treasury/Ports/TreasuryPorts.cs` |

---

## ۴. شمارش‌ها (`Enums`) (16 مورد)

| نام قرارداد | فیلدها / امضا | ارث‌بری / خروجی | فایل منبع |
|---|---|---|---|
| `SearchSpeedMode` | `Fast \| Balanced \| Deep` | `enum` | `Modules/AiFragrance/DTOs/AiFragranceEnums.cs` |
| `ProposalVarietyMode` | `Close \| BalancedVariety \| Distinct` | `enum` | `Modules/AiFragrance/DTOs/AiFragranceEnums.cs` |
| `FormulaStockFilter` | `All \| ReadyToRefill \| HasShortage` | `enum` | `Modules/AiFragrance/DTOs/AiFragranceEnums.cs` |
| `PurchasePaymentMethodKind` | `Pos \| Cash \| CardToCard \| BankTransfer \| PayableCheque` | `enum` | `Modules/Commerce/DTOs/PurchaseAndReturnDtos.cs` |
| `SalesCatalogGroup` | `Essence \| Cologne \| StandardItem \| Bottle \| Fixative` | `enum` | `Modules/Commerce/DTOs/SalesDtos.cs` |
| `SalesPaymentMethodKind` | `Pos \| Cash \| CardToCard \| Cheque \| Transfer` | `enum` | `Modules/Commerce/DTOs/SalesDtos.cs` |
| `SalesLineKind` | `PerfumeSingle \| PerfumeCustomBlend \| Cologne \| StandardItem \| BottleAndSupply` | `enum` | `Modules/Commerce/DTOs/SalesDtos.cs` |
| `StockOperation` | `Opening \| Purchase \| Sale \| Transfer \| Loss \| Reverse` | `enum` | `Modules/Inventory/DTOs/InventoryDtos.cs` |
| `InventoryAlertKind` | `LowStock \| OutOfStock` | `enum` | `Modules/Inventory/DTOs/StockAlertDtos.cs` |
| `ThresholdSource` | `None \| Unit \| Category \| Custom` | `enum` | `Modules/Inventory/DTOs/StockAlertDtos.cs` |
| `StartupDestination` | `SelectFragranceDatabase \| Onboarding \| SignIn` | `enum` | `Modules/Platform/DTOs/PlatformDtos.cs` |
| `OnboardingStep` | `BusinessProfile \| Warehouse \| Treasury \| Administrator \| Finalize \| Complete` | `enum` | `Modules/Platform/DTOs/PlatformDtos.cs` |
| `AccountingSetupStatus` | `NotPrepared \| SampleOnly` | `enum` | `Modules/Platform/DTOs/PlatformDtos.cs` |
| `DependencyHealth` | `NotChecked \| Available \| Missing \| Unavailable` | `enum` | `Modules/Platform/DTOs/PlatformDtos.cs` |
| `TreasuryResourceKind` | `CashBox \| BankAccount \| PosTerminal \| PaymentGateway` | `enum` | `Modules/Treasury/DTOs/FinancialOnboardingDtos.cs` |
| `TreasuryEntryKind` | `Receipt \| Payment \| Transfer \| Reversal` | `enum` | `Modules/Treasury/DTOs/TreasuryDtos.cs` |
