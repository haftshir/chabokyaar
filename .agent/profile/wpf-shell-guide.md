# راهنمای توسعهٔ پوسته و ماژول‌ها در WPF .NET 9 (`wpf-shell-guide.md`)

این سند، قوانین اختصاصی پروژهٔ `Chabokyaar.UI` را برای ساخت ماژول‌ها، صفحات، ViewModelها و کامپوننت‌ها مشخص می‌کند.

پیش از نوشتن XAML در Stage 3B، [کاتالوگ الزامی مونتاژ ChabokUI](chabok-ui-catalog.md) را بخوان. فایل‌های فیچر در `Views/{ModuleName}/` و `ViewModels/{ModuleName}/` قرار می‌گیرند.

---

## ۱. مشخصات فنی پروژه

- **TargetFramework:** `net9.0-windows` (`<UseWPF>true</UseWPF>`, `<EnableWindowsTargeting>true</EnableWindowsTargeting>`)
- **فضای نام ریشه:** `Chabokyaar.UI`
- **وابستگی‌های هسته:** `CommunityToolkit.Mvvm` (`8.4.0`) و `Microsoft.Extensions.DependencyInjection` (`9.0.0`)
- **جهت‌گیری پایه:** راست‌به‌چپ (`FlowDirection="RightToLeft"`) در پنجرهٔ اصلی؛ کنترل‌های خاص LTR (مانند کد انگلیسی، ایمیل، مسیر فایل) باید صریحاً `FlowDirection="LeftToRight"` بگیرند.

---

## ۲. ثبت ماژولار صفحات (`IUIModule` و `IPageRegistry`)

برای جلوگیری از تبدیل شدن `MainViewModel` و `App.xaml` به God-Class، هر ماژول دامنه با یک کلاس پیاده‌ساز `IUIModule` ثبت می‌شود:

```csharp
using Chabokyaar.UI.Abstractions;
using Chabokyaar.UI.Models;
using Chabokyaar.UI.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Chabokyaar.UI.Modules.Sales;

public sealed class SalesModule : IUIModule
{
    public string ModuleKey => "sales";

    public void RegisterServices(IServiceCollection services)
    {
        services.AddTransient<InvoicesListViewModel>();
        services.AddTransient<InvoiceEditViewModel>();
    }

    public void RegisterPages(IPageRegistry registry)
    {
        // قفل شناختی میلر: حداکثر ۵ ماژول اصلی در سایدبار و ۵ تا ۷ زیرصفحه در هر ماژول
        registry.RegisterModule(new ModuleDescriptor(
            Key: "sales",
            Title: "فروش و سفارش‌ها",
            IconResourceKey: "Icon.Sales",
            Order: 10));

        registry.RegisterPage(new PageDescriptor(
            RouteKey: "sales/invoices",
            ModuleKey: "sales",
            Title: "فاکتورهای فروش",
            Subtitle: "مدیریت، جستجو و صدور فاکتور",
            IconResourceKey: "Icon.Sales",
            ViewModelType: typeof(InvoicesListViewModel),
            ViewType: typeof(InvoicesListView),
            ShowInSidebar: true,
            SearchKeywords: "فاکتور فروش صورتحساب مشتری"));

        registry.RegisterPage(new PageDescriptor(
            RouteKey: "sales/invoice-edit",
            ModuleKey: "sales",
            Title: "ثبت فاکتور جدید",
            Subtitle: "تکمیل اقلام و نهایی‌سازی سند",
            IconResourceKey: "Icon.Plus",
            ViewModelType: typeof(InvoiceEditViewModel),
            ViewType: typeof(InvoiceEditView),
            ShowInSidebar: false, // صفحهٔ فرعی؛ از لیست یا Ctrl+K باز می‌شود
            SearchKeywords: "ثبت صدور فاکتور جدید"));
    }
}
```

### مزایای خودکار ثبت در `IPageRegistry`
1. آیتم‌های دارای `ShowInSidebar = true` به‌طور خودکار در سایدبار پوسته قرار می‌گیرند.
2. تمام صفحات به‌صورت خودکار در **`CommandPaletteService` (`Ctrl+K` / `F2`)** قابل جستجو می‌شوند.
3. نگاشت `ViewModelType -> ViewType` به‌صورت داینامیک در پوسته Resolve می‌شود (بدون نیاز به دست زدن به `App.xaml`).
4. ناوبری بین صفحات فقط با کلید مسیر انجام می‌شود: `_navigation.NavigateToPage("sales", "invoice-edit", parameter)` یا `NavigateAsync("sales/invoice-edit", parameter)`.

---

## ۳. استاندارد نوشتن `ViewModel` بر پایهٔ `PageViewModelBase`

