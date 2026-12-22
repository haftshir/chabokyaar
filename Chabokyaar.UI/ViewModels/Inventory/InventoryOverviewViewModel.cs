using Chabokyaar.Application.Common;
using Chabokyaar.Application.Modules.Catalog.DTOs;
using Chabokyaar.Application.Modules.Catalog.Queries;
using Chabokyaar.Application.Modules.Inventory.DTOs;
using Chabokyaar.Application.Modules.Inventory.Queries;
using Chabokyaar.UI.Helpers;
using Chabokyaar.UI.Services;
using Chabokyaar.UI.ViewModels.Base;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
namespace Chabokyaar.UI.ViewModels.Inventory;

public partial class InventoryOverviewViewModel : PageViewModelBase
{
    private readonly InitialStockSession? _session;
    private readonly Debouncer _debouncer = new(TimeSpan.FromMilliseconds(280));
    [ObservableProperty] private string search = "";
    [ObservableProperty] private string brand = "";
    [ObservableProperty] private CatalogCategoryDto? category;
    [ObservableProperty] private WarehouseDto? warehouse;
    [ObservableProperty] private IReadOnlyList<CatalogCategoryDto> categories = [];
    [ObservableProperty] private IReadOnlyList<WarehouseDto> warehouses = [];
    [ObservableProperty] private IReadOnlyList<InventoryRow> rows = [];
    [ObservableProperty] private string pageLabel = "";
    [ObservableProperty] private string pageInput = "۱";
    private int _page = 1, _total;
    public InventoryOverviewViewModel() { LoadDesignData(); }
    partial void LoadDesignData();
    public InventoryOverviewViewModel(InitialStockSession session) { _session = session; }
    partial void OnSearchChanged(string value) => Filter();
    partial void OnBrandChanged(string value) => Filter();
    partial void OnCategoryChanged(CatalogCategoryDto? value) => Filter();
    partial void OnWarehouseChanged(WarehouseDto? value) => Filter();
    private void Filter() { _page = 1; _debouncer.Invoke(() => _ = ReloadAsync()); }
    [RelayCommand]
    public Task ReloadAsync() => RunSafeAsync(async token =>
    {
        if (_session is null) return;
        if (Categories.Count == 0) Categories = await _session.Query<GetCatalogCategoriesQuery, IReadOnlyList<CatalogCategoryDto>>(new(), token);
        if (Warehouses.Count == 0)
        {
            var result = await _session.Query<GetWarehousesQuery, InventoryResult<IReadOnlyList<WarehouseDto>>>(new(), token);
            if (result.Error is not null) throw new InvalidOperationException(result.Error.Message);
            Warehouses = result.Value ?? [];
        }
        var data = await _session.Query<GetStoreInventoryProductsQuery, PagedResult<StoreInventoryProductDto>>(
            new(Search, Category?.Id, Brand, Warehouse is null ? [] : [Warehouse.Id], _page, 20), token);
        Rows = data.Items.Select(item => new InventoryRow(item)).ToArray();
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
    [RelayCommand] private async Task AddAsync() { if (_session?.Open(true) == true) await ReloadAsync(); }
    [RelayCommand] private void ClearFilters() { Search = ""; Brand = ""; Category = null; Warehouse = null; Filter(); }
}
public sealed record InventoryRow(StoreInventoryProductDto Source)
{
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
