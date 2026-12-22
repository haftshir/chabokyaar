# نقشهٔ پیاده‌سازی فیچر — INV-01: موجودی انبار

## Stage 4 v0.4 — کاردکس، ارزش جایگزینی و هشدار Hub

2026-12-23؛ محدودهٔ مصوب v5.2 و برنامهٔ v0.4؛ وضعیت `IN PROGRESS — AWAITING USER UI REVIEW`. ثبت سه صفحه در `Chabokyaar.UI/Modules/InventoryModule.cs` و ViewModelهای جدید در `Chabokyaar.UI/ViewModels/Inventory/InventoryInsightViewModels.cs`؛ اتصال از طریق InitialStockSession به DI و InMemory مشترک (مراجع Stage 2B پایین).

| مسیر و سناریو | View → ViewModel و عضو | قرارداد و نتیجه |
|---|---|---|
| inventory/ledger، ورود از ردیف موجودی | Views/Inventory/StockLedgerView.xaml → StockLedgerViewModel.LoadAsync؛ InventoryOverviewViewModel.Ledger | GetStoreCatalogItemsQuery، GetWarehousesQuery، GetStockMovementsQuery؛ فیلتر و صفحه، ماندهٔ تاریخی |
| معکوس انتقال | TransferReversalWindow.xaml → TransferReversalViewModel.LoadBalanceAsync/SaveAsync | GetInventoryBalancesQuery، SaveTransferReversalDraftCommand، PostTransferReversalCommand؛ بازخوانی کاردکس پس از موفقیت |
| inventory/replacement | ReplacementReportView.xaml → ReplacementReportViewModel.LoadAsync | GetReplacementReportQuery؛ خلاصه و اقلام فاقد قیمت |
| inventory/alerts | InventoryAlertsView.xaml → InventoryAlertsViewModel.LoadAsync/Ledger | GetInventoryAlertProductsQuery، GetCatalogCategoriesQuery، GetWarehousesQuery؛ ماندهٔ تفکیکی و ورود به کاردکس |
| hub/hub | Views/HubView.xaml → HubViewModel.RefreshProductsAsync/LoadInventoryAlertsAsync/OpenAlerts | GetInventoryAlertSummaryQuery و GetInventoryAlertProductsQuery؛ شمارندهٔ واقعی و فهرست قابل اسکرول |

بیلد UI بدون خطا/هشدار؛ Core 80/80 و Application 28/28. بازبینی دستی UI و تأیید مستقل کاربر باقی است؛ Infrastructure خارج از این برنامه است.

## Stage 2B v0.10 — هشدار مشترک و ماندهٔ تفکیکی، 2026-12-23

محدودهٔ INV-W15 و INV-A23/24؛ مسیرهای جدول نسبت به `Chabokyaar.Application/Modules/Inventory/` هستند.

| سناریو | Query → Handler و DTO | Core و سرویس | Port → Fake و ثبت DI | نتیجه |
|---|---|---|---|---|
| شمارندهٔ نیازمند توجه | `Queries/StockAlertQueries.cs`: GetInventoryAlertSummaryQuery → `Services/StockAlertWorkflows.cs`: HandleAsync؛ `DTOs/StockAlertDtos.cs`: InventoryAlertSummaryDto.NeedsAttentionCount | Alerts، StockThreshold.IsLowStock | `Ports/InventoryPorts.cs`: IInventoryRepository و IInventoryCatalogReader → `Fakes/InMemoryInventoryRepository.cs` و CatalogInventoryReader؛ ثبت موجود در DependencyInjection.cs | گروه‌های مجزا و مجموع صحیح؛ UI v5.2 در انتظار برنامهٔ اجرا |
| فهرست مشترک، فیلتر دسته و صفحه، ماندهٔ تفکیکی | GetInventoryAlertProductsQuery (Kind اختیاری، WarehouseId) → StockAlertWorkflows.HandleAsync؛ InventoryAlertProductDto.WarehouseBalances و InventoryAlertWarehouseBalanceDto | InventoryLedger.Quantity، ProductStockLedger.TotalQuantity؛ عضویت تجمعی ثابت | همان پورت‌ها، Fake و ثبت DI مشترک | ماندهٔ ۳/۵ در کنار مجموع ۸؛ انبار نامعتبر و Catalog ناموجود خطای صریح |