تمام ViewModelهای صفحات باید از `PageViewModelBase` ارث‌بری کنند تا رفتار بارگذاری، خطاهای سه‌بخشی و آزادسازی منابع (`IDisposable`) یکدست باشد:

```csharp
using Chabokyaar.UI.Abstractions;
using Chabokyaar.UI.Helpers;
using Chabokyaar.UI.Services;
using Chabokyaar.UI.ViewModels.Base;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Chabokyaar.UI.ViewModels.Sales;

public partial class InvoicesListViewModel : PageViewModelBase
{
    private readonly IQueryHandler<GetInvoicesQuery, IReadOnlyList<InvoiceRowDto>>? _getInvoices;
    private readonly INavigationService? _navigation;
    private readonly Debouncer _searchDebouncer = new();

    public RangeObservableCollection<InvoiceRowDto> Items { get; } = new();

    [ObservableProperty] private string searchQuery = "";

    // ۱) سازندهٔ بدون پارامتر الزامی برای XAML Designer و پیش‌نمایش بدون بک‌اند
    public InvoicesListViewModel()
    {
        if (DesignMode.IsInDesign)
            LoadDesignData();
    }

    // ۲) سازندهٔ DI (حداکثر ۴ تا ۵ وابستگی)
    public InvoicesListViewModel(
        IQueryHandler<GetInvoicesQuery, IReadOnlyList<InvoiceRowDto>> getInvoices,
        INavigationService navigation,
        IModuleEventBus eventBus)
    {
        _getInvoices = getInvoices;
        _navigation = navigation;

        // اشتراک امن بدون Memory Leak (در Dispose خودکار آزاد می‌شود)
        TrackSubscription(eventBus.SubscribeDisposable<InvoiceSavedEvent>(_ => _ = RefreshAsync()));
    }

    partial void OnSearchQueryChanged(string value)
        => _searchDebouncer.Debounce(280, () => _ = RefreshAsync());

    [RelayCommand]
    public async Task RefreshAsync()
    {
        await RunSafeAsync(async ct =>
        {
            if (_getInvoices is null)
            {
                LoadDesignData();
                IsEmpty = Items.Count == 0;
                return;
            }

            var rows = await _getInvoices.HandleAsync(new GetInvoicesQuery(SearchQuery), ct);
            Items.ReplaceAll(rows);
            IsEmpty = Items.Count == 0;
        },
        errorWhat: "بارگذاری فهرست فاکتورها انجام نشد.",
        errorActionHint: "اتصال سرویس داده را بررسی کنید و دکمهٔ تلاش مجدد را بزنید.");
    }

    partial void LoadDesignData();
}
```

### قانون طلایی استارت‌آپ بدون چرخهٔ وابستگی (No Circular DI)
- سازندهٔ `MainViewModel` **هرگز** نباید در حین ساخته شدن، صفحه‌ای را از `IServiceProvider` درخواست کند که سازنده‌اش `INavigationService` می‌خواهد.
- بارگذاری صفحهٔ خانه/پیشخوان همیشه پس از اتمام ساخت `MainViewModel` از طریق متد `mainVm.Initialize()` در `App.xaml.cs` انجام می‌شود.

---

## ۴. محافظت از فرم‌ها، Toast و تأیید متناسب با خطر

1. **فرم‌های دارای تغییر (`IDirtyState` و `IDraftable`):**
   - هر فرم ویرایشی باید `IDirtyState` را پیاده‌سازی کند. به محض تغییر هر فیلد توسط کاربر، `HasUnsavedChanges = true` شود تا اگر کاربر خواست صفحه را عوض کند، `UnsavedChangesDialog` جلوی سوختن اطلاعات را بگیرد.
   - برای فرم‌های طولانی، `IDraftable` و `IDraftService` را متصل کن تا کاربر بتواند فرم نیمه‌کاره را پیش‌نویس کند.
2. **عملیات کم‌خطر (`IToastService` با Undo):**
   - برای بایگانی، تغییر وضعیت سریع یا حذف قابل بازگشت، دیالوگ باز نکن؛ عملیات را انجام بده و با `_toast.ShowSuccess("آیتم بایگانی شد.", undoAction: ...)` امکان واگرد فوری بده.
3. **عملیات متوسط و پرخطر (`IConfirmationService`):**
   - سطح متوسط (`ConfirmMediumRiskAsync`): خلاصهٔ روشن + تأیید.
   - سطح زیاد (`ConfirmHighRiskAsync`): توضیح پیامد برگشت‌ناپذیر + الزام به تایپ عبارت تأیید در `RiskConfirmDialog`.

---

## ۵. استاندارد فایل‌های `*.DesignData.cs` و mبدل‌های فارسی

