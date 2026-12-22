# نقشهٔ پیاده‌سازی فیچر — CAT-01 / کاتالوگ اقلام فروشگاه

> وضعیت فعال: تغییر وضعیت گروهی اتمیک [v0.7](../inventory/application_workflows.md) در `Modules/Catalog/Commands/CatalogItemCommands.cs` (`SetGroupCatalogItemsActiveCommand`)، `StockAlertWorkflows` و DI پیاده و تست شد؛ [نقشهٔ مشترک INV-W18](../inventory/feature_map.md). UI مشترک [v0.1/v0.2](../inventory/ui_delivery.md) در 2026-12-22 برای تعریف کالا و عملیات موجودی به تأیید صریح کاربر رسید؛ سایر گردش‌ها و زیرساخت مشمول تأیید نیستند.

- محدوده و نتیجهٔ قابل مشاهده: Stage 1؛ تعریف پروفایل عطر، هویت قلم، دسته، واحد، قیمت و فرمول در Core. نمای اجرایی هنوز ساخته نشده است.
- وضعیت نقشه: `IN PROGRESS`؛ بخش Core با کد و آزمون تطبیق داده شد.
- آخرین بررسی: 2026-12-22.
- تصمیم‌ها: [تصمیم‌نامهٔ هسته](../../cores/Core.Catalog.md)، `CAT-D01..14` و تأیید محدودهٔ Stage 1.

## مسیر اجرای سناریوها

| سناریو و نقطهٔ ورود | View → ViewModel | Command/Query → Handler و DTO/Result | Core و قانون/عملیات | Port → آداپتور و DI | نتیجه و تست |
|---|---|---|---|---|---|
| تعریف دستی یا دریافت دادهٔ پروفایل | در انتظار | در انتظار | `FragranceProfile.CreateManual`، `Import`، `SetScent` و `AiUsability` | در انتظار؛ خواندن SQLite و عکس خارج از Core | `ManualProfileCanBeSavedBeforeItQualifiesForAi`، `ImportedProfilePreservesReferenceDataAndOwnsItsCollections` |
| تعریف قلم و تغییر دسته | در انتظار | در انتظار | `CatalogItemPolicy.Create`، کارخانه‌های `CatalogItemSpecification` و `CatalogCategoryTree.RequireLeaf` | در انتظار | `SkusShareAProfileButKeepIndependentSpecificationsAndPrices`، `CreationAndRecategorizationRequireAnExistingLeaf` |
| ثبت قلم عمومی و فیکساتور و تشخیص تکرار | در انتظار | در انتظار | `ProductProfile.Create/Matches`، `CatalogItemSpecification.ProductVariant/Fixative`، `CatalogItemPolicy.FindEquivalent` | در انتظار؛ بازیابی پروفایل و هدایت گردش افزایش موجودی متعلق به Application است | `ProductVariantsHaveIndependentIdentityAndPricesAndRejectDuplicates`، `FixativesAreDistinguishedByNameBrandAndType` |
| پیدا کردن قلم، بایگانی و بازفعال‌سازی | در انتظار | در انتظار | `CatalogItemPolicy.FindByCode`، `FindByBarcode` و `Activate`؛ `CatalogItem.Archive` و `EnsureCanSell` | در انتظار؛ تضمین یکتایی هنگام ذخیرهٔ همزمان و استعلام سابقه در اتصال بعدی | `CodesGrowWithoutReassigningExistingItemsAndSearchIsExact`، `ArchivedCodeAndBarcodeCanBeReusedWithoutReusingIdentity` |
| ثبت مقدار و تغییر قیمت جایگزینی | در انتظار | در انتظار | `CatalogQuantity`، `CatalogItem.ChangeUnit` و `ChangeReplacementPrice` | در انتظار؛ Application وجود گردش را از Inventory استعلام می‌کند | `QuantityRoundsLiquidsButRejectsFractionalCountsAndProtectsUsedUnits`، `PriceChangesKeepAnIndependentHistoryAndRejectNegativeAmounts` |
| ثبت فرمول و تعریف قلم پیش‌ساخته | در انتظار | در انتظار | `BlendFormula.Create`، `BlendIngredient.FromItem` و `CatalogItemSpecification.PremadeBlend` | در انتظار؛ مصرف اجزا و ماندهٔ مستقل در Inventory | `FormulaSupportsCustomOrdersAndAnIndependentlyIdentifiedPremadeItem` |

## فهرست فایل‌ها و نمادها