راستی‌آزمایی: `tests/Chabokyaar.Application.UnitTests/Inventory/StockAlertWorkflowTests.cs`، CombinedAlertsKeepAggregateMembershipAcrossWarehouseSelectionsAndPages و HubCountsAndDetailsAreDisjointAndFollowChangesToStockAndLifecycle موفق؛ Application 28/28، Core 80/80، build صفر خطا/هشدار، رادار 127 قرارداد. نقشه `IN PROGRESS` تا تکمیل UI و تحویل نهایی.

## Stage 2B v0.9 — کاردکس مستقل، 2026-12-23

محدودهٔ مصوب INV-W05/W06 و INV-A20..22؛ مسیرها نسبت به `Chabokyaar.Application/Modules/Inventory/` هستند. پورت موجود `Ports/InventoryPorts.cs`: `IInventoryRepository` → `Fakes/InMemoryInventoryRepository.cs`: `InMemoryInventoryRepository` (Singleton، دادهٔ نمونهٔ فارسی). DI در `Chabokyaar.Application/DependencyInjection.cs`: `AddChabokyaarApplication` و `AddChabokyaarInMemoryFakes`.

| سناریو | Command/Query → Handler و DTO | سرویس و Core | تست در InventoryWorkflowsTests |
|---|---|---|---|
| INV-W06، فیلتر و ماندهٔ تاریخی | `Queries/InventoryQueries.cs`: GetStockMovementsQuery → `Queries/InventoryQueryHandlers.cs`: GetStockMovementsQueryHandler؛ `DTOs/InventoryDtos.cs`: MovementDto و PagedResult | `Services/InventoryReadService.cs`: MovementsAsync؛ `Services/InventoryLedger.cs`: Describe؛ تاریخچهٔ قطعی ProductStockLedger | KardexFiltersAndPagesPreserveHistoricalBalanceAndStableOrder؛ KardexRejectsNonTransferMovementsAndReadsInactiveWarehouseHistory |
| INV-W05، پیش‌نویس و ثبت معکوس | `Commands/InventoryCommands.cs`: SaveTransferReversalDraftCommand و PostTransferReversalCommand → Handlerهای متناظر در `Commands/InventoryCommandHandlers.cs`؛ StockDocumentDto و InventoryResult | `Services/StockWorkflows.cs`: SaveTransferReversalAsync، PostTransferReversalAsync، RequireTransfer و PostAsync؛ `InventoryLedger.Apply` → ProductStockLedger.Reverse؛ Write اتمیک و retry | TransferReversalRevalidatesStockAndRemainingQuantityAndPostsOnce؛ KardexRejectsNonTransferMovementsAndReadsInactiveWarehouseHistory |

راستی‌آزمایی: `tests/Chabokyaar.Application.UnitTests/Inventory/InventoryWorkflowsTests.cs`؛ Application 27/27، Core 80/80؛ `dotnet build Chabokyaar.slnx --no-restore` صفر خطا و هشدار؛ رادار 126 قرارداد. UI کاردکس، گزارش ارزش و هشدار Hub در Stage 3 طراحی می‌شوند؛ نقشهٔ فیچر تا تحویل نهایی IN PROGRESS است.

## Stage 2B v0.8 — تکمیل و آزمون 2026-12-22

مسیرهای زیر نسبت به `Chabokyaar.Application/Modules/Inventory/` هستند. ثبت Handlerها در `Chabokyaar.Application/DependencyInjection.cs`؛ پورت مشترک `Ports/InventoryPorts.cs` (`IInventoryRepository` و `IInventoryCatalogReader`)، Fake مشترک `Fakes/InMemoryInventoryRepository.cs` و CatalogInventoryReader موجود.

