using System.Collections.ObjectModel;
using Chabokyaar.Application.Abstractions;
using Chabokyaar.Application.Modules.Commerce.DTOs;
using Chabokyaar.Application.Modules.Commerce.Queries;
using Chabokyaar.UI.Helpers;
using Chabokyaar.UI.Services;
using Chabokyaar.UI.ViewModels.Base;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Core.Catalog.ValueObjects;
using Microsoft.Extensions.DependencyInjection;

namespace Chabokyaar.UI.ViewModels.Commerce;

public sealed partial class PurchaseCatalogPickerViewModel : PageViewModelBase
{
    private readonly CatalogItemKind _kind;
    private readonly IReadOnlyList<PurchaseWarehouseOptionDto> _warehouses = [];
    private readonly Guid? _defaultWarehouseId;
    private readonly IQueryHandler<SearchPurchaseCatalogQuery, IReadOnlyList<PurchaseCatalogItemDto>>? _search;
    private readonly IInteractionService? _interactions;
    private readonly Func<PurchaseCatalogItemDto, IReadOnlyList<PurchaseWarehouseOptionDto>, Guid?, Action<PurchaseLineInputDto>, PurchaseLineEntryViewModel>? _lineEntryFactory;
    private readonly Func<CatalogItemKind, IReadOnlyList<PurchaseWarehouseOptionDto>, Guid?, Action<PurchaseLineInputDto>, QuickCreateCatalogItemViewModel>? _quickCreateFactory;
    private readonly Action<PurchaseLineInputDto>? _accept;

    private List<PurchaseCatalogItemDto> _allItems = [];
    private bool _initialized;

    [ObservableProperty] private string searchText = "";
    [ObservableProperty] private string selectedBrand = "همه برندها";
    [ObservableProperty] private PurchaseCatalogItemDto? selectedItem;

    public ObservableCollection<PurchaseCatalogItemDto> Items { get; } = [];
    public ObservableCollection<string> BrandOptions { get; } = ["همه برندها"];

    public PurchaseCatalogPickerViewModel() => LoadDesignData();

    [ActivatorUtilitiesConstructor]
    public PurchaseCatalogPickerViewModel(
        CatalogItemKind kind,
        IReadOnlyList<PurchaseWarehouseOptionDto> warehouses,
        Guid? defaultWarehouseId,
        IQueryHandler<SearchPurchaseCatalogQuery, IReadOnlyList<PurchaseCatalogItemDto>> search,
        IInteractionService interactions,
        Func<PurchaseCatalogItemDto, IReadOnlyList<PurchaseWarehouseOptionDto>, Guid?, Action<PurchaseLineInputDto>, PurchaseLineEntryViewModel> lineEntryFactory,
        Func<CatalogItemKind, IReadOnlyList<PurchaseWarehouseOptionDto>, Guid?, Action<PurchaseLineInputDto>, QuickCreateCatalogItemViewModel> quickCreateFactory,
        Action<PurchaseLineInputDto> accept)
    {
        _kind = kind;
        _warehouses = warehouses;
        _defaultWarehouseId = defaultWarehouseId;
        _search = search;
        _interactions = interactions;
        _lineEntryFactory = lineEntryFactory;
        _quickCreateFactory = quickCreateFactory;
        _accept = accept;
    }

    public string Title => _kind == CatalogItemKind.Essence
        ? "انتخاب عطر گرمی (بدون AI)"
        : "انتخاب ادکلن و پرفیوم";

    public new bool IsEmpty => !IsBusy && !HasError && Items.Count == 0;
    public string ResultCountText => $"{PersianDigits.FormatNumber(Items.Count)} کالا";

    public Task InitializeAsync()
    {
        if (_initialized || _search is null)
            return Task.CompletedTask;

        _initialized = true;
        return LoadAsync();
    }

    partial void OnSearchTextChanged(string value) => ApplyFilters();
    partial void OnSelectedBrandChanged(string value) => ApplyFilters();

    [RelayCommand]
    private Task RetryAsync() => LoadAsync();

    [RelayCommand]
    private Task LoadAsync() => RunSafeAsync(async ct =>
    {
        if (_search is null)
            return;

        var list = await _search.HandleAsync(new SearchPurchaseCatalogQuery(_kind, ""), ct);
        _allItems = list.ToList();

        BrandOptions.Clear();
        BrandOptions.Add("همه برندها");
        foreach (var brand in _allItems.Select(x => x.BrandName).Where(b => !string.IsNullOrWhiteSpace(b)).Distinct().OrderBy(b => b))
            BrandOptions.Add(brand);

        if (!BrandOptions.Contains(SelectedBrand))
            SelectedBrand = "همه برندها";

        ApplyFilters();
    }, "خطا در بارگذاری کاتالوگ خرید", "دوباره تلاش کنید.", "فهرست اقلام کاتالوگ دریافت نشد.");

    private void ApplyFilters()
    {
        var query = SearchText.Trim();
        var filtered = _allItems.Where(item =>
        {
            if (SelectedBrand != "همه برندها" && !string.Equals(item.BrandName, SelectedBrand, StringComparison.OrdinalIgnoreCase))
                return false;

            if (string.IsNullOrWhiteSpace(query))
                return true;

            return item.Title.Contains(query, StringComparison.OrdinalIgnoreCase)
                   || item.BrandName.Contains(query, StringComparison.OrdinalIgnoreCase);
        }).ToList();

        Items.Clear();
        foreach (var item in filtered)
            Items.Add(item);

        if (SelectedItem is not null && !Items.Contains(SelectedItem))
            SelectedItem = Items.FirstOrDefault();

        OnPropertyChanged(nameof(IsEmpty));
        OnPropertyChanged(nameof(ResultCountText));
    }

    [RelayCommand]
    private async Task SelectItemAsync(PurchaseCatalogItemDto? item)
    {
        if (item is null)
            return;

        SelectedItem = item;
        await OpenLineEntryAsync(item);
    }

    [RelayCommand]
    private Task ConfirmSelectionAsync()
    {
        if (SelectedItem is null)
            return Task.CompletedTask;

        return OpenLineEntryAsync(SelectedItem);
    }

    private async Task OpenLineEntryAsync(PurchaseCatalogItemDto item)
    {
        if (_interactions is null || _lineEntryFactory is null || _accept is null)
            return;

        var res = await _interactions.ShowModalAsync<PurchaseLineEntryViewModel, PurchaseLineInputDto>(
            $"ورود اطلاعات خرید — {item.Title}",
            accept => _lineEntryFactory(item, _warehouses, _defaultWarehouseId, accept),
            InteractionContentLayout.FormShell);

        if (res.IsAccepted && res.Value is not null)
            _accept(res.Value);
    }

    [RelayCommand]
    private async Task OpenQuickCreateAsync()
    {
        if (_interactions is null || _quickCreateFactory is null || _accept is null)
            return;

        var res = await _interactions.ShowModalAsync<QuickCreateCatalogItemViewModel, PurchaseLineInputDto>(
            "ساخت سریع کالای جدید",
            accept => _quickCreateFactory(_kind, _warehouses, _defaultWarehouseId, accept),
            InteractionContentLayout.FormShell);

        if (res.IsAccepted && res.Value is not null)
            _accept(res.Value);
    }
}
