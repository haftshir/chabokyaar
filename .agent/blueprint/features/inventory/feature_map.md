# نقشهٔ پیاده‌سازی فیچر — INV-01: موجودی انبار

- محدوده: هستهٔ انبار و گردش‌های Application در نسخهٔ مصوب `v0.4`.
- وضعیت نقشه: `IN PROGRESS`؛ Core و Application تأیید فنی شدند؛ UI و زیرساخت در انتظارند.
- آخرین بررسی: 2026-12-19، Stage 2B.
- مرجع: [تصمیم‌نامهٔ هستهٔ انبار](../../cores/Core.Inventory.md) و [گردش کار مصوب](application_workflows.md).

## مسیر اجرای سناریوها

| سناریو و محرک | View / ViewModel | Command / Query | عملیات Core | Port / آداپتور | نتیجه و تست |
|---|---|---|---|---|---|
| راه‌اندازی و دو پیش‌فرض | در انتظار | `SetupWarehousesCommand`، `SaveWarehouseCommand`، `SetWarehouseDefaultsCommand`، `GetWarehousesQuery` و `GetWarehouseDefaultsQuery` | `Warehouse.Create` | `IInventoryOnboardingPort` → `IInventoryRepository` | `PlatformSetupStoresBothDefaultsAndRetryDoesNotDuplicateWarehouses` |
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

## راستی‌آزمایی

- بیلد Solution با صفر خطا و هشدار؛ ۳۴ تست Core و ۱۶ تست Application پاس شدند. بررسی برخط آسیب‌پذیری NuGet برای اجرای آفلاین غیرفعال شد. رادار قراردادها به‌روز شد.
- ذخیرهٔ واقعی، اتصال Catalog، فهرست ترکیبی و آستانهٔ هشدار خارج از تحویل `v0.4` هستند.