| گردش | قرارداد و Handler | سرویس و Core | آزمون |
|---|---|---|---|
| INV-W19/20 | `Commands/InventoryCommands.cs`: SaveWarehouseCommand, SetWarehouseDefaultsCommand؛ Handlerهای متناظر در InventoryCommandHandlers.cs؛ WarehouseDto در DTOs/InventoryDtos.cs؛ GetWarehousesQuery و Handler در Queries | `Services/WarehouseWorkflows.cs`: SaveAsync, SetDefaultsAsync؛ Warehouse.Activate/Deactivate؛ `Services/InventoryLedger.cs`: Apply, HasPositiveBalance؛ Write مشترک | InventoryWorkflowsTests.WarehouseLifecyclePreservesHistoryAndRejectsInactiveDestinations |
| INV-W21 | ReviewCountQuery, GetCountSummaryQuery و Handlerهای متناظر در Queries/InventoryQueryHandlers.cs؛ CountSummaryDto؛ FillUncountedPageCommand, SaveCountLineCommand, PostCountCommand و Handlerهای متناظر | `Services/InventoryReadService.cs`: ReviewAsync, CountSummaryAsync؛ `Services/CountWorkflows.cs`: FillAsync, SaveAsync, PostAsync؛ ProductStockLedger.RecordCount | InventoryWorkflowsTests.CountSearchSummaryAndFillPreserveExplicitZeroAndFractionalCounts و تست‌های پیشین شمارش |

تست‌ها: `tests/Chabokyaar.Application.UnitTests/Inventory/InventoryWorkflowsTests.cs`؛ Application 24/24، Core 80/80، build صفر خطا/هشدار؛ رادار 124 قرارداد. برنامهٔ v0.3 و طرح v4.2 مصوب‌اند؛ Stage 4 پیاده شد و UI Sign-Off در 2026-12-23 ثبت شد. کاردکس خارج از این برش است.

> وضعیت فعال 2026-12-23: Stage 4 برش انبارگردانی و مدیریت انبار ([طرح v4.2](ui_ux_design.md)، [پیش‌نمایش](warehouse_stocktake_mockup.html))؛ قراردادهای v0.8 تکمیل و اجرای v0.3 با تأیید صریح کاربر UI Sign-Off گرفت. کاردکس برش مستقل بعدی است. تأیید قبلی v0.1/v0.2 معتبر است. [مرجع تأیید](ui_delivery.md). زیرساخت باقی است.

| مسیر ثبت در `Chabokyaar.UI/Modules/InventoryModule.cs` | View → ViewModel (پوشهٔ Inventory) | فرمان یا Query |
|---|---|---|
| `inventory/warehouses` | `WarehouseManagementView.xaml` → `WarehouseManagementViewModel.ReloadAsync/Edit/SaveAsync/ToggleAsync/SaveDefaultsAsync` | GetWarehousesQuery، GetWarehouseDefaultsQuery، SaveWarehouseCommand، SetWarehouseDefaultsCommand |
| `inventory/stocktaking` | `StocktakingView.xaml` → `StocktakingViewModel.StartAsync/OpenAsync/ReloadAsync/ReviewAsync/FillAsync/PostAsync/SaveItemAsync` | GetCountDocumentsQuery، StartCountCommand، ReviewCountQuery، GetCountSummaryQuery، SaveCountLineCommand، FillUncountedPageCommand، PostCountCommand، GetStoreCatalogItemsQuery |
| عملیات موجودی و ثبت گروهی | `InventoryOverviewViewModel.ReloadAsync` و `InitialStockCardViewModel` | GetWarehousesQuery(ActiveOnly: true) |

اتصال به Handlerهای جدول بالا از `InitialStockSession` با DI مشترک انجام می‌شود. بازخورد 2026-12-23: `StocktakingViewModel.ReviewQuantityAsync` بعد از پایان ویرایش مقدار `SaveCountLineCommand`، `ReviewCountQuery` و `GetCountSummaryQuery` را فراخوانی می‌کند؛ `GoToPageAsync` صفحه را با Enter باز می‌کند؛ `PageDescriptor.CollapseSidebarOnEntry` برای مسیر انبارگردانی ثبت شده است. وضعیت نقشه `IN PROGRESS — SCOPED UI SIGN-OFF` تا تحویل زیرساخت.

## قابلیت‌های باقی‌مانده پس از تأیید UI

