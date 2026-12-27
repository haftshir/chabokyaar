using Chabokyaar.Application.Modules.Commerce.DTOs;
using Chabokyaar.UI.Helpers;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Core.Catalog.ValueObjects;
using Microsoft.Extensions.DependencyInjection;

namespace Chabokyaar.UI.ViewModels.Commerce;

public sealed partial class PurchaseLineEntryViewModel : ObservableObject
{
    private readonly PurchaseCatalogItemDto _item;
    private readonly Action<PurchaseLineInputDto>? _accept;
    private bool _syncing;

    [ObservableProperty] private decimal? quantity = 1m;
    [ObservableProperty] private decimal? unitPurchasePriceTomans;
    [ObservableProperty] private decimal? totalLinePriceTomans;
    [ObservableProperty] private decimal? optionalReplacementPriceTomans;
    [ObservableProperty] private string? qualityGrade;
    [ObservableProperty] private PurchaseWarehouseOptionDto? selectedWarehouse;
    [ObservableProperty] private string? errorText;
    [ObservableProperty] private bool showValidationErrors;

    public IReadOnlyList<PurchaseWarehouseOptionDto> Warehouses { get; }
    public IReadOnlyList<string> QualityOptions { get; } = ["A++", "A+", "A", "B", "C"];

    public PurchaseLineEntryViewModel()
    {
        _item = new PurchaseCatalogItemDto(Guid.NewGuid(), "اونتوس کرید", "Creed", CatalogItemKind.Essence, "گرم", "A++", 120m, 500_000m, true);
        Warehouses = [new PurchaseWarehouseOptionDto(Guid.NewGuid(), "WH-PUR", "انبار مرکزی خرید", true)];
        LoadDesignData();
    }

    [ActivatorUtilitiesConstructor]
    public PurchaseLineEntryViewModel(
        PurchaseCatalogItemDto item,
        IReadOnlyList<PurchaseWarehouseOptionDto> warehouses,
        Guid? defaultWarehouseId,
        Action<PurchaseLineInputDto> accept)
    {
        _item = item;
        Warehouses = warehouses;
        _accept = accept;
        qualityGrade = string.IsNullOrWhiteSpace(item.QualityGrade) && item.CategoryKind == CatalogItemKind.Essence
            ? "A++"
            : item.QualityGrade;
        optionalReplacementPriceTomans = item.ReplacementPriceRials > 0
            ? SalesFormatting.RialsToTomans(item.ReplacementPriceRials)
            : null;
        selectedWarehouse = warehouses.FirstOrDefault(w => w.WarehouseId == defaultWarehouseId)
            ?? warehouses.FirstOrDefault(w => w.IsDefaultPurchase)
            ?? warehouses.FirstOrDefault();
    }

    public string ItemTitle => _item.Title;
    public string BrandName => _item.BrandName;
    public string UnitTitle => _item.UnitTitle;
    public bool IsEssence => _item.CategoryKind == CatalogItemKind.Essence;
    public string CurrentStockText => $"موجودی فعلی: {PersianDigits.FormatQuantity(_item.CurrentStockQuantity)} {_item.UnitTitle}";
    public string? QuantityError => (Quantity ?? 0m) <= 0m ? "مقدار ورودی باید بزرگ‌تر از صفر باشد." : null;
    public string? PriceError => (UnitPurchasePriceTomans ?? 0m) <= 0m ? "قیمت خرید واحد الزامی و بزرگ‌تر از صفر است." : null;

    partial void OnQuantityChanged(decimal? value)
    {
        RecalcTotal();
        OnPropertyChanged(nameof(QuantityError));
    }

    partial void OnUnitPurchasePriceTomansChanged(decimal? value)
    {
        RecalcTotal();
        OnPropertyChanged(nameof(PriceError));
    }

    partial void OnTotalLinePriceTomansChanged(decimal? value)
    {
        if (_syncing || Quantity is not > 0m || value is null)
            return;

        _syncing = true;
        UnitPurchasePriceTomans = Math.Round(value.Value / Quantity.Value, 0);
        _syncing = false;
        OnPropertyChanged(nameof(PriceError));
    }

    private void RecalcTotal()
    {
        if (_syncing)
            return;

        _syncing = true;
        TotalLinePriceTomans = Quantity is > 0m && UnitPurchasePriceTomans is > 0m
            ? Math.Round(Quantity.Value * UnitPurchasePriceTomans.Value, 0)
            : null;
        _syncing = false;
    }

    [RelayCommand]
    private void Confirm()
    {
        ShowValidationErrors = true;
        if (Quantity is not > 0m || UnitPurchasePriceTomans is not > 0m)
        {
            ErrorText = "مقدار ورودی و قیمت خرید واحد باید بزرگ‌تر از صفر باشند.";
            return;
        }

        ErrorText = null;
        var unitRials = SalesFormatting.TomansToRials(UnitPurchasePriceTomans.Value);
        decimal? replacementRials = OptionalReplacementPriceTomans is > 0m
            ? SalesFormatting.TomansToRials(OptionalReplacementPriceTomans.Value)
            : null;

        _accept?.Invoke(new PurchaseLineInputDto(
            _item.CatalogItemId,
            _item.Title,
            _item.UnitTitle,
            IsEssence ? QualityGrade : null,
            Quantity.Value,
            unitRials,
            replacementRials,
            SelectedWarehouse?.WarehouseId));
    }
}
