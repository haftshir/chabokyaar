# مرجع مونتاژ ChabokUI

مطالعهٔ این سند پیش از نوشتن XAML در Stage 3B الزامی است. Stage 2 برای انتخاب ظرف از جدول زیر و [موتور تصمیم UX](../architecture/UX_DECISION_ENGINE.md) استفاده می‌کند. کلیدهای منابع در [کاتالوگ منابع](resources-catalog.md) و ثبت Route در [راهنمای پوستهٔ WPF](wpf-shell-guide.md) آمده‌اند.

نما در `Chabokyaar.UI/Views/{ModuleName}/`، مدل نما در `Chabokyaar.UI/ViewModels/{ModuleName}/`؛ مثلاً `Views/Commerce/`. یک Route، یک View و یک ViewModel مستقل. در نمای دارای `x:Class`، code-behind از نوع همان پوسته ارث می‌برد. صفحات با `IUIModule` و `IPageRegistry` ثبت می‌شوند.

## انتخاب ظرف

| نیاز | ظرف | نمونه |
|---|---|---|
| فهرست فیلترپذیر و جدول عملیاتی، با یا بدون صفحه‌بندی و خلاصه | `PagedDataPageShell` | مدیریت انبار، کاردکس |
| دیدبانی، KPI، میان‌برها و ویجت‌های تحلیلی | `DashboardPageShell` | داشبورد مالی |
| کار تمام‌صفحه با سربرگ، اقلام و فوتر ثابت | `DocumentWorkspaceShell` | فاکتور، افتتاحیه، ویزارد چندمرحله‌ای |
| مرور پیوستهٔ درخت/فهرست سمت راست و جزئیات مستقل سمت چپ | `SplitMasterDetailShell` | کدینگ یا دسته‌بندی |
| فرم کوتاه متمرکز یا تصمیمی که کاربر باید پیش از ادامه بگیرد | `ShowModalAsync<TViewModel, TResult>` + `ModalDrawerFormShell` | انبارهای پیش‌فرض |
| جزئیات یا ویرایش سریع در کنار زمینهٔ صفحه | `ShowDrawerAsync<TViewModel, TResult>` + `ModalDrawerFormShell` | ویرایش انبار؛ کشو از لبهٔ چپ در RTL |
| کار عمیق با مسیر بازگشت مستقل | Subpage: Route مستقل و یکی از چهار پوسته بر اساس نوع کار | سند چندردیفه یا کاردکس تفصیلی |

## پراپرتی و Slot

`shell` = `clr-namespace:Chabokyaar.UI.Views.Shells`؛ `comp` = `clr-namespace:Chabokyaar.UI.Views.Components`.

- مشترک چهار پوسته: `Title`، `Subtitle`، `Breadcrumb`، `ShowBackButton`، `BackCommand`، `PrimaryActionText`، `PrimaryActionCommand`، `PrimaryActionIcon`، `SecondaryActionsContent`.
- مشترک فهرست، داشبورد و دوپنل: `IsBusy`، `IsEmpty`، `HasError`، `HasLoadedContent` (متصل به `Loaded`)، `Error`، `RetryCommand`، `EmptyTitle`، `EmptyMessage`، `EmptyIcon`، `EmptyActionText`، `EmptyActionCommand`، `SkeletonLayout`؛ `ViewState` فقط خواندنی. پوسته وضعیت را نمایش می‌دهد؛ Triggerهای صفحه را تکرار نکن. Retry پیش‌فرض به `RefreshCommand` متصل است.

| پوسته | API اختصاصی |
|---|---|
| `PagedDataPageShell` | `SummaryStripContent`، `FilterBarContent`، `DataContent`، `ShowPagination` (پیش‌فرض فعال؛ برای Query بدون صفحه‌بندی `False`) |
| `DashboardPageShell` | `KpiCardsContent`، `QuickActionsContent`، `MainWidgetsContent` |
| `DocumentWorkspaceShell` | `DocumentStatusText`، `DocumentStatusTone`، `DocumentStatusIcon`، `DocumentHeaderContent`، `DocumentLinesContent`، `StickyFooterSummaryContent`، `SaveDraftText`، `SaveDraftCommand`، `IsBusy`، `Error`. اکشن قطعی از `PrimaryActionCommand` می‌آید. این پوسته `StatePageShellBase` نیست؛ حالت‌های محتوایی اختصاصی سند را در Slot مربوط مدیریت کن. |
| `SplitMasterDetailShell` | `MasterContent`، `DetailContent`، `MasterWidth` از نوع `GridLength` |
| `ModalDrawerFormShell` | `Title`، `FormContent`، `Error`، `IsBusy`، `CancelCommand`، `PrimaryActionText`، `PrimaryActionCommand`. عنوان و انصراف از میزبان می‌آیند؛ `CancelCommand` را برای فرم hosted جایگزین نکن. |