| قابلیت | وضعیت / اقدام بعدی |
|---|---|
| انبارگردانی (INV-W04/21) | Core، Application و UI پیاده و در v0.3 تأیید شده‌اند؛ پایداری واقعی باقی است. |
| مدیریت مستقل انبار (INV-W01/19/20) | تعریف/ویرایش، دو پیش‌فرض و وضعیت انبار در UI v0.3 تأیید شده‌اند؛ پایداری واقعی باقی است. |
| کاردکس، تاریخچه و ارزش جایگزینی (INV-W06) | Queryها موجود؛ نمای مستقل گزارش و تاریخچه باقی است. |
| برگشت و اصلاح (INV-W05)، رسید خرید و حواله فروش (INV-W03) | Core/Application پایه موجود؛ UI و هماهنگی گردش خرید/فروش در دامنه Commerce و INT-01 باقی است. |
| نمایش هشدار در Hub (INV-W15) | Query خلاصه و فهرست هشدار و تست Application موجودند؛ اتصال واقعی باکس‌ها و فهرست هشدار در UI باقی است. |
| تولید محصول ترکیبی و توسعه‌های آتی | گردش مصرف اجزا و ورود محصول نهایی نیازمند طراحی؛ انتقال دو مرحله‌ای و بارکدخوان انبارگردانی در backlog INV-F01 هستند. |
| Infrastructure | ذخیره‌سازی واقعی و راستی‌آزمایی Stage 5 پس از تصویب برنامه؛ تأیید فعلی فقط UI/InMemory است. |

- دادهٔ بازبینی: `Chabokyaar.UI/App.xaml.cs` → `InMemoryPlatformOptions.RegisteredBusiness` → `InMemoryInventoryRepository` (۵ کالا و ۵ انبار نمونه در Debug؛ `--empty` برای شروع خالی).
- `InventoryOverviewViewModel.ReloadAsync`: برند خالی به null تبدیل می‌شود تا فهرست نمونه بدون فیلتر برند خوانده شود.
- `WarehouseFilters` و `WarehouseFilter`: گزینهٔ همهٔ انبارها فقط در فیلتر؛ `GetStoreCatalogItemsQuery` برای همهٔ برندهای کاتالوگ در ComboBox با تکمیل خودکار.

| مسیر عملیات Stage 4 | View → ViewModel | قرارداد |
|---|---|---|
| انتخاب تکی و گروهی در inventory/overview | `InventoryOverviewView.xaml` → `InventoryOverviewViewModel.OpenOperationAsync` → `StockOperationWindow.xaml` | `GetStoreInventoryProductsQuery` |
| انتقال | `StockOperationViewModel.LoadAsync/SaveAsync` | `GetInventoryBalancesQuery`، `SaveGroupTransferDraftCommand`، `PostStockDocumentCommand` |
| ضایعات | همان فرم و SaveAsync | `SaveStockDraftCommand` (Loss)، `PostStockDocumentCommand` |
| آستانه و وضعیت | همان فرم و SaveAsync | `GetStockThresholdQuery`، `SetGroupStockThresholdCommand`، `SetGroupCatalogItemsActiveCommand` |

اتصال به Handlerهای موجود از طریق `InitialStockSession`؛ گروه تک‌عضوی نیز از همان قرارداد اتمیک استفاده می‌کند. بیلد UI صفر خطا/هشدار؛ Core 80/80، Application 22/22؛ بازبینی Desktop انجام نشده است.

| گردش | قرارداد و DTO | Handler/پورت/Fake | آزمون و نتیجه |
|---|---|---|---|
| INV-W17 | `Modules/Inventory/Commands/StockAlertCommands.cs`: `SetGroupStockThresholdCommand`؛ `DTOs/StockAlertDtos.cs`: `StockThresholdInputDto`, `StockThresholdDto` | `Modules/Inventory/Services/StockAlertWorkflows.cs`، `IInventoryRepository.WriteAsync`، `InMemoryInventoryRepository`، ثبت DI | `StockAlertWorkflowTests.GroupThresholdFailurePreservesAllSettingsAndRetryCommits` موفق |
| INV-W18 | `Modules/Catalog/Commands/CatalogItemCommands.cs`: `SetGroupCatalogItemsActiveCommand`؛ `DTOs/CatalogDtos.cs`: `CatalogItemActiveInputDto`, `CatalogItemDto` | `StockAlertWorkflows`، تراکنش مشترک و بازگردانی وضعیت، ثبت DI | `StockAlertWorkflowTests.GroupLifecycleRollsBackEarlierActivationWhenLaterCodeConflicts` موفق |

- محدوده: هستهٔ انبار و گردش‌های Application در نسخهٔ مصوب `v0.4`.
- وضعیت نقشه: `IN PROGRESS — SCOPED UI SIGN-OFF`؛ ثبت گروهی و عملیات مصوب متصل به InMemory و مورد تأیید کاربر؛ سایر برش‌ها و زیرساخت در انتظارند.

