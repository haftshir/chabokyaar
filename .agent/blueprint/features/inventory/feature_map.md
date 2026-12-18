# نقشهٔ پیاده‌سازی فیچر — INV-01: موجودی انبار

- محدوده: هستهٔ تعریف انبار، دفتر حرکات هر کالا، ماندهٔ هر انبار و بهای موزون سراسری.
- وضعیت نقشه: `IN PROGRESS`؛ هسته بررسی شد و لایه‌های بعدی در انتظارند.
- آخرین بررسی: 2026-12-18، Stage 1.
- مرجع: [تصمیم‌نامهٔ هستهٔ انبار](../../cores/Core.Inventory.md).

## مسیر اجرای سناریوها

| سناریو و محرک | View / ViewModel | Command / Query | عملیات Core | Port / آداپتور | نتیجه و تست |
|---|---|---|---|---|---|
| تعریف انبار و موجودی اولیه | در انتظار | در انتظار | `Warehouse.Create` و `ProductStockLedger.PostOpening` | در انتظار | مانده در مقصد؛ `OpeningAndTransferTrackBothLocationsWithOneGlobalAverage` |
| خرید، فروش و انتقال | در انتظار | در انتظار | `PostPurchase`، `PostSale`، `Transfer` و `GetBalance` | در انتظار | بهای سراسری و منع کسری در هر انبار؛ `StockInAnotherWarehouseCannotCoverAnOutflow` |
| کاهش موجودی و انبارگردانی | در انتظار | در انتظار | `PostLoss` و `RecordCount` | در انتظار | ثبت جهت، علت و بهای اضافه؛ `LossRequiresAnExplanationForOtherAndCorrectionPreservesOriginal`، `StockCountRequiresACostWhenUnknownAndSupportsKeepingOrChangingAverage` |
| برگشت خرید یا فروش و اصلاح | در انتظار | در انتظار | `Reverse` و `GetReversalStatus` | در انتظار | حفظ حرکت و بهای تاریخی، ثبت حرکت معکوس و منع کسری در بازپخش؛ `SupplierReturnRejectsHistoricalWarehouseShortageEvenAfterReplenishment`، `SupplierReturnKeepsHistoricalSaleCostWhenTheReplayedCostWouldDiffer`، `CustomerReturnKeepsTheCurrentAverageAndLinksToTheHistoricalSale` |
| گزارش موجودی و ارزش جایگزینی | در انتظار | در انتظار | `GetBalance` و `TotalQuantity` دادهٔ مقداری می‌دهند | در انتظار | قیمت و تاریخچه از Catalog؛ تجمیع به تفکیک واحد پایه و نمایش اقلام فاقد قیمت در Application |

## فهرست فایل‌ها و نمادها

| لایه / نقش | مسیر | نماد | کاربرد |
|---|---|---|---|
| Core / انبار | `Core.Inventory/Entities/Warehouse.cs` | `Warehouse` | مشخصات، پیش‌فرض، وضعیت فعال |
| Core / کاردکس | `Core.Inventory/Entities/ProductStockLedger.cs` | `ProductStockLedger` | دفتر ثبت قطعی یک کالا، مانده، بها و اعتبارسنجی |
| Core / سند ثبت‌شده | `Core.Inventory/Entities/StockMovement.cs` | `StockMovement` | حرکت تک‌ردیفی تغییرناپذیر و پیوند برگشت |
| Core / مقصد و مانده | `Core.Inventory/ValueObjects/StockLocation.cs`، `Core.Inventory/ValueObjects/StockBalance.cs` | `StockLocation`، `StockBalance` | انبار یا مکان مجازی و تصویر مانده |
| تست دامنه | `tests/Core.UnitTests/Inventory/ProductStockLedgerTests.cs` | `ProductStockLedgerTests` | ۱۲ آزمون قواعد انبار |

## راستی‌آزمایی

- بیلد Solution با صفر خطا و هشدار؛ ۳۴ تست هسته و ۱۰ تست Application پاس شد. بررسی برخط آسیب‌پذیری NuGet برای اجرای آفلاین غیرفعال شد.
- وضعیت پیش‌نویس و ثبت یکجای سند چندقلمی در طراحی گردش کار بررسی می‌شود. آستانهٔ هشدار، انتقال دو مرحله‌ای و انبارگردانی با بارکدخوان در `INV-F01` باقی مانده‌اند.