| لایه / نقش | مسیر فایل | نماد | کاربرد |
|---|---|---|---|
| Core / قلم و قیمت | `Core.Catalog/Entities/CatalogItem.cs` | `CatalogItem`، `ReplacementPriceChange` | شناسه، وضعیت، تغییر واحد و قیمت، تاریخچه و سیاست حذف |
| Core / مشخصات و مقدار | `Core.Catalog/ValueObjects/CatalogItemSpecification.cs`، `Core.Catalog/ValueObjects/CatalogQuantity.cs` | `CatalogItemSpecification`، `CatalogQuantity` | نوع قلم و مشخصات لازم؛ تعداد صحیح و میلی‌لیتر تا سه اعشار |
| Core / دسته‌بندی | `Core.Catalog/Entities/CatalogCategoryTree.cs` | `CatalogCategoryTree`، `CatalogCategory` | درخت اولیه، ساختار معتبر و دستهٔ نهایی |
| Core / هویت تجاری | `Core.Catalog/Services/CatalogItemPolicy.cs` | `CatalogItemPolicy` | تولید کد، یکتایی و تطابق دقیق روی وضعیت اقلام داده‌شده |
| Core / عطر مرجع | `Core.Catalog/Entities/FragranceProfile.cs`، `Core.Catalog/ValueObjects/FragranceData.cs` | `FragranceProfile`، `FragranceSource`، `FragranceDetails` | تعریف محلی، نگهداری دادهٔ واردشده و شرایط استفاده توسط دستیار |
| Core / محصول عمومی | `Core.Catalog/Entities/ProductProfile.cs` | `ProductProfile` | هویت مشترک نام/برند/مدل و تطابق پروفایل |
| Core / فرمول | `Core.Catalog/Entities/BlendFormula.cs` | `BlendFormula`، `BlendIngredient` | فرمول قابل استفادهٔ مجدد و ارجاع به اقلام مصرفی |
| آزمون | `tests/Core.UnitTests/Catalog/CatalogDomainTests.cs` | `CatalogDomainTests` | ۱۲ آزمون مستقل دامنه؛ قیمت و تاریخچه با `Money` ریالی |

## Stage 2B — ثبت گروهی v0.1

| سناریو | Command/Query و Handler | Port / adapter | آزمون |
|---|---|---|---|
| مرجع و جزئیات | `SearchReferenceFragrancesQuery`، `GetReferenceFragranceDetailsQuery`، `GetCatalogImageQuery` → `CatalogQueryHandlers` | `IReferenceFragranceReader` و `ICatalogImageReader` → `InMemoryReferenceFragranceReader`؛ fallback تصویر | `SharedCatalogDraftAndOpeningAreAtomicAndRetryDoesNotDuplicate` |
| هویت و ثبت | `CheckInitialStockCardQuery`، `CommitInitialStockBatchCommand` → `InitialStockWorkflows` / `InitialStockBatchResult` | `ICatalogInventoryTransaction` → `InMemoryCatalogRepository`؛ Core `CatalogItemPolicy` | هر دو آزمون `InitialStockWorkflowTests` |
| فهرست و شمارش | `GetStoreCatalogItemsQuery`، `GetCatalogCategoriesQuery` → `CatalogQueryHandlers` / `CatalogItemDto` | `ICatalogRepository` و `CatalogInventoryReader`؛ DI مشترک | `SharedCatalogDraftAndOpeningAreAtomicAndRetryDoesNotDuplicate` |

مسیرها: `Chabokyaar.Application/Modules/Catalog`، `Modules/Inventory/Services/InitialStockWorkflows.cs`، `DependencyInjection.cs` و `tests/Chabokyaar.Application.UnitTests/Inventory/InitialStockWorkflowTests.cs`.

## راستی‌آزمایی

- 2026-12-22: CAT-D10 تطبیق یافت؛ 76 تست Core و 17 تست Application موفق؛ build کل Solution صفر خطا و هشدار؛ رادار 102 قرارداد.

- `dotnet build Chabokyaar.slnx --no-restore --nologo`: بدون خطا و هشدار.
- `dotnet test tests/Core.UnitTests/Core.UnitTests.csproj --no-restore --nologo`: ۷۴ موفق، شامل ۱۲ تست Catalog؛ این پروژه جداگانه اجرا می‌شود.
- `dotnet test Chabokyaar.slnx --no-build --no-restore --nologo`: ۱۵ آزمون Application موفق.
- مدل Core هیچ فایل یا داده‌ای را وارد و ذخیره نمی‌کند و سند تولید، حرکت یا فروش ایجاد نمی‌کند. اتصال، ذخیره، کنترل همزمانی، گردش تولید/فروش و نمای UI در مرحله‌های مربوط طراحی می‌شوند.
## اتصال Stage 4 ثبت گروهی

- انتخابگر مرجع کارتی `ReferenceSelectorViewModel.ReloadAsync` از `SearchReferenceFragrancesQuery` و `GetCatalogImageQuery` استفاده می‌کند؛ نبود تصویر با آیکون نمایش داده می‌شود.

- `Chabokyaar.UI/Views/Inventory/InitialStockCardWindow.xaml` → `InitialStockCardViewModel.NextAsync/SaveAsync` → `GetCatalogCategoriesQuery`، `CheckInitialStockCardQuery` و `SaveInitialStockCardCommand`.
- `Chabokyaar.UI/Views/Inventory/ReferenceSelectorWindow.xaml` → `ReferenceSelectorViewModel.ReloadAsync/ChooseAsync` → `SearchReferenceFragrancesQuery` و `GetReferenceFragranceDetailsQuery`.
- ثبت نهایی از `InitialStockBatchViewModel.CommitAsync` با `CommitInitialStockBatchCommand`؛ وضعیت بازبینی در `../inventory/ui_delivery.md`.