## اتصال Stage 4 ثبت گروهی

- `Chabokyaar.UI/Behaviors/PriceInput.cs` برای ورودی قیمت تعریف و افتتاحیه مستقل؛ `InventoryOverviewView.xaml` از `InventoryColumnHeader` برای هدر جدول استفاده می‌کند.
- `InventoryOverviewView.xaml`: عرض نسبی ستون‌ها و حداقل عرض با پیمایش افقی؛ `InventoryRow.FormatPrice` برای نمایش قیمت تومانی با هزارگان فارسی و مقدار null با «نامعلوم». قرارداد فعلی Catalog قیمت جایگزینی غیرnullable دارد؛ پذیرش قیمت نامعلوم در Catalog نیازمند بازبینی CAT-R04 است.

- بازخورد UI: `InventoryOverviewViewModel.GoToPageAsync` شماره صفحه را از ورودی می‌گیرد؛ `InitialStockCardViewModel.SelectVariant/DeleteVariant` کارت‌های قلم را مدیریت می‌کند و `NextAsync` دسته را از نوع و برگ‌های Query تعیین می‌کند. آیکون‌های اختصاصی در `Chabokyaar.UI/Resources/Icons/Geometries.xaml` ثبت شدند.

- `InitialStockCardWindow.xaml` بازسازی دوگامی v2.3؛ `InitialStockCardViewModel.AdvanceAsync` و `VariantEditor`، `WarehouseAllocationWindow.xaml` / `WarehouseAllocationViewModel.Confirm` برای تخصیص محلی پیش از `SaveInitialStockCardCommand`. بازبینی بصری طبق درخواست کاربر انجام نشد.

- مبدل‌های Visibility در منابع محلی پنج نمای Inventory تعریف شده‌اند؛ بیلد پس از اصلاح موفق بود.

| نقطه ورود | View / ViewModel | قرارداد |
|---|---|---|
| `inventory/overview` | `Chabokyaar.UI/Views/Inventory/InventoryOverviewView.xaml` / `InventoryOverviewViewModel.ReloadAsync` | `GetStoreInventoryProductsQuery` |
| `inventory/entry` و مبدأ Hub | `StockEntryViewModel.Open` / `HubViewModel.AddFirstProductAsync` → `InitialStockSession.Open` | `GetPlatformDashboardQuery` برای بنر |
| پنجره مشترک | `InitialStockBatchWindow.xaml` / `InitialStockBatchViewModel` | `GetInitialStockDraftQuery`، `RemoveInitialStockCardCommand`، `CommitInitialStockBatchCommand` |
| تعریف و افتتاحیه | `InitialStockCardWindow.xaml` / `InitialStockCardViewModel`، `ExistingOpeningWindow.xaml` / `ExistingOpeningViewModel` | `CheckInitialStockCardQuery`، `SaveInitialStockCardCommand`، `GetWarehousesQuery`، `SaveStockDraftCommand`، `PostStockDocumentCommand` |

ثبت DI و ناوبری: `Chabokyaar.UI/Modules/InventoryModule.cs` و `InitialStockSession.cs`. نتیجه بیلد و تست و موارد باز در `ui_delivery.md`.
- آخرین بررسی: 2026-12-22، تطبیق INV-D11/12 و تست بازگشتی.
- مرجع: [تصمیم‌نامهٔ هستهٔ انبار](../../cores/Core.Inventory.md) و [گردش کار مصوب](application_workflows.md).

## مسیر اجرای سناریوها

