using System.Collections.ObjectModel;
using Chabokyaar.Application.Modules.Commerce.DTOs;
using Chabokyaar.UI.Helpers;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Chabokyaar.UI.ViewModels.Commerce;

public static class SalesFormatting
{
    public static decimal RialsToTomans(decimal rials) => rials / 10m;

    public static decimal TomansToRials(decimal tomans) => tomans * 10m;

    public static string FormatTomans(decimal rials)
        => PersianDigits.FormatMoney(RialsToTomans(rials));

    public static string FormatTomansWithUnit(decimal rials)
        => $"{FormatTomans(rials)} تومان";

    public static string FormatNumber(decimal value)
        => PersianDigits.FormatQuantity(value);

    public static string KindLabel(SalesLineKind kind) => kind switch
    {
        SalesLineKind.PerfumeSingle => "عطر گرمی",
        SalesLineKind.PerfumeCustomBlend => "عطر دست‌ساز",
        SalesLineKind.Cologne => "ادکلن و پرفیوم",
        SalesLineKind.StandardItem => "اقلام عددی",
        SalesLineKind.BottleAndSupply => "شیشه و ملزومات",
        _ => "کالا"
    };
}

public sealed partial class SalesCartLineItem : ObservableObject
{
    public SalesCartLineItem(int rowNumber, SalesInvoiceLineInputDto dto)
    {
        RowNumber = rowNumber;
        Dto = dto;
    }

    [ObservableProperty] private int rowNumber;
    [ObservableProperty] private SalesInvoiceLineInputDto dto;

    public string RowNumberText => PersianDigits.FormatNumber(RowNumber);
    public string KindTitle => SalesFormatting.KindLabel(Dto.Kind);
    public string Title => Dto.Title;
    public string UnitTitle => Dto.UnitTitle;
    public decimal Quantity => Dto.Quantity;
    public string QuantityText => SalesFormatting.FormatNumber(Dto.Quantity);
    public string UnitPriceTomansText => SalesFormatting.FormatTomans(Dto.UnitPriceRials);
    public decimal LineTotalRials => Dto.Quantity * Dto.UnitPriceRials;
    public string LineTotalTomansText => SalesFormatting.FormatTomans(LineTotalRials);
    public bool CanAdjustQuantity => Dto.Kind is not SalesLineKind.PerfumeCustomBlend;

    public void UpdateQuantity(decimal newQuantity)
    {
        Dto = Dto with { Quantity = newQuantity };
        OnPropertyChanged(nameof(Dto));
        OnPropertyChanged(nameof(Quantity));
        OnPropertyChanged(nameof(QuantityText));
        OnPropertyChanged(nameof(LineTotalRials));
        OnPropertyChanged(nameof(LineTotalTomansText));
    }

    public void UpdateRowNumber(int newRowNumber)
    {
        RowNumber = newRowNumber;
        OnPropertyChanged(nameof(RowNumberText));
    }
}

public sealed partial class SalesPaymentLineItem : ObservableObject
{
    public SalesPaymentLineItem(SalesPaymentChannelDto channel)
    {
        Channel = channel;
    }

    public SalesPaymentChannelDto Channel { get; }
    public SalesPaymentMethodKind Kind => Channel.Kind;
    public string Title => Channel.Title;
    public Guid? DefaultResourceId => Channel.DefaultResourceId;
    public string? ResourceTitle => Channel.ResourceTitle;
    public bool IsEnabled => Channel.IsEnabled;
    public string? DisabledReason => Channel.DisabledReason;
    public string QuickFillText => $"پرداخت با {Title}";

    [ObservableProperty] private bool isSelected;
    [ObservableProperty] private decimal? amountTomans;

    partial void OnAmountTomansChanged(decimal? value)
    {
        if (value is > 0m && !IsSelected)
            IsSelected = true;
        else if (value is null or <= 0m && IsSelected)
            IsSelected = false;
        OnPropertyChanged(nameof(AmountRials));
    }

    partial void OnIsSelectedChanged(bool value)
    {
        OnPropertyChanged(nameof(AmountRials));
    }

    public decimal AmountRials => IsSelected && AmountTomans is > 0m
        ? SalesFormatting.TomansToRials(AmountTomans.Value)
        : 0m;
}

public sealed record SalesDiscountModeOption(bool IsPercent, string Label);
