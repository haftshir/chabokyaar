using Chabokyaar.Application.Abstractions;
using Chabokyaar.Application.Common;
using Chabokyaar.Application.Modules.Commerce.DTOs;
using Chabokyaar.Application.Modules.Commerce.Queries;
using Chabokyaar.UI.Helpers;
using Chabokyaar.UI.ViewModels.Base;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Chabokyaar.UI.ViewModels.Commerce;

public sealed partial class StandardItemPickerViewModel : PageViewModelBase
{
    private readonly IQueryHandler<SearchSalesCatalogQuery, PagedResult<SalesCatalogCardDto>>? _query;
    private readonly Action<SalesInvoiceLineInputDto>? _accept;
    private bool _initialized;

    [ObservableProperty] private SalesCatalogGroup group = SalesCatalogGroup.StandardItem;
    [ObservableProperty] private string searchText = "";
    [ObservableProperty] private IReadOnlyList<StandardItemCard> items = [];
    [ObservableProperty] private StandardItemCard? selectedItem;
    [ObservableProperty] private int quantity = 1;

    public StandardItemPickerViewModel() => LoadDesignData();

    public StandardItemPickerViewModel(
        SalesCatalogGroup group,
        IQueryHandler<SearchSalesCatalogQuery, PagedResult<SalesCatalogCardDto>> query,
        Action<SalesInvoiceLineInputDto> accept)
    {
        Group = group;
        _query = query;
        _accept = accept;
    }

    public string QuantityText => PersianDigits.FormatNumber(Quantity);
    public bool CanConfirm => SelectedItem is not null && SelectedItem.Dto.TotalAvailableQuantity >= Quantity;
    public string TotalTomansText => SelectedItem is null
        ? "۰ تومان"
        : $"{SalesFormatting.FormatTomans(SelectedItem.Dto.MinPriceRials * Quantity)} تومان";

    public Task InitializeAsync()
    {
        if (_initialized || _query is null)
            return Task.CompletedTask;
        _initialized = true;
        return SearchAsync(debounce: false);
    }

    partial void OnSearchTextChanged(string value)
    {
        if (_initialized)
            _ = SearchAsync(debounce: true);
    }

    partial void OnSelectedItemChanged(StandardItemCard? value)
    {
        foreach (var item in Items)
            item.IsSelected = ReferenceEquals(item, value);

        OnPropertyChanged(nameof(CanConfirm));
        OnPropertyChanged(nameof(TotalTomansText));
        ConfirmSelectionCommand.NotifyCanExecuteChanged();
    }

    partial void OnQuantityChanged(int value)
    {
        OnPropertyChanged(nameof(QuantityText));
        OnPropertyChanged(nameof(CanConfirm));
        OnPropertyChanged(nameof(TotalTomansText));
        ConfirmSelectionCommand.NotifyCanExecuteChanged();
    }

    [RelayCommand]
    private Task RetryAsync() => SearchAsync(debounce: false);

    private Task SearchAsync(bool debounce)
        => RunSafeAsync(async cancellationToken =>
        {
            if (debounce)
                await Task.Delay(260, cancellationToken);
            if (_query is null)
                return;

            var result = await _query.HandleAsync(
                new SearchSalesCatalogQuery(Group, new PageRequest(1, 40), SearchText),
                cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            Items = result.Items.Select(x => new StandardItemCard(x)).ToList();
            SelectedItem = Items.FirstOrDefault(x => x.Dto.TotalAvailableQuantity > 0m) ?? Items.FirstOrDefault();
            IsEmpty = Items.Count == 0;
            ConfirmSelectionCommand.NotifyCanExecuteChanged();
        }, "فهرست اقلام بارگذاری نشد.", "دوباره تلاش کنید.", emptyIsLoaded: false);

    [RelayCommand]
    private void SelectItem(StandardItemCard? item)
    {
        if (item is not null)
            SelectedItem = item;
    }

    [RelayCommand]
    private void IncreaseQuantity() => Quantity++;

    [RelayCommand]
    private void DecreaseQuantity()
    {
        if (Quantity > 1)
            Quantity--;
    }

    [RelayCommand(CanExecute = nameof(CanConfirm))]
    private void ConfirmSelection()
    {
        if (SelectedItem is null)
            return;

        var kind = Group == SalesCatalogGroup.Bottle ? SalesLineKind.BottleAndSupply : SalesLineKind.StandardItem;
        _accept?.Invoke(new SalesInvoiceLineInputDto(
            SelectedItem.Dto.PrimaryCatalogItemId,
            SelectedItem.Title,
            "عدد",
            Quantity,
            SelectedItem.Dto.MinPriceRials,
            kind));
    }

    partial void LoadDesignData();
}

public sealed partial class StandardItemCard(SalesCatalogCardDto dto) : ObservableObject
{
    public SalesCatalogCardDto Dto { get; } = dto;
    [ObservableProperty] private bool isSelected;
    public string Title => Dto.Title;
    public string Brand => string.IsNullOrWhiteSpace(Dto.Brand) ? "متفرقه" : Dto.Brand;
    public string PriceTomansText => $"{SalesFormatting.FormatTomans(Dto.MinPriceRials)} تومان";
    public string StockText => $"موجودی: {SalesFormatting.FormatNumber(Dto.TotalAvailableQuantity)} عدد";
    public bool HasStock => Dto.TotalAvailableQuantity > 0m;
}
