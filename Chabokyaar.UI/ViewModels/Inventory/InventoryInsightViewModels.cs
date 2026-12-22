using Chabokyaar.Application.Common;
using Chabokyaar.Application.Modules.Catalog.DTOs;
using Chabokyaar.Application.Modules.Catalog.Queries;
using Chabokyaar.Application.Modules.Inventory.DTOs;
using Chabokyaar.Application.Modules.Inventory.Queries;
using Chabokyaar.Application.Modules.Inventory.Commands;
using Chabokyaar.UI.Helpers;
using Chabokyaar.UI.Services;
using Chabokyaar.UI.ViewModels.Base;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Core.Inventory.Enums;
using System.Globalization;
using Chabokyaar.UI.Views.Inventory;

namespace Chabokyaar.UI.ViewModels.Inventory;

public record FilterChoice<T>(T Value, string Name);
public record LedgerSelection(Guid ProductId, Guid? WarehouseId);

public abstract partial class InventoryInsightViewModel : PageViewModelBase
{
    protected readonly InitialStockSession? Session;
    protected readonly INavigationService? Navigation;
    protected InventoryInsightViewModel() { }
    protected InventoryInsightViewModel(InitialStockSession session, INavigationService navigation)
    { Session = session; Navigation = navigation; }
    [ObservableProperty] private IReadOnlyList<FilterChoice<Guid?>> warehouses = [];
    [ObservableProperty] private Guid? warehouseId;
    [ObservableProperty] private string pageInput = "۱";
    [ObservableProperty] private string pageLabel = "";
    protected int Page = 1, Total, Size = 25;
    protected static T Require<T>(InventoryResult<T> result) =>
        result.Error is null && result.Value is not null ? result.Value : throw new InvalidOperationException(result.Error?.Message ?? "داده دریافت نشد.");
    protected async Task LoadWarehouses(CancellationToken token)
    {
        if (Warehouses.Count != 0) return;
        var items = Require(await Session!.Query<GetWarehousesQuery, InventoryResult<IReadOnlyList<WarehouseDto>>>(new(), token));
        var selected = WarehouseId;
        Warehouses = [new(null, "همهٔ انبارها"), .. items.Select(item => new FilterChoice<Guid?>(item.Id, item.Name))];
        WarehouseId = selected;
    }
    protected string WarehouseName(Guid? id) => id is null ? "—" : Warehouses.FirstOrDefault(item => item.Value == id)?.Name ?? "نامعلوم";
    protected void SetPage(int total, int page, int size)
    { Total = total; Page = page; Size = size; PageInput = Number(page); PageLabel = $"از {Number(Math.Max(1, (total + size - 1) / size))} — {Number(total)} مورد"; }
    public static string Number(decimal? value) => value is decimal number ? PersianDigits.ToFa(number.ToString("#,##0.###", CultureInfo.InvariantCulture)) : "—";
    public static string Unit(CatalogItemDto item) => item.Unit.ToString() == "Milliliter" ? "میلی‌لیتر" : "عدد";
    public static string AlertLabel(InventoryAlertProductDto item) => item.AlertKind == InventoryAlertKind.OutOfStock ? "ناموجود" : "کم‌موجودی";
    protected abstract Task LoadAsync(CancellationToken token);
    [RelayCommand] public Task ReloadAsync() => RunSafeAsync(async token =>
    {
        if (Session is null) return;
        await LoadWarehouses(token);
        await LoadAsync(token);
        }, "خواندن اطلاعات ناموفق بود.", "دوباره تلاش کنید.");
    [RelayCommand] private Task ApplyAsync() { Page = 1; return ReloadAsync(); }
    [RelayCommand] private Task NextAsync() { if (Page * Size < Total) Page++; return ReloadAsync(); }
    [RelayCommand] private Task PreviousAsync() { if (Page > 1) Page--; return ReloadAsync(); }
    [RelayCommand] private Task GoToPageAsync()
    { if (int.TryParse(PersianDigits.ToEn(PageInput), out var target)) Page = Math.Clamp(target, 1, Math.Max(1, (Total + Size - 1) / Size)); return ReloadAsync(); }
    [RelayCommand] private void Back() => Navigation?.GoBack();
}