| سناریو و محرک | View / ViewModel | Command / Query | عملیات Core | Port / آداپتور | نتیجه و تست |
|---|---|---|---|---|---|
| راه‌اندازی و دو پیش‌فرض | `PlatformOnboardingWindow.xaml` / `PlatformBootstrapViewModel` در PLT-01؛ UI مستقل مدیریت انبار در انتظار | `SetupWarehousesCommand`، `SaveWarehouseCommand`، `SetWarehouseDefaultsCommand`، `GetWarehousesQuery` و `GetWarehouseDefaultsQuery` | `Warehouse.Create` | `IInventoryOnboardingPort` → `IInventoryRepository` | `WarehouseCodesAreRequiredAndUnique`؛ پوشش مستقل retry و دو پیش‌فرض نیازمند بررسی مجدد |
| افتتاحیه، خرید، فروش، انتقال و ضایعات | در انتظار | `SaveStockDraftCommand`، `PostStockDocumentCommand` و `GetStockDocumentsQuery` → `StockDocumentDto` | `PostOpening`، `PostPurchase`، `PostSale`، `Transfer` و `PostLoss` | `IInventoryRepository` و `IInventoryCatalogReader` | `InvalidLineRollsBackEntireDocumentAndConcurrentRetryPostsOnce` |
| شمارش، بازیابی و تعدیل | در انتظار | `StartCountCommand`، `SaveCountLineCommand`، `ReviewCountQuery`، `PostCountCommand` و `GetCountDocumentsQuery` → `CountDocumentDto` و `CountReviewRowDto` | `RecordCount` | `IInventoryRepository` و `IInventoryCatalogReader` | `CountResumesAndAppliesOnlySubsequentMovementsForItsWarehouse` و `CountSurplusUsesExistingCostAndOnlyAsksForUnknownCost` |
| برگشت و اصلاح | در انتظار | همان ثبت سند با `StockOperation.Reverse`؛ `GetStockMovementsQuery` → `MovementDto` | `Reverse` و `GetReversalStatus` | `IInventoryRepository` | `ReturnReplaysPurchaseButKeepsHistoricalSaleCostAndPublicMovementId` |
| گزارش مانده و ارزش جایگزینی | در انتظار | `GetInventoryBalancesQuery` و `GetReplacementReportQuery` → `InventoryBalanceDto` و `ReplacementReportDto` | `GetBalance` و `TotalQuantity` | `IInventoryRepository` و `IInventoryCatalogReader` | `CountSurplusUsesExistingCostAndOnlyAsksForUnknownCost` و `UnavailableCatalogIsReportedSeparatelyFromMissingPrices` |

## فهرست فایل‌ها و نمادها

| لایه / نقش | مسیر | نماد | کاربرد |
|---|---|---|---|
| Core / انبار | `Core.Inventory/Entities/Warehouse.cs` | `Warehouse` | مشخصات، پیش‌فرض، وضعیت فعال |
| Core / کاردکس | `Core.Inventory/Entities/ProductStockLedger.cs` | `ProductStockLedger` | دفتر ثبت قطعی یک کالا، مانده، بها و اعتبارسنجی |
| Core / سند ثبت‌شده | `Core.Inventory/Entities/StockMovement.cs` | `StockMovement` | حرکت تک‌ردیفی تغییرناپذیر و پیوند برگشت |
| Core / مقصد و مانده | `Core.Inventory/ValueObjects/StockLocation.cs`، `Core.Inventory/ValueObjects/StockBalance.cs` | `StockLocation`، `StockBalance` | انبار یا مکان مجازی و تصویر مانده |
| تست دامنه | `tests/Core.UnitTests/Inventory/ProductStockLedgerTests.cs` | `ProductStockLedgerTests` | ۱۲ آزمون قواعد انبار |
| Application / فرمان‌ها | `Chabokyaar.Application/Modules/Inventory/Commands/InventoryCommandHandlers.cs` | گرداننده‌های متناظر با فرمان‌های جدول | ثبت، بازبینی خطا و نتیجهٔ عملیات |
| Application / استعلام‌ها | `Chabokyaar.Application/Modules/Inventory/Queries/InventoryQueryHandlers.cs` | گرداننده‌های متناظر با استعلام‌های جدول | گزارش و صفحه‌بندی |
| Application / گردش کار | `Chabokyaar.Application/Modules/Inventory/Services` | `WarehouseWorkflows`، `StockWorkflows`، `CountWorkflows`، `InventoryLedger` و `InventoryReadService` | اجرای قواعد Core و ثبت سازگار اسناد |
| Application / پورت و آداپتور | `Chabokyaar.Application/Modules/Inventory/Ports/InventoryPorts.cs`، `Chabokyaar.Application/Modules/Inventory/Fakes/InMemoryInventoryRepository.cs` | `IInventoryRepository` / `InMemoryInventoryRepository`، `IInventoryCatalogReader` / `InMemoryInventoryCatalogReader` | ثبت اتمیک حافظه، انبارها و دادهٔ نمونهٔ فارسی |
| اتصال و ثبت وابستگی | `Chabokyaar.Application/Modules/Platform/Fakes/InMemoryDomainOnboarding.cs`، `Chabokyaar.Application/DependencyInjection.cs` | `InMemoryInventoryOnboarding`، `AddChabokyaarApplication` و `AddChabokyaarInMemoryFakes` | استفاده از همان مخزن انبار در ثبت‌نام و Application |
| تست Application | `tests/Chabokyaar.Application.UnitTests/Inventory/InventoryWorkflowsTests.cs` | `InventoryWorkflowsTests` | ۶ آزمون پذیرش انبار |