- برای هر صفحهٔ اصلی یک فایل همنام `partial` با پسوند `.DesignData.cs` بساز و متد `partial void LoadDesignData()` را با ۳ تا ۵ رکورد واقع‌گرایانهٔ فارسی پر کن.
- در جداول و کارت‌های مالی:
  - برای نمایش اعداد فارسی از مبدل `{StaticResource PersianNumber}` (یا `PersianDigits.ToPersian`) استفاده کن.
  - استایل `TextBlock` ارقام مالی حتماً `{StaticResource Text.TabularNumber}` باشد.
  - برای انتخاب تاریخ شمسی از کامپوننت آمادهٔ `<comp:PersianDatePicker SelectedDate="{Binding ...}" />` در `Chabokyaar.UI.Views.Components` استفاده کن.

## ۶. کامپوننت‌های پایهٔ ChabokUI

- در `FormField` محتوا را در `Field`، راهنما را در `HintText` و پیام اعتبارسنجی را در `ErrorMessage` بگذار. برای نمایش خطاهای فیلدهای دست‌نخورده پس از تلاش برای ثبت، `ShowValidationErrors` را به وضعیت ثبت فرم متصل کن. `HelpText` و `ErrorText` برای نماهای فعلی پشتیبانی می‌شوند.
- در `SearchFilterBar`، `SearchText` و `SearchCommand` را به ViewModel متصل کن؛ Enter و پاک‌کردن، فرمان را اجرا می‌کنند. برای `Ctrl+F` در سطح صفحه، `FocusSearchCommand` را با هدف همان نوار ثبت کن. در `LookupSelector` فهرست و `SelectedItem` را وصل کن و برای تعریف سریع از `QuickCreateCommand` استفاده کن.
- `NumericInputBox.Value` و `MoneyNumericBox.Value` را به مقدار `decimal?` متصل کن. `Unit` فقط برچسب نمایشی است؛ نمایش «تومان» تبدیل مبلغ انجام نمی‌دهد.
- `LoadingSkeletonView.IsBusy`، `EmptyStateView.Visibility` و سه بخش `ErrorStateBanner` را به وضعیت صفحه متصل کن. برای شاخص‌ها، مقدار آمادهٔ Application را به `KpiStatCard` یا فهرست `SummaryMetricItem` بده؛ `ValueFormat` فقط شکل نمایش عدد را تعیین می‌کند.
- `PaginationBar` به `PageNumber`، `PageSize`، `TotalCount`، `TotalPages`، `IsBusy` و فرمان‌های `FirstPageCommand`، `PreviousPageCommand`، `NextPageCommand`، `LastPageCommand` و `ChangePageSizeCommand` در `PagedPageViewModelBase` وصل می‌شود. اکشن اصلی صفحه را فقط در `PageHeaderBar.PrimaryActionCommand` قرار بده و برای `SecondaryActions` از استایل‌های ثانویه استفاده کن.

## ۷. پوسته‌های آمادهٔ صفحه

پوسته‌ها در `Chabokyaar.UI.Views.Shells` هستند و مستقیماً ریشهٔ XAML نما می‌شوند. کلاس code-behind از نوع همان ریشه ارث می‌برد. پراپرتی‌های هدر روی خود پوسته قرار دارند و Slot هدر برای اکشن ثانویه `SecondaryActionsContent` است.

- `PagedDataPageShell`: `SummaryStripContent`، `FilterBarContent`، `DataContent`. صفحه‌بندی از DataContext خوانده می‌شود؛ برای فهرست بدون صفحه‌بندی `ShowPagination="False"` بگذار.
- `DashboardPageShell`: `KpiCardsContent`، `QuickActionsContent`، `MainWidgetsContent`.
- `DocumentWorkspaceShell`: `DocumentHeaderContent`، `DocumentLinesContent`، `StickyFooterSummaryContent`. جدول اقلام در Slot میانی اسکرول خودش را دارد. جمع‌های آماده را با `SummaryMetricStrip` در فوتر بگذار و دکمه‌ها را به `SaveDraftCommand` و `PrimaryActionCommand` وصل کن. فرمان بازگشت پیش‌فرض، فرمان ناوبری پوستهٔ اصلی است.
- `SplitMasterDetailShell`: `MasterContent` و `DetailContent`.
- `ModalDrawerFormShell`: `FormContent`، `Error` و `PrimaryActionCommand`. برای میزبانی از `InteractionContentLayout.FormShell` استفاده کن تا فرمان بستن و انصراف از میزبان و محافظ تغییرات عبور کند.

برای پوسته‌های لیست، داشبورد و دوپنلی، `IsBusy`، `IsEmpty`، `HasError`، `Error`، `Loaded` و `RefreshCommand` از DataContext خوانده می‌شوند. `HasLoadedContent` نام پراپرتی نمایشی متناظر با `Loaded` است.