| کامپوننت | API و کاربرد |
|---|---|
| `PageHeaderBar` | `Title`، `Subtitle`، `Breadcrumb`، `ShowBackButton`، `BackCommand`، `BackButtonStyle`، `SecondaryActions`، `PrimaryActionText`، `PrimaryActionCommand`، `PrimaryActionIcon`. پوسته خودش هدر را می‌سازد. |
| `FormField` | `Label`، `IsRequired`، `HintText`، `ErrorMessage`، `ShowValidationErrors`، `Field`؛ سازگاری با `HelpText` و `ErrorText`. حتماً کنترل را داخل **`<comp:FormField.Field>`** قرار بده؛ فرزند مستقیم محتوای قالب کنترل را بازنویسی می‌کند. |
| `SearchFilterBar` | `SearchText`، `SearchCommand`، `Placeholder`، `Filters`. Enter و پاک‌سازی فرمان را اجرا می‌کنند؛ برای Ctrl+F سطح صفحه، `FocusSearchCommand` را با هدف خود نوار متصل کن. |
| `NumericInputBox` / `MoneyNumericBox` | `Value` از نوع `decimal?`، `Unit`، `InputName`، `AllowFraction`، `AllowNegative`. جداکننده و ارقام، رفتار نمایشی هستند. |
| `LookupSelector` | `ItemsSource`، `SelectedItem`، `DisplayMemberPath`، `SearchText`، `Placeholder`، `QuickCreateCommand`، `QuickCreateText`؛ `FilteredItems` فقط خواندنی. در فرم عملیاتی مسیر تعریف سریع را فراهم کن. |
| `StatusBadge` | `Text`، `Icon`، `Tone`: `Neutral`، `Success`، `Warning`، `Danger`، `Info`. |
| `KpiStatCard` | `Title`، `Value` از نوع `decimal?`، `Unit`، `Subtitle`، `ValueFormat`. |
| `SummaryMetricStrip` | `ItemsSource` از `SummaryMetricItem(Title, Value, Unit, Subtitle, ValueFormat)`؛ فقط نگاشت نمایشی مقادیر Summary. |
| `EmptyStateView` | `Title`، `Message`، `Icon`، `PrimaryActionText`، `PrimaryActionCommand`؛ نام‌های قدیمی `ActionLabel` و `Action` همچنان معتبرند. |
| `ErrorStateBanner` | `What`، `Why`، `ActionHint`، `RetryCommand`. |
| `LoadingSkeletonView` | `IsBusy` و `Layout` با مقادیر `Table` و `Cards`. |
| `PaginationBar` | `PageNumber`، `PageSize`، `TotalCount`، `TotalPages`، `PageSizes`، `IsBusy`، `FirstPageCommand`، `PreviousPageCommand`، `NextPageCommand`، `LastPageCommand`، `ChangePageSizeCommand`. در پوستهٔ فهرست آن را دوباره درج نکن. |
| `PersianDatePicker` | `SelectedDate` از نوع `DateTime?`. |

در هر نما یا فرم یک CTA اصلی. رنگ Hex، `FontSize` عددی و Overlay دستی ممنوع. از `Text.PageTitle`، `Text.SectionTitle`، `Text.Body`، `Text.Caption`، `Text.TabularNumber` و `Button.Secondary/Subtle/Danger` برای ارائه استفاده کن. فوکوس، مسیر Tab و Esc را در اجرای WPF بررسی کن.

## قرارداد ViewModel