## Stage 2B — ثبت گروهی v0.5

| سناریو | Command/Query و Handler | Port / adapter | آزمون |
|---|---|---|---|
| پیش‌نویس و سقف ۲۰ | `SaveInitialStockCardCommand`، `RemoveInitialStockCardCommand`، `GetInitialStockDraftQuery` → `InitialStockWorkflows` / `InitialStockDraftDto` | `IInitialStockDraftStore` → `InMemoryInitialStockDraftStore` | `DraftLimitsCardsAndProductVolumesRemainIndependent` |
| ثبت اتمیک و retry | `CommitInitialStockBatchCommand`، `CheckInitialStockCardQuery` → `InitialStockWorkflows` / `InitialStockBatchResult` | `ICatalogInventoryTransaction` → `InMemoryCatalogRepository`؛ `InventoryLedger.Apply` و `PostOpening` | `SharedCatalogDraftAndOpeningAreAtomicAndRetryDoesNotDuplicate` |
| فهرست ترکیبی | `GetStoreInventoryProductsQuery` → `InitialStockWorkflows` / `StoreInventoryProductDto` | مخزن مشترک و DI | هر دو آزمون `InitialStockWorkflowTests` |

مسیرها: `Chabokyaar.Application/Modules/Inventory` (فایل‌های `InitialStock*.cs`)، `Modules/Catalog/Fakes/InMemoryCatalog.cs`، `DependencyInjection.cs` و `tests/Chabokyaar.Application.UnitTests/Inventory/InitialStockWorkflowTests.cs`.

## راستی‌آزمایی

- 2026-12-22: 17 تست Application و 76 تست Core موفق؛ build Solution صفر خطا و هشدار؛ رادار 102 قرارداد. ذخیرهٔ واقعی و UI خارج از محدوده.

- 2026-12-22: `ProductStockLedger.AverageUnitCost`، `StockMovement.UnitCost` و `StockBalance.AverageUnitCost` با Money ریالی؛ ورودی/خروجی تومانی v0.4 تبدیل در مرز سازگاری دارند. `RialCostsAndLegacyTomanInputsShareOneLedgerWithoutChangingHistoricalCosts`، `VariantsKeepIndependentOpeningBalancesAndCosts` و تست اعتبار مقدار صفر/سه‌اعشار موفق شدند. گرد کردن ورودی مایع در Stage 2A/2B تعریف و اجرا می‌شود. 76 تست Core و 15 تست Application موفق؛ بیلد کل Solution بدون خطا و هشدار.

- بیلد Solution با صفر خطا و هشدار؛ ۳۴ تست Core و ۱۶ تست Application پاس شدند. بررسی برخط آسیب‌پذیری NuGet برای اجرای آفلاین غیرفعال شد. رادار قراردادها به‌روز شد.
- ذخیرهٔ واقعی، اتصال Catalog، فهرست ترکیبی و آستانهٔ هشدار خارج از تحویل `v0.4` هستند.

## ممیزی وضعیت — 2026-12-21

