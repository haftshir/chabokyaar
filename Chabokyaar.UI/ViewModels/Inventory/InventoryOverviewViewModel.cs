using Chabokyaar.Application.Common;
using Chabokyaar.Application.Abstractions;
using Chabokyaar.Application.Modules.Catalog.Commands;
using Chabokyaar.Application.Modules.Catalog.DTOs;
using Chabokyaar.Application.Modules.Catalog.Queries;
using Chabokyaar.Application.Modules.Inventory.DTOs;
using Chabokyaar.Application.Modules.Inventory.Queries;
using Chabokyaar.UI.Helpers;
using Chabokyaar.UI.Services;
using Chabokyaar.UI.ViewModels.Base;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Chabokyaar.UI.Views.Inventory;
using System.ComponentModel;
namespace Chabokyaar.UI.ViewModels.Inventory;

public partial class InventoryOverviewViewModel : PageViewModelBase
{
    private readonly InitialStockSession? _session;
    private readonly INavigationService? _navigation;
    private readonly IInteractionService? _interaction;
    private readonly ICommandHandler<SetReplacementPriceCommand, InventoryResult<CatalogItemDto>>? _setReplacementPrice;
    private readonly Debouncer _debouncer = new(TimeSpan.FromMilliseconds(280));
    [ObservableProperty] private string search = "";
    [ObservableProperty] private string brand = "";
    [ObservableProperty] private CatalogCategoryDto? category;
    private static readonly WarehouseDto AllWarehouses = new(Guid.Empty, "", "همهٔ انبارها", null, false);
    [ObservableProperty] private WarehouseDto? warehouseFilter = AllWarehouses;
    [ObservableProperty] private IReadOnlyList<CatalogCategoryDto> categories = [];
    [ObservableProperty] private IReadOnlyList<WarehouseDto> warehouses = [];
    [ObservableProperty] private IReadOnlyList<string> brands = [];
    public IReadOnlyList<WarehouseDto> WarehouseFilters => [AllWarehouses, .. Warehouses];
    public WarehouseDto? Warehouse => WarehouseFilter is { Id: var id } && id != Guid.Empty ? WarehouseFilter : null;
    private bool _brandsLoaded;
    [ObservableProperty] private IReadOnlyList<InventoryRow> rows = [];
    [ObservableProperty] private string pageLabel = "";
    [ObservableProperty] private string pageInput = "۱";
    private int _page = 1, _total;
    public InventoryOverviewViewModel() { LoadDesignData(); }
    partial void LoadDesignData();
    public InventoryOverviewViewModel(InitialStockSession session, INavigationService navigation,
        IInteractionService interaction,
        ICommandHandler<SetReplacementPriceCommand, InventoryResult<CatalogItemDto>> setReplacementPrice)
    {
        _session = session;
        _navigation = navigation;
        _interaction = interaction;
        _setReplacementPrice = setReplacementPrice;
    }