- پایهٔ مستقل: `PageViewModelBase` و `RunSafeAsync` با `PageError(What, Why, ActionHint)`. چهار وضعیت `IsBusy`، `IsEmpty`، `HasError` و `Loaded` را پوشش بده. سازندهٔ DI مستقیم و بخش `.DesignData.cs` جدا.
- صفحه‌بندی: `PagedPageViewModelBase<TItem>` با override متد `FetchPageAsync` یا `PagedPageViewModelBase<TItem, TSummary>` با `FetchPageWithSummaryAsync`. پایه `Items`، `Summary` (فقط حالت دوم)، وضعیت‌ها، `SearchTerm`، `SearchCommand`، `RefreshCommand` و فرمان‌های Pager را فراهم می‌کند. `ApplySortAsync` قلاب مرتب‌سازی است.
- مالک صفحه‌بندی: فضای نام `Chabokyaar.Application.Common`. `PageRequest(PageNumber=1, PageSize=25, SearchTerm=null, SortBy=null, SortDescending=false)` با `Skip` اعتبارسنجی‌شده؛ `PagedResult<TItem>(Items, TotalCount, PageNumber, PageSize)` با `TotalPages` و `HasPreviousPage/HasNextPage`. نسخهٔ `PagedResult<TItem, TSummary>` یک `Summary` اضافه می‌کند. جمع، مانده، مبلغ و مقادیر انبار از Application می‌آیند؛ UI صرفاً نمایش یا قالب‌بندی می‌کند.
- ناوبری: `INavigationAware` با `OnNavigatedToAsync` و `OnNavigatedFromAsync`؛ `INavigationAware<TIntent>.ApplyNavigationIntentAsync(TIntent)` برای دریافت Intent. از `NavigateToAsync<TIntent>(routeKey, intent)` و `GoBackAsync()` استفاده کن و فرم ویرایشی را با `IDirtyState.HasUnsavedChanges` و `UnsavedChangesDescription` محافظت کن.
- تعامل: `IInteractionService.ShowModalAsync` / `ShowDrawerAsync` با `(title, createViewModel, InteractionContentLayout.FormShell)`. شناسهٔ نوع ViewModel را به `DataTemplate` ضمنی در یک دیکشنری قابل‌دسترسی میزبان (مانند `WarehouseInteractionTemplates.xaml` در App) متصل کن. callback تکمیل را فقط پس از موفقیت صدا بزن؛ فراخواننده `IsAccepted` و `Value` را می‌خواند. فرم dirty از دکمهٔ بستن، انصراف یا Esc تحت محافظ میزبان است.
- ریسک: مطابق spec، `ConfirmMediumRiskAsync(title, summary)` برای خلاصهٔ اثر ثبت قطعی، `ConfirmHighRiskAsync(title, consequence, confirmationPhrase)` برای اقدام مخرب حساس و برای اقدام سبک بازخورد/Undo در صورت امکان.
- رفرش زنده: در سازنده `SubscribeSmartRefresh<TEvent>(events, matches)` را ثبت کن. پس از عملیات موفق `IModuleEventBus.Publish` کن. پایه رفرش را برای صفحهٔ فعال زمان‌بندی می‌کند و تغییرات صفحهٔ غیرفعال را در ورود بعدی می‌خواند.

## چهار نمونهٔ مونتاژ

نمونه‌ها اجزای قابل کپی هستند. نام‌های `LedgerRow`، `GetLedgerQuery`، شناسه‌ها و Commandهای دامنه را از spec و قراردادهای همان فیچر بگیر. در XAML واقعی `x:Class`، سازندهٔ طراحی، namespace ماژول و ثبت Route را کامل کن.

### ۱. کاردکس با Summary Strip

```xml
<shell:PagedDataPageShell xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                          xmlns:shell="clr-namespace:Chabokyaar.UI.Views.Shells"
                          xmlns:comp="clr-namespace:Chabokyaar.UI.Views.Components"
                          Title="کاردکس">
    <shell:PagedDataPageShell.SummaryStripContent>
        <comp:SummaryMetricStrip ItemsSource="{Binding Metrics}" />
    </shell:PagedDataPageShell.SummaryStripContent>
    <shell:PagedDataPageShell.FilterBarContent>
        <comp:SearchFilterBar SearchText="{Binding SearchTerm}" SearchCommand="{Binding SearchCommand}" />
    </shell:PagedDataPageShell.FilterBarContent>
    <shell:PagedDataPageShell.DataContent>
        <DataGrid ItemsSource="{Binding Items}" IsReadOnly="True" Style="{DynamicResource GridBase}" />
    </shell:PagedDataPageShell.DataContent>
</shell:PagedDataPageShell>
```

```csharp
public sealed class LedgerViewModel(
    IQueryHandler<GetLedgerQuery, PagedResult<LedgerRow, LedgerSummary>> query)
    : PagedPageViewModelBase<LedgerRow, LedgerSummary>
{
    public IReadOnlyList<SummaryMetricItem> Metrics => Summary is { } summary
        ? [new("مانده", summary.BalanceRials, "ریال")]
        : [];

    protected override Task<PagedResult<LedgerRow, LedgerSummary>> FetchPageWithSummaryAsync(
        PageRequest page, CancellationToken token) => query.HandleAsync(new(page), token);

    protected override void OnPropertyChanged(PropertyChangedEventArgs args)
    {
        base.OnPropertyChanged(args);
        if (args.PropertyName == nameof(Summary))
            OnPropertyChanged(nameof(Metrics));
    }
}
```

