using System.Globalization;
using Chabokyaar.Application.Abstractions;
using Chabokyaar.Application.Modules.Inventory.DTOs;
using Chabokyaar.Application.Modules.Inventory.Queries;
using Chabokyaar.UI.Helpers;
using Chabokyaar.UI.Services;
using Chabokyaar.UI.ViewModels.Base;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Chabokyaar.UI.ViewModels.Inventory;

public sealed partial class ReplacementReportViewModel : PageViewModelBase, INavigationAware
{
    private readonly IQueryHandler<GetReplacementDashboardQuery, InventoryResult<ReplacementDashboardDto>>? _query;
    private readonly INavigationService? _navigation;

    [ObservableProperty] private string types = "۰";
    [ObservableProperty] private string value = "۰";
    [ObservableProperty] private string counted = "۰";
    [ObservableProperty] private string liquid = "۰";
    [ObservableProperty] private string missing = string.Empty;
    [ObservableProperty] private IReadOnlyList<ReplacementWarehouseRow> warehouses = [];

    public ReplacementReportViewModel()
    {
        if (DesignMode.IsInDesign)
            LoadDesignData();
    }

    public ReplacementReportViewModel(
        IQueryHandler<GetReplacementDashboardQuery, InventoryResult<ReplacementDashboardDto>> query,
        INavigationService navigation)
    {
        _query = query;
        _navigation = navigation;
    }

    public Task OnNavigatedToAsync() => RefreshAsync();

    public Task OnNavigatedFromAsync() => Task.CompletedTask;

    [RelayCommand]
    public Task RefreshAsync() => RunSafeAsync(async token =>
    {
        if (_query is null)
            return;

        var result = await _query.HandleAsync(new GetReplacementDashboardQuery(), token);
        token.ThrowIfCancellationRequested();
        if (result.Error is not null || result.Value is null)
            throw new InvalidOperationException(result.Error?.Message ?? "گزارش دریافت نشد.");

        ApplyReport(result.Value);
    }, "گزارش ارزش جایگزینی بارگذاری نشد.", "دوباره تلاش کنید.");

    [RelayCommand]
    private Task BackAsync() => _navigation?.GoBackAsync() ?? Task.CompletedTask;

    private void ApplyReport(ReplacementDashboardDto report)
    {
        Types = Format(report.ProductTypes);
        Value = Format(report.ReplacementValueTomans);
        Counted = Format(report.CountedQuantity);
        Liquid = Format(report.LiquidMilliliters);
        Missing = report.UnpricedProductCount > 0
            ? $"{Format(report.UnpricedProductCount)} قلم بدون قیمت جایگزینی در ارزش کل محاسبه نشده‌اند."
            : string.Empty;
        Warehouses = report.Warehouses.Select(warehouse => new ReplacementWarehouseRow(warehouse)).ToArray();
        IsEmpty = report.Warehouses.Count == 0;
    }

    internal static string Format(decimal number) =>
        PersianDigits.ToFa(number.ToString("#,##0.###", CultureInfo.InvariantCulture));

    partial void LoadDesignData();
}

public sealed class ReplacementWarehouseRow(ReplacementWarehouseDto source)
{
    public string Name => source.WarehouseName;
    public string Counted => ReplacementReportViewModel.Format(source.CountedQuantity);
    public string Essence => ReplacementReportViewModel.Format(source.EssenceMilliliters);
    public string Value => ReplacementReportViewModel.Format(source.ReplacementValueTomans);
    public string EstimatedSale => ReplacementReportViewModel.Format(source.EstimatedSaleValueTomans);
    public string Missing => source.UnpricedProductCount > 0
        ? $"{ReplacementReportViewModel.Format(source.UnpricedProductCount)} قلم بدون قیمت در مبالغ لحاظ نشده‌اند."
        : string.Empty;
}
