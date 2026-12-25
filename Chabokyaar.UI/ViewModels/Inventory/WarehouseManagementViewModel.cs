using Chabokyaar.Application.Abstractions;
using Chabokyaar.Application.Modules.Inventory.Commands;
using Chabokyaar.Application.Modules.Inventory.DTOs;
using Chabokyaar.Application.Modules.Inventory.Queries;
using Chabokyaar.UI.Helpers;
using Chabokyaar.UI.Services;
using Chabokyaar.UI.ViewModels.Base;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Chabokyaar.UI.ViewModels.Inventory;

public partial class WarehouseManagementViewModel : PageViewModelBase
{
    private readonly IQueryHandler<GetWarehousesQuery, InventoryResult<IReadOnlyList<WarehouseDto>>>? _getWarehouses;
    private readonly IQueryHandler<GetWarehouseDefaultsQuery, InventoryResult<WarehouseDefaultsDto>>? _getDefaults;
    private readonly ICommandHandler<SaveWarehouseCommand, InventoryResult<WarehouseDto>>? _saveWarehouse;
    private readonly ICommandHandler<SetWarehouseDefaultsCommand, InventoryResult<WarehouseDefaultsDto>>? _saveDefaults;
    private readonly IInteractionService? _interaction;
    private WarehouseDefaultsDto _defaults = new(null, null);
    private IReadOnlyList<WarehouseRow> _allRows = [];
    private IReadOnlyList<WarehouseDto> _activeWarehouses = [];

    [ObservableProperty] private IReadOnlyList<WarehouseRow> rows = [];
    [ObservableProperty] private string search = "";
    [ObservableProperty] private int statusFilter;
    [ObservableProperty] private bool hasFilters;

    public WarehouseManagementViewModel()
    {
        LoadDesignData();
    }

    public WarehouseManagementViewModel(
        IQueryHandler<GetWarehousesQuery, InventoryResult<IReadOnlyList<WarehouseDto>>> getWarehouses,
        IQueryHandler<GetWarehouseDefaultsQuery, InventoryResult<WarehouseDefaultsDto>> getDefaults,
        ICommandHandler<SaveWarehouseCommand, InventoryResult<WarehouseDto>> saveWarehouse,
        ICommandHandler<SetWarehouseDefaultsCommand, InventoryResult<WarehouseDefaultsDto>> saveDefaults,
        IInteractionService interaction)
    {
        _getWarehouses = getWarehouses;
        _getDefaults = getDefaults;
        _saveWarehouse = saveWarehouse;
        _saveDefaults = saveDefaults;
        _interaction = interaction;
        PropertyChanged += (_, args) =>
        {
            if (args.PropertyName is nameof(IsBusy) or nameof(Loaded))
                EditDefaultsCommand.NotifyCanExecuteChanged();
        };
    }

    partial void LoadDesignData();

    partial void OnStatusFilterChanged(int value) => ApplyFilters();

    [RelayCommand]
    private void ApplyFilters()
    {
        var term = Search.Trim();
        var codeTerm = PersianDigits.ToEn(term);
        HasFilters = term.Length > 0 || StatusFilter != 0;
        Rows = _allRows.Where(row =>
            (StatusFilter == 0 || row.Source.IsActive == (StatusFilter == 1)) &&
            (row.Source.Name.Contains(term, StringComparison.OrdinalIgnoreCase) ||
             row.Source.Code.Contains(codeTerm, StringComparison.OrdinalIgnoreCase))).ToArray();
        IsEmpty = Rows.Count == 0;
    }

    [RelayCommand]
    private void ClearFilters()
    {
        Search = "";
        StatusFilter = 0;
        ApplyFilters();
    }

    [RelayCommand]
    public Task ReloadAsync() => RunSafeAsync(
        ReadAsync, "فهرست انبارها بارگذاری نشد.", "دوباره تلاش کنید.");

    private async Task ReadAsync(CancellationToken token)
    {
        if (_getWarehouses is null || _getDefaults is null)
            return;

        var warehouses = await _getWarehouses.HandleAsync(new(), token);
        token.ThrowIfCancellationRequested();
        if (warehouses.Error is { } warehouseError)
        {
            Error = new("فهرست انبارها بارگذاری نشد.", warehouseError.Message, "دوباره تلاش کنید.");
            return;
        }

        var defaults = await _getDefaults.HandleAsync(new(), token);
        token.ThrowIfCancellationRequested();
        if (defaults.Error is { } defaultsError)
        {
            Error = new("پیش‌فرض‌های انبار بارگذاری نشد.", defaultsError.Message, "دوباره تلاش کنید.");
            return;
        }

        SetWarehouses(warehouses.Value!, defaults.Value!);
    }

    private void SetWarehouses(IReadOnlyList<WarehouseDto> warehouses, WarehouseDefaultsDto defaults)
    {
        _defaults = defaults;
        _allRows = warehouses.Select(warehouse => new WarehouseRow(warehouse, defaults)).ToArray();
        _activeWarehouses = warehouses.Where(warehouse => warehouse.IsActive).ToArray();
        ApplyFilters();
        EditDefaultsCommand.NotifyCanExecuteChanged();
    }

    [RelayCommand]
    private Task NewWarehouseAsync() => OpenEditorAsync(null);

    [RelayCommand]
    private Task EditWarehouseAsync(WarehouseRow row) => OpenEditorAsync(row.Source);

    private async Task OpenEditorAsync(WarehouseDto? warehouse)
    {
        if (_saveWarehouse is not { } save || _interaction is null)
            return;

        var title = warehouse is null ? "تعریف انبار" : "ویرایش انبار";
        var result = await _interaction.ShowDrawerAsync<WarehouseEditorViewModel, WarehouseDto>(
            title, complete => new WarehouseEditorViewModel(warehouse, save, complete),
            InteractionContentLayout.FormShell);
        if (result.IsAccepted)
            await ReloadAsync();
    }

    private bool CanEditDefaults() => Loaded && !IsBusy && !HasError && _activeWarehouses.Count > 0;

    [RelayCommand(CanExecute = nameof(CanEditDefaults))]
    private async Task EditDefaultsAsync()
    {
        if (_saveDefaults is not { } save || _interaction is null)
            return;

        var result = await _interaction.ShowModalAsync<WarehouseDefaultsFormViewModel, WarehouseDefaultsDto>(
            "انبارهای پیش‌فرض",
            complete => new WarehouseDefaultsFormViewModel(_activeWarehouses, _defaults, save, complete),
            InteractionContentLayout.FormShell);
        if (result.IsAccepted)
            await ReloadAsync();
    }

    [RelayCommand]
    private async Task ToggleAsync(WarehouseRow row)
    {
        if (_saveWarehouse is not { } save || _interaction is null)
            return;

        var warehouse = row.Source;
        if (!await _interaction.ConfirmMediumRiskAsync(
            "تغییر وضعیت انبار", $"«{warehouse.Name}»: {row.ToggleLabel}؟"))
            return;

        await RunSafeAsync(async token =>
        {
            var command = new SaveWarehouseCommand(
                new(warehouse.Name, warehouse.Description), warehouse.Id, !warehouse.IsActive);
            var result = await save.HandleAsync(command, token);
            token.ThrowIfCancellationRequested();
            if (result.Error is { } error)
            {
                Error = new("وضعیت انبار تغییر نکرد.", error.Message, "فهرست را تازه کنید.");
                return;
            }

            await ReadAsync(token);
        }, "وضعیت انبار تغییر نکرد.", "دوباره تلاش کنید.");
    }
}