ستون‌ها را صریح تعریف کن و برای هر مبلغ `Text.TabularNumber` بگذار. Query مانده را برای دامنهٔ تعریف‌شده در spec برمی‌گرداند.

### ۲. فهرست عملیاتی، فرم میزبانی‌شده و رفرش زنده

```xml
<shell:PagedDataPageShell xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                          xmlns:shell="clr-namespace:Chabokyaar.UI.Views.Shells"
                          Title="انبارها" PrimaryActionText="تعریف انبار"
                          PrimaryActionCommand="{Binding OpenEditorCommand}">
    <shell:PagedDataPageShell.DataContent>
        <DataGrid ItemsSource="{Binding Items}" IsReadOnly="True" Style="{DynamicResource GridBase}" />
    </shell:PagedDataPageShell.DataContent>
</shell:PagedDataPageShell>
```

ریشهٔ `DataTemplate` ضمنی برای نوع Editor (با namespaceهای مشترک) چنین است:

```xml
<shell:ModalDrawerFormShell Error="{Binding Error}" IsBusy="{Binding IsBusy}"
                            PrimaryActionCommand="{Binding SaveCommand}">
    <shell:ModalDrawerFormShell.FormContent>
        <comp:FormField Label="نام انبار" IsRequired="True" ErrorMessage="{Binding NameError}"
                        ShowValidationErrors="{Binding ShowValidationErrors}">
            <comp:FormField.Field>
                <TextBox Text="{Binding Name, UpdateSourceTrigger=PropertyChanged}"
                         Style="{DynamicResource Input.Text}" AutomationProperties.Name="نام انبار" />
            </comp:FormField.Field>
        </comp:FormField>
    </shell:ModalDrawerFormShell.FormContent>
</shell:ModalDrawerFormShell>
```

```csharp
public sealed record WarehousesChanged;

public sealed partial class WarehousesViewModel : PagedPageViewModelBase<WarehouseRow>
{
    private readonly IQueryHandler<ListWarehousesQuery, PagedResult<WarehouseRow>> _query;
    private readonly ICommandHandler<SaveWarehouseCommand, InventoryResult<WarehouseDto>> _save;
    private readonly IInteractionService _interactions;
    private readonly IModuleEventBus _events;

    public WarehousesViewModel(
        IQueryHandler<ListWarehousesQuery, PagedResult<WarehouseRow>> query,
        ICommandHandler<SaveWarehouseCommand, InventoryResult<WarehouseDto>> save,
        IInteractionService interactions, IModuleEventBus events)
    {
        _query = query;
        _save = save;
        _interactions = interactions;
        _events = events;
        SubscribeSmartRefresh<WarehousesChanged>(events);
    }

    protected override Task<PagedResult<WarehouseRow>> FetchPageAsync(
        PageRequest page, CancellationToken token) => _query.HandleAsync(new(page), token);

    [RelayCommand]
    private async Task OpenEditorAsync()
    {
        var result = await _interactions.ShowDrawerAsync<WarehouseEditorViewModel, WarehouseDto>(
            "تعریف انبار", done => new WarehouseEditorViewModel(null, _save, done),
            InteractionContentLayout.FormShell);
        if (result.IsAccepted)
            _events.Publish(new WarehousesChanged());
    }
}
```

برای فرم متمرکز همین الگو را با `ShowModalAsync` به کار ببر. برای نمونهٔ واقعی غیرصفحه‌بندی‌شده، `WarehouseManagementView.xaml` و `WarehouseInteractionTemplates.xaml` را ببین.

### ۳. ناوبری با Intent

```xml
<shell:SplitMasterDetailShell xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                              xmlns:shell="clr-namespace:Chabokyaar.UI.Views.Shells"
                              Title="کالاها" PrimaryActionText="مشاهدهٔ کاردکس"
                              PrimaryActionCommand="{Binding OpenLedgerCommand}">
    <shell:SplitMasterDetailShell.MasterContent>
        <ListBox ItemsSource="{Binding Products}" SelectedItem="{Binding SelectedProduct}" />
    </shell:SplitMasterDetailShell.MasterContent>
    <shell:SplitMasterDetailShell.DetailContent>
        <TextBlock Text="{Binding SelectedProduct.Name}" Style="{DynamicResource Text.Body}" />
    </shell:SplitMasterDetailShell.DetailContent>
</shell:SplitMasterDetailShell>
```

