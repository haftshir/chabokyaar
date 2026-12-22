using System.Collections.ObjectModel;
using System.Collections.Immutable;
using Chabokyaar.Application.Modules.Inventory.Commands;
using Chabokyaar.Application.Modules.Inventory.DTOs;
using Chabokyaar.UI.Services;
using Chabokyaar.UI.ViewModels.Base;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
namespace Chabokyaar.UI.ViewModels.Inventory;
public partial class ExistingOpeningViewModel : PageViewModelBase
{
    private readonly InitialStockSession? _session;
    private readonly Guid _itemId, _documentId = Guid.NewGuid();
    private bool _draftSaved;
    public string Title { get; } = "";
    [ObservableProperty] private string cost = "";
    public ObservableCollection<AllocationEditor> Allocations { get; } = [];
    public event Action? CloseRequested;
    public ExistingOpeningViewModel() { }
    public ExistingOpeningViewModel(InitialStockSession session, Guid itemId, string title, IReadOnlyList<WarehouseDto> warehouses)
    { _session = session; _itemId = itemId; Title = title; foreach (var warehouse in warehouses) Allocations.Add(new(warehouse.Id, warehouse.Name, "")); }
    [RelayCommand] private Task PostAsync() => RunSafeAsync(async token =>
    {
        if (_session is null) return;
        if (!_draftSaved)
        {
            var lines = Allocations.Where(item => !string.IsNullOrWhiteSpace(item.Quantity)).Select(item => new StockLineInputDto(_itemId, VariantEditor.Parse(item.Quantity) ?? 0, item.WarehouseId, UnitCostTomans: VariantEditor.Parse(Cost))).ToImmutableArray();
            var draft = await _session.Command<SaveStockDraftCommand, InventoryResult<StockDocumentDto>>(new(_documentId, StockOperation.Opening, lines), token);
            if (draft.Error is not null) { Error = new("افتتاحیه ذخیره نشد.", draft.Error.Message, "اصلاح و تلاش مجدد"); return; }
            _draftSaved = true;
        }
        var result = await _session.Command<PostStockDocumentCommand, InventoryResult<StockDocumentDto>>(new(_documentId), token);
        if (result.Error is not null) { _draftSaved = false; Error = new("افتتاحیه ثبت نشد.", result.Error.Message, "اصلاح و تلاش مجدد"); return; }
        CloseRequested?.Invoke();
    }, "نتیجه افتتاحیه مشخص نشد.", "دوباره تلاش کنید.");
}
