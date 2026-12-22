using Chabokyaar.Application.Modules.Inventory.Commands;
using Chabokyaar.Application.Modules.Inventory.DTOs;
using Chabokyaar.Application.Modules.Inventory.Queries;
using Chabokyaar.UI.Services;
using Chabokyaar.UI.ViewModels.Base;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Chabokyaar.UI.ViewModels.Inventory;

public partial class WarehouseManagementViewModel : PageViewModelBase, IDirtyState
{
    private readonly InitialStockSession? _session;
    private readonly IConfirmationService? _confirmation;
    private WarehouseDefaultsDto _defaults = new(null, null);
    private IReadOnlyList<WarehouseDto> _all = [];
    [ObservableProperty] private IReadOnlyList<WarehouseRow> rows = [];
    [ObservableProperty] private IReadOnlyList<WarehouseDto> activeWarehouses = [];
    [ObservableProperty] private WarehouseDto? general;
    [ObservableProperty] private WarehouseDto? purchase;
    [ObservableProperty] private string search = "";
    [ObservableProperty] private int statusFilter;
    [ObservableProperty] private bool editing;
    [ObservableProperty] private string name = "";
    [ObservableProperty] private string description = "";
    [ObservableProperty] private string code = "";
    private WarehouseDto? _edited;
    public bool HasUnsavedChanges => Editing || General?.Id != _defaults.GeneralId || Purchase?.Id != _defaults.PurchaseId;
    public string UnsavedChangesDescription => "تغییرات انبار ذخیره نشده است.";
    public WarehouseManagementViewModel() { LoadDesignData(); }
    partial void LoadDesignData();
    public WarehouseManagementViewModel(InitialStockSession session, IConfirmationService confirmation) { _session = session; _confirmation = confirmation; }
    partial void OnSearchChanged(string value) => Filter();
    partial void OnStatusFilterChanged(int value) => Filter();
    private void Filter()
    {
        Rows = _all.Where(item => (StatusFilter == 0 || item.IsActive == (StatusFilter == 1)) && (item.Name.Contains(Search, StringComparison.OrdinalIgnoreCase) || item.Code.Contains(Search, StringComparison.OrdinalIgnoreCase))).Select(item => new WarehouseRow(item, _defaults)).ToArray();
        IsEmpty = Rows.Count == 0;
    }
    private async Task ReadAsync(CancellationToken token)
    {
        if (_session is null) return;
        _all = Require(await _session.Query<GetWarehousesQuery, InventoryResult<IReadOnlyList<WarehouseDto>>>(new(), token));
        _defaults = Require(await _session.Query<GetWarehouseDefaultsQuery, InventoryResult<WarehouseDefaultsDto>>(new(), token));
        ActiveWarehouses = _all.Where(item => item.IsActive).ToArray();
        General = ActiveWarehouses.FirstOrDefault(item => item.Id == _defaults.GeneralId);
        Purchase = ActiveWarehouses.FirstOrDefault(item => item.Id == _defaults.PurchaseId);
        Filter();
    }
    private T Require<T>(InventoryResult<T> result) => result.Error is {} error ? throw new InvalidOperationException(error.Message) : result.Value!;
    private Task Execute(Func<CancellationToken, Task> action) => RunSafeAsync(async token =>
    {
        try { await action(token); } catch (InvalidOperationException ex) { Error = new("عملیات انبار انجام نشد", ex.Message, "اطلاعات را بررسی و دوباره تلاش کنید."); }
    }, "عملیات انبار ناموفق بود", "دوباره تلاش کنید.");
    [RelayCommand] public Task ReloadAsync() => Execute(ReadAsync);
    [RelayCommand] private void Edit(WarehouseRow? row)
    {
        _edited = row?.Source; Name = _edited?.Name ?? ""; Description = _edited?.Description ?? ""; Code = _edited?.Code ?? "تولید خودکار هنگام ثبت"; Editing = true; Error = null;
    }
    [RelayCommand] private void CancelEdit() { Editing = false; Error = null; }
    [RelayCommand] private Task SaveAsync() => Execute(async token =>
    {
        if (_session is null) return;
        Require(await _session.Command<SaveWarehouseCommand, InventoryResult<WarehouseDto>>(new(new(Name, Description), _edited?.Id), token));
        Editing = false; await ReadAsync(token);
    });
    [RelayCommand] private async Task ToggleAsync(WarehouseRow row)
    {
        if (_session is null || _confirmation is null || !await _confirmation.ConfirmMediumRiskAsync("تغییر وضعیت انبار", $"{row.Source.Name}: {row.ToggleLabel}؟")) return;
        await Execute(async token => { Require(await _session.Command<SaveWarehouseCommand, InventoryResult<WarehouseDto>>(new(new(row.Source.Name, row.Source.Description), row.Source.Id, !row.Source.IsActive), token)); await ReadAsync(token); });
    }
    [RelayCommand] private Task SaveDefaultsAsync() => Execute(async token =>
    {
        if (_session is null || General is null || Purchase is null) return;
        Require(await _session.Command<SetWarehouseDefaultsCommand, InventoryResult<WarehouseDefaultsDto>>(new(General.Id, Purchase.Id), token)); await ReadAsync(token);
    });
}
public sealed record WarehouseRow(WarehouseDto Source, WarehouseDefaultsDto Defaults)
{
    public string Roles => string.Join("، ", new[] { Defaults.GeneralId == Source.Id ? "عمومی" : "", Defaults.PurchaseId == Source.Id ? "خرید" : "" }.Where(value => value.Length > 0));
    public string Status => Source.IsActive ? "فعال" : "غیرفعال";
    public string ToggleLabel => Source.IsActive ? "غیرفعال‌سازی" : "فعال‌سازی";
}