```csharp
public sealed record LedgerIntent(Guid ProductId);

// در ViewModel مستقل مبدأ؛ navigation از DI دریافت می‌شود.
[RelayCommand]
private async Task OpenLedgerAsync()
{
    if (SelectedProduct is { } product)
        await navigation.NavigateToAsync("inventory/product-ledger", new LedgerIntent(product.Id));
}

// در ViewModel مستقل مقصد: INavigationAware<LedgerIntent>
public Task ApplyNavigationIntentAsync(LedgerIntent intent)
{
    _productId = intent.ProductId;
    return Task.CompletedTask;
}

public Task OnNavigatedToAsync() => LoadLedgerAsync(_productId);
```

برای مقصد صفحه‌بندی‌شده، ID را در Query متد Fetch اعمال کن. اگر Intent روی نمونهٔ قبلاً بارگذاری‌شده عوض می‌شود، مسیر رفرش مقصد را صریح مدیریت کن. Route مقصد و پوستهٔ کاردکس را مستقل ثبت کن.

### ۴. سند چندردیفه با فوتر چسبان

```xml
<shell:DocumentWorkspaceShell xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                               xmlns:shell="clr-namespace:Chabokyaar.UI.Views.Shells"
                               xmlns:comp="clr-namespace:Chabokyaar.UI.Views.Components"
                               Title="سند ورود" ShowBackButton="True" BackCommand="{Binding BackCommand}"
                               DocumentStatusText="{Binding StatusText}" DocumentStatusTone="{Binding StatusTone}"
                               SaveDraftCommand="{Binding SaveDraftCommand}"
                               PrimaryActionText="ثبت و قطعی‌سازی سند" PrimaryActionCommand="{Binding PostCommand}">
    <shell:DocumentWorkspaceShell.DocumentHeaderContent>
        <comp:FormField Label="تاریخ سند" IsRequired="True">
            <comp:FormField.Field>
                <comp:PersianDatePicker SelectedDate="{Binding DocumentDate, Mode=TwoWay}" />
            </comp:FormField.Field>
        </comp:FormField>
    </shell:DocumentWorkspaceShell.DocumentHeaderContent>
    <shell:DocumentWorkspaceShell.DocumentLinesContent>
        <DataGrid ItemsSource="{Binding Lines}" Style="{DynamicResource GridBase}" />
    </shell:DocumentWorkspaceShell.DocumentLinesContent>
    <shell:DocumentWorkspaceShell.StickyFooterSummaryContent>
        <comp:SummaryMetricStrip ItemsSource="{Binding Metrics}" />
    </shell:DocumentWorkspaceShell.StickyFooterSummaryContent>
</shell:DocumentWorkspaceShell>
```

```csharp
// در ViewModel سند: PageViewModelBase, IDirtyState
public bool HasUnsavedChanges => _draftChanged;
public string UnsavedChangesDescription => "تغییرات سند ذخیره نشده است.";

[RelayCommand]
private Task BackAsync() => navigation.GoBackAsync();

[RelayCommand]
private async Task PostAsync()
{
    if (!await interactions.ConfirmMediumRiskAsync("ثبت قطعی سند", Preview.ImpactSummary))
        return;

    await RunSafeAsync(PostAndApplyResultAsync, "سند ثبت نشد.", "ورودی‌ها را بررسی کنید.");
}
```

`Preview`، مبلغ فوتر و نتیجهٔ ثبت از Application می‌آیند. `SaveDraftCommand` و `PostAndApplyResultAsync` هرکدام Handler مستقیم خودشان را صدا می‌زنند و تنها پس از موفقیت وضعیت dirty را پاک می‌کنند.

## دروازهٔ Stage 3B

```text
python .agent/scripts/verify-chabok-ui.py
dotnet build Chabokyaar.UI/Chabokyaar.UI.csproj -nologo
```

ممیزی تمام XAMLهای `Views/{ModuleName}/` را بازگشتی پیدا می‌کند (به‌جز زیرساخت مشترک `Components` و `Shells`). allowlist فقط برای مسیر دقیق فایل‌های از قبل موجود است. `--strict` تمام فایل‌ها را بدون استثنا بررسی می‌کند؛ برای بررسی یک فایل قدیمی هنگام مهاجرت، مسیر آن را به اسکریپت بده. تشخیص Overlay مبتنی بر نشانه‌های XAML است؛ باز کردن فرم در اجرای WPF، بررسی ورودی، CTA، Tab و Esc همچنان لازم است.