- اجرای مجدد تست‌های فیلترشدهٔ Inventory: ۱۲ تست Core و ۶ تست Application، همگی موفق. این نتیجه فقط پوشش تست‌های موجود است، نه تأیید همهٔ نیازهای فیچر.
- `INV-W01`: نسخهٔ v0.4 تولید خودکار کد را پیش‌بینی می‌کند، اما `WarehouseWorkflows.NewWarehouse` و UI فعلی Platform کد اجباری دستی می‌خواهند؛ تولید خودکار فقط در Skip وجود دارد. تصمیم بعدی `PLT-A01` کد اجباری/یکتا را تأیید کرده است. `UpdateWarehouse` کد جدید را اعتبارسنجی می‌کند ولی در DTO بازگشتی فقط نام و توضیح را تغییر می‌دهد؛ اگر تغییر کد مجاز باشد، این نقص پیاده‌سازی است.
- `INV-D09` و قراردادهای `UnitCostTomans`/`AverageUnitCostTomans`/`ReplacementPriceTomans` همچنان تومان هستند، در حالی که ADR-02 نهایی و `Core.SharedKernel/Money.cs` ریال را مبنا می‌دانند. پیش از اتصال مالی و Catalog باید تصمیم و قراردادها تطبیق داده شوند.
- دقت مقدار: `ProductStockLedger.ValidateQuantity` و `CountWorkflows.SaveAsync` مقدار بیش از سه اعشار را رد می‌کنند، در حالی که یادداشت Catalog در تصمیم‌نامهٔ Inventory گرد کردن مقدار مایعات را لازم می‌داند. سیاست مرز تبدیل در اتصال Catalog هنوز اجرا نشده است.
- `INV-W02..05`: ثبت افتتاحیه، خرید، خروج، انتقال، ضایعات، برگشت و شمارش چندردیفی در Core/Application وجود دارند. اتصال محصول واقعی Catalog و هماهنگی تولید/فروش ترکیبی هنوز انجام نشده است.
- `INV-W06`: مانده، کاردکس و `ReplacementAsync` با دادهٔ نمونه اجرا می‌شوند؛ گزارش ارزش جایگزینی در صورت عدم دسترسی Catalog خطای صریح دارد. تست‌های موجود جایگزین اتصال واقعی به Catalog نیستند.
- `INV-W07/W08`: آستانه و فهرست ترکیبی هنوز پیاده نشده‌اند؛ این موارد از محدودهٔ v0.4 خارج‌اند ولی برای فیچر کامل باقی مانده‌اند. رزرو هم در مدل فعلی Core پیاده نشده و به طراحی یکپارچگی فروش مرتبط است.
- پیش‌نویس UI v1 قدیمی است: انبار اکنون گام دوم `PlatformOnboardingWindow.xaml` است، با چند انبار، دو انتخاب پیش‌فرض و فرم کد؛ `PlatformEntryWindow.xaml` دیگر مرجع جاری نیست. UI عملیاتی مستقل Inventory و تأیید طراحی ثبت نشده است.
- پیشنهاد ممیزی: پیش از ادامهٔ Stage 3، تطبیق تصمیم‌های Core و گردش‌های Stage 2A و اصلاح قراردادهای Stage 2B در محدودهٔ مصوب لازم است؛ این ممیزی تغییر قانون یا تأیید نسخهٔ جدید نیست.
- برش عملیات مدیریت موجودی (2026-12-22، Core تکمیل): Checkbox هر ردیف و انتخاب چند قلم با کشیدن ماوس روی ردیف‌ها؛ انتقال گروهی و انتقال یک قلم، غیرفعال‌سازی، ضایعات و آستانه در منوی عملیات. CAT-D15 و INV-D13..16 مصوب؛ `Core.Inventory/Entities/StockThreshold.cs` و `StockThresholdDefaults.cs` و `tests/Core.UnitTests/Inventory/StockThresholdTests.cs` پیاده شدند. Core 80/80 و Application 17/17؛ بیلد Core صفر خطا/هشدار. قراردادهای جدید و اتصال پیش‌فرض دسته در Stage 2A/2B؛ جزئیات UI در Stage 3.
- تحویل Stage 2B v0.6 (2026-12-22): `StockAlertWorkflows` در `Modules/Inventory/Services` و قراردادهای `StockAlertCommands.cs`، `StockAlertQueries.cs`، `StockAlertDtos.cs` و `CatalogItemCommands.cs`؛ `SaveGroupTransferDraftCommand` و `PostStockDocumentCommand` برای انتقال مشترک، مسیر Loss سند موجود برای ضایعات؛ `SetStockThresholdCommand` و `SetCategoryStockThresholdDefaultCommand` و `GetStockThresholdQuery` برای آستانه؛ `GetInventoryAlertSummaryQuery` و `GetInventoryAlertProductsQuery` برای Hub؛ `SetCatalogItemActiveCommand` برای وضعیت. پورت `IInventoryRepository`، `IInventoryCatalogReader` و فیک مشترک موجود، ثبت DI در `DependencyInjection.cs`، تست `StockAlertWorkflowTests.cs`؛ بیلد صفر خطا/هشدار، Application 20/20، رادار 117 قرارداد. UI در Stage 3 طراحی شود.