    public async Task OpenReplacementPriceAsync(InventoryRow row)
    {
        if (_interaction is null || _setReplacementPrice is null || IsBusy || !Loaded)
            return;

        var result = await _interaction.ShowModalAsync<ReplacementPriceEditorViewModel, CatalogItemDto>(
            "تعیین قیمت جایگزینی",
            complete => new ReplacementPriceEditorViewModel(row.Source.Item, _setReplacementPrice, complete),
            InteractionContentLayout.FormShell);
        if (result.IsAccepted)
            await ReloadAsync();
    }
    [RelayCommand] private void Ledger(InventoryRow? row)
    {
        if (_session is null || row is null) return;
        _session.LedgerOrigin = new(row.Source.Item.Id, Warehouse?.Id);
        _navigation?.NavigateToPage("inventory", "ledger");
    }
    partial void OnSearchChanged(string value) => Filter();
    partial void OnBrandChanged(string value) => Filter();
    partial void OnCategoryChanged(CatalogCategoryDto? value) => Filter();
    partial void OnWarehouseFilterChanged(WarehouseDto? value) { OnPropertyChanged(nameof(Warehouse)); Filter(); }
    partial void OnWarehousesChanged(IReadOnlyList<WarehouseDto> value) => OnPropertyChanged(nameof(WarehouseFilters));
    private void Filter() { ClearSelection(); _page = 1; _debouncer.Invoke(() => _ = ReloadAsync()); }
    public string SelectionLabel => $"{PersianDigits.FormatNumber(Rows.Count(row => row.IsSelected))} قلم انتخاب شده";
    public bool HasSelection => Rows.Any(row => row.IsSelected);
    public bool CanTransfer => HasSelection && Warehouse is not null;
    public bool AllSelected
    {
        get => Rows.Count > 0 && Rows.All(row => row.IsSelected);
        set { foreach (var row in Rows) row.IsSelected = value; SelectionChanged(); }
    }
    private void ClearSelection() => AllSelected = false;
    private void SelectionChanged()
    {
        OnPropertyChanged(nameof(SelectionLabel)); OnPropertyChanged(nameof(HasSelection));
        OnPropertyChanged(nameof(CanTransfer)); OnPropertyChanged(nameof(AllSelected));
    }
    private void RowChanged(object? sender, PropertyChangedEventArgs args)
    { if (args.PropertyName == nameof(InventoryRow.IsSelected)) SelectionChanged(); }
    [RelayCommand]
    public Task ReloadAsync() => RunSafeAsync(async token =>
    {
        if (_session is null) return;
        if (Categories.Count == 0) Categories = await _session.Query<GetCatalogCategoriesQuery, IReadOnlyList<CatalogCategoryDto>>(new(), token);
        {
            var result = await _session.Query<GetWarehousesQuery, InventoryResult<IReadOnlyList<WarehouseDto>>>(new(ActiveOnly: true), token);
            if (result.Error is not null) throw new InvalidOperationException(result.Error.Message);
            Warehouses = result.Value ?? [];
            if (WarehouseFilter is null || (WarehouseFilter.Id != Guid.Empty && !Warehouses.Any(item => item.Id == WarehouseFilter.Id))) WarehouseFilter = AllWarehouses;
        }
        if (!_brandsLoaded)
        {
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (var page = 1; ; page++)
            {
                var catalog = await _session.Query<GetStoreCatalogItemsQuery, PagedResult<CatalogItemDto>>(new(PageNumber: page, PageSize: 200), token);
                foreach (var item in catalog.Items)
                    if (!string.IsNullOrWhiteSpace(item.Brand)) names.Add(item.Brand.Trim());
                if (page * 200 >= catalog.TotalCount || catalog.Items.Count == 0) break;
            }
            token.ThrowIfCancellationRequested();
            Brands = ["", .. names.OrderBy(name => name, StringComparer.CurrentCultureIgnoreCase)];
            _brandsLoaded = true;
        }
        var data = await _session.Query<GetStoreInventoryProductsQuery, PagedResult<StoreInventoryProductDto>>(
            new(Search, Category?.Id, string.IsNullOrWhiteSpace(Brand) ? null : Brand.Trim(), Warehouse is null ? [] : [Warehouse.Id], _page, 20), token);
        token.ThrowIfCancellationRequested();
        foreach (var row in Rows) row.PropertyChanged -= RowChanged;
        Rows = data.Items.Select(item => new InventoryRow(item)).ToArray();
        foreach (var row in Rows) row.PropertyChanged += RowChanged;
        SelectionChanged();
        _total = data.TotalCount; IsEmpty = Rows.Count == 0;
        PageInput = PersianDigits.FormatNumber(_page);
        PageLabel = $"از {PersianDigits.FormatNumber(Math.Max(1, (_total + 19) / 20))} — {PersianDigits.FormatNumber(_total)} قلم";
    }, "خواندن موجودی ناموفق بود.", "دوباره تلاش کنید.");
    [RelayCommand] private Task NextAsync() { if (_page * 20 < _total) _page++; return ReloadAsync(); }
    [RelayCommand] private Task PreviousAsync() { if (_page > 1) _page--; return ReloadAsync(); }
    [RelayCommand] private Task GoToPageAsync()
    {
        if (int.TryParse(PersianDigits.ToEn(PageInput.Trim()), out var target))
            _page = Math.Clamp(target, 1, Math.Max(1, (_total + 19) / 20));
        PageInput = PersianDigits.FormatNumber(_page);
        return ReloadAsync();
    }
    [RelayCommand] private async Task AddAsync() { if (_session?.Open(true) == true) { _brandsLoaded = false; await ReloadAsync(); } }
    [RelayCommand] private void ClearFilters() { Search = ""; Brand = ""; Category = null; WarehouseFilter = AllWarehouses; Filter(); }
    public async Task OpenOperationAsync(StockEditorMode mode, InventoryRow? row = null)
    {
        if (_session is null || IsBusy || !Loaded) return;
        var selected = row is null ? Rows.Where(item => item.IsSelected).ToArray() : [row];
        if (selected.Length == 0 || (mode == StockEditorMode.Transfer && row is null && Warehouse is null)) return;
        using var editor = new StockOperationViewModel(_session, mode, selected, Warehouses, Warehouse);
        var window = new StockOperationWindow { DataContext = editor, Owner = System.Windows.Application.Current.MainWindow };
        if (window.ShowDialog() == true) await ReloadAsync();
    }
}
public sealed partial class InventoryRow(StoreInventoryProductDto source) : ObservableObject
{
    public StoreInventoryProductDto Source { get; } = source;
    [ObservableProperty] private bool isSelected;
    public string StatusIcon => Source.Item.IsActive ? "×" : "✓";
    public string StatusHint => Source.Item.IsActive ? "غیرفعال کردن قلم فعال" : "فعال کردن قلم غیرفعال";
    public string Name => Source.Item.Name;
    public string? Brand => Source.Item.Brand;
    public string Category => Source.Item.Category;
    public string Quantity => PersianDigits.ToFa(Source.Quantity.ToString("#,##0.###", System.Globalization.CultureInfo.InvariantCulture));
    public string Unit => Source.Item.Unit.ToString() == "Milliliter" ? "میلی‌لیتر" : "عدد";
    public string Replacement => FormatPrice(Source.Item.ReplacementPriceRials);
    public string Average => FormatPrice(Source.AverageUnitCostRials);

    private static string FormatPrice(decimal? rials) => rials is { } price
        ? PersianDigits.ToFa((price / 10m).ToString("#,##0.###", System.Globalization.CultureInfo.InvariantCulture))
        : "نامعلوم";
}