public partial class StockLedgerViewModel : InventoryInsightViewModel
{
    [ObservableProperty] private IReadOnlyList<CatalogItemDto> products = [];
    [ObservableProperty] private Guid? productId;
    [ObservableProperty] private DateTime? from;
    [ObservableProperty] private DateTime? to;
    [ObservableProperty] private StockMovementKind? kind;
    [ObservableProperty] private IReadOnlyList<LedgerRow> rows = [];
    [ObservableProperty] private string notice = "";
    public IReadOnlyList<FilterChoice<StockMovementKind?>> Kinds { get; } =
        [new(null, "همه انواع"), .. Enum.GetValues<StockMovementKind>().Select(value => new FilterChoice<StockMovementKind?>(value, KindLabel(value)))];
    public StockLedgerViewModel() { }
    public StockLedgerViewModel(InitialStockSession session, INavigationService navigation) : base(session, navigation)
    {
        if (session.LedgerOrigin is { } origin) { ProductId = origin.ProductId; WarehouseId = origin.WarehouseId; session.LedgerOrigin = null; }
    }
    protected override async Task LoadAsync(CancellationToken token)
    {
        if (Products.Count == 0)
        {
            var selected = ProductId; var items = new List<CatalogItemDto>();
            for (int page = 1; ; page++)
            {
                var result = await Session!.Query<GetStoreCatalogItemsQuery, PagedResult<CatalogItemDto>>(new(PageNumber: page, PageSize: 200), token);
                items.AddRange(result.Items);
                if (items.Count >= result.TotalCount || result.Items.Count == 0) break;
            }
            token.ThrowIfCancellationRequested(); Products = items; ProductId = selected ?? items.FirstOrDefault()?.Id;
        }
        if (ProductId is not Guid id) { Rows = []; IsEmpty = true; SetPage(0, 1, 25); return; }
        var data = Require(await Session!.Query<GetStockMovementsQuery, InventoryResult<PagedResult<MovementDto>>>(new(id, WarehouseId, Page, 25,
            From is DateTime start ? new DateTimeOffset(start.Date) : null,
            To is DateTime end ? new DateTimeOffset(end.Date.AddDays(1).AddTicks(-1)) : null, Kind), token));
        token.ThrowIfCancellationRequested();
        Rows = data.Items.Select(item => new LedgerRow(item, WarehouseName(item.WarehouseSourceId), WarehouseName(item.WarehouseDestinationId))).ToArray();
        IsEmpty = Rows.Count == 0; SetPage(data.TotalCount, data.PageNumber, data.PageSize);
    }
    [RelayCommand] private async Task ReverseAsync(LedgerRow? row)
    {
        if (Session is null || row is null || !row.CanReverse || !Loaded) return;
        using var editor = new TransferReversalViewModel(Session, row, Products.FirstOrDefault(item => item.Id == row.Source.ProductId)?.Name ?? "");
        await editor.LoadBalanceAsync();
        var window = new TransferReversalWindow { DataContext = editor, Owner = System.Windows.Application.Current.MainWindow };
        if (window.ShowDialog() == true) { Notice = "سند معکوس ثبت شد."; await ReloadAsync(); }
    }
    internal static string KindLabel(StockMovementKind kind) => kind switch
    {
        StockMovementKind.Opening => "افتتاحیه", StockMovementKind.Purchase => "خرید", StockMovementKind.Sale => "فروش",
        StockMovementKind.Transfer => "انتقال", StockMovementKind.Loss => "ضایعات", StockMovementKind.CountSurplus => "اضافه شمارش",
        StockMovementKind.CountShortage => "کسری شمارش", StockMovementKind.CustomerReturn => "برگشت مشتری",
        StockMovementKind.SupplierReturn => "برگشت خرید", _ => "اصلاح"
    };
}
public sealed record LedgerRow(MovementDto Source, string Origin, string Destination)
{
    public string Date => PersianDigits.ToFa(Source.PostedAt.LocalDateTime.ToString("yyyy/MM/dd", new CultureInfo("fa-IR")));
    public string Kind => StockLedgerViewModel.KindLabel(Source.Kind);
    public string Quantity => InventoryInsightViewModel.Number(Source.Quantity);
    public string Cost => InventoryInsightViewModel.Number(Source.UnitCostTomans);
    public string Balance => InventoryInsightViewModel.Number(Source.BalanceAfter);
    public bool CanReverse => Source.Kind == StockMovementKind.Transfer && Source.ReversesMovementId is null && Source.RemainingTransferReversalQuantity > 0;
    public string Status => Source.ReversesMovementId is not null ? "سند معکوس" : Source.ReversalStatus.ToString() switch
    { "Partial" or "PartiallyReversed" => "برگشت جزئی", "Full" or "FullyReversed" => "برگشت کامل", _ => "قطعی" };
}
public partial class TransferReversalViewModel : PageViewModelBase, IDirtyState
{
    private readonly InitialStockSession _session;
    private readonly Guid _documentId = Guid.NewGuid();
    private readonly LedgerRow _row;
    [ObservableProperty] private string quantity = "";
    [ObservableProperty] private string message = "";
    [ObservableProperty] private string destinationBalance = "—";
    public string Title { get; }
    public string Summary => $"اصل: {_row.Date} · مقدار {_row.Quantity} · از {_row.Destination} به {_row.Origin}";
    public string Limit => $"مقدار برگشت‌پذیر: {InventoryInsightViewModel.Number(_row.Source.RemainingTransferReversalQuantity)}";
    public bool HasUnsavedChanges => !string.IsNullOrWhiteSpace(Quantity) && !Committed;
    public string UnsavedChangesDescription => "مقدار برگشت وارد شده است.";
    public bool Committed { get; private set; }
    public event Action? Completed;
    public TransferReversalViewModel(InitialStockSession session, LedgerRow row, string name) { _session = session; _row = row; Title = $"برگشت انتقال {name}"; }
    public Task LoadBalanceAsync() => RunSafeAsync(async token =>
    {
        var result = await _session.Query<GetInventoryBalancesQuery, InventoryResult<PagedResult<InventoryBalanceDto>>>(
            new(_row.Source.WarehouseDestinationId, _row.Source.ProductId), token);
        if (result.Error is not null || result.Value is null) throw new InvalidOperationException(result.Error?.Message);
        DestinationBalance = InventoryInsightViewModel.Number(result.Value.Items.FirstOrDefault()?.Quantity ?? 0);
    }, "خواندن موجودی مقصد ناموفق بود.", "ثبت سند موجودی را دوباره بررسی می‌کند.");
    [RelayCommand] private Task SaveAsync() => RunSafeAsync(async token =>
    {
        Message = "";
        if (!decimal.TryParse(PersianDigits.ToEn(Quantity).Replace("٬", "").Replace("٫", "."), NumberStyles.Number, CultureInfo.InvariantCulture, out var amount))
        { Message = "مقدار برگشت را وارد کنید."; return; }
        var saved = await _session.Command<SaveTransferReversalDraftCommand, InventoryResult<StockDocumentDto>>(new(_documentId, _row.Source.Id, amount), token);
        if (saved.Error is not null) { Message = saved.Error.Message; return; }
        var posted = await _session.Command<PostTransferReversalCommand, InventoryResult<StockDocumentDto>>(new(_documentId), token);
        if (posted.Error is not null) { Message = posted.Error.Message; return; }
        Committed = true; Completed?.Invoke();
    }, "ثبت سند انجام نشد.", "دوباره تلاش کنید.");
}
public partial class ReplacementReportViewModel : InventoryInsightViewModel
{
    [ObservableProperty] private string types = "—";
    [ObservableProperty] private string value = "—";
    [ObservableProperty] private string counted = "—";
    [ObservableProperty] private string weighed = "—";
    [ObservableProperty] private string missing = "";
    public ReplacementReportViewModel() { }
    public ReplacementReportViewModel(InitialStockSession session, INavigationService navigation) : base(session, navigation) { }
    protected override async Task LoadAsync(CancellationToken token)
    {
        var report = Require(await Session!.Query<GetReplacementReportQuery, InventoryResult<ReplacementReportDto>>(new(WarehouseId), token));
        token.ThrowIfCancellationRequested();
        Types = Number(report.ProductTypes); Value = Number(report.PricedValueTomans);
        Counted = Number(report.AmountsByUnit.GetValueOrDefault(StockUnit.Counted));
        Weighed = Number(report.AmountsByUnit.GetValueOrDefault(StockUnit.Weighed));
        Missing = $"{Number(report.UnpricedProducts.Count)} قلم فاقد قیمت جایگزینی در مبلغ کل لحاظ نشده‌اند.";
        IsEmpty = report.ProductTypes == 0;
    }
}
public partial class InventoryAlertsViewModel : InventoryInsightViewModel
{
    [ObservableProperty] private string search = "";
    [ObservableProperty] private Guid? categoryId;
    [ObservableProperty] private IReadOnlyList<FilterChoice<Guid?>> categories = [];
    [ObservableProperty] private IReadOnlyList<AlertRow> rows = [];
    private readonly Debouncer _debouncer = new(TimeSpan.FromMilliseconds(280));
    public InventoryAlertsViewModel() { }
    public InventoryAlertsViewModel(InitialStockSession session, INavigationService navigation) : base(session, navigation) { }
    partial void OnSearchChanged(string value) { Page = 1; if (Session is not null) _debouncer.Invoke(() => _ = ReloadAsync()); }
    protected override async Task LoadAsync(CancellationToken token)
    {
        if (Categories.Count == 0)
        {
            var categories = await Session!.Query<GetCatalogCategoriesQuery, IReadOnlyList<CatalogCategoryDto>>(new(), token);
            Categories = [new(null, "همه دسته‌ها"), .. categories.Select(item => new FilterChoice<Guid?>(item.Id, item.Name))];
        }
        var data = Require(await Session!.Query<GetInventoryAlertProductsQuery, InventoryResult<PagedResult<InventoryAlertProductDto>>>(new(PageNumber: Page, SearchTerm: Search, CategoryId: CategoryId, WarehouseId: WarehouseId), token));
        token.ThrowIfCancellationRequested(); Rows = data.Items.Select(item => new AlertRow(item)).ToArray();
        IsEmpty = Rows.Count == 0; SetPage(data.TotalCount, data.PageNumber, data.PageSize);
    }
    [RelayCommand] private void Ledger(AlertRow? row)
    { if (row is null || Session is null) return; Session.LedgerOrigin = new(row.Source.Item.Id, WarehouseId); Navigation?.NavigateToPage("inventory", "ledger"); }
}
public sealed record AlertRow(InventoryAlertProductDto Source)
{
    public string Name => Source.Item.Name;
    public string Category => Source.CategoryPath;
    public string Unit => InventoryInsightViewModel.Unit(Source.Item);
    public string Total => InventoryInsightViewModel.Number(Source.TotalQuantity);
    public string Threshold => InventoryInsightViewModel.Number(Source.EffectiveThreshold);
    public string Balances => string.Join(" · ", Source.WarehouseBalances.Select(item => $"{item.WarehouseName}: {InventoryInsightViewModel.Number(item.Quantity)}"));
    public string Status => InventoryInsightViewModel.AlertLabel(Source);
}

