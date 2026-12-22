using Chabokyaar.Application.Modules.Inventory.DTOs;
using Chabokyaar.UI.ViewModels.Base;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Chabokyaar.UI.ViewModels.Inventory;

public partial class WarehouseAllocationViewModel : PageViewModelBase
{
    public IReadOnlyList<WarehouseDto> Warehouses { get; } = [];
    public string Unit { get; } = "";
    public string ProductTitle { get; } = "";
    [ObservableProperty] private WarehouseDto? selectedWarehouse;
    [ObservableProperty] private string quantity = "";
    [ObservableProperty] private string validationMessage = "";
    public AllocationEditor? Result { get; private set; }
    public event Action? Accepted;
    public WarehouseAllocationViewModel() { }
    public WarehouseAllocationViewModel(IReadOnlyList<WarehouseDto> warehouses, string unit, string title, AllocationEditor? previous)
    {
        Warehouses = warehouses; Unit = unit; ProductTitle = title;
        SelectedWarehouse = warehouses.FirstOrDefault(item => item.Id == previous?.WarehouseId);
        Quantity = previous?.Quantity ?? "";
        Loaded = true; IsEmpty = warehouses.Count == 0;
    }
    [RelayCommand] private void Confirm()
    {
        if (SelectedWarehouse is null) { ValidationMessage = "انبار را انتخاب کنید."; return; }
        decimal? value;
        try { value = VariantEditor.Parse(Quantity); }
        catch (FormatException) { value = null; }
        catch (OverflowException) { value = null; }
        if (value is null || value <= 0) { ValidationMessage = "مقدار باید بیشتر از صفر باشد."; return; }
        if (Unit == "عدد" && decimal.Truncate(value.Value) != value) { ValidationMessage = "مقدار تعدادی باید صحیح باشد."; return; }
        if (decimal.Round(value.Value, 3) != value.Value) { ValidationMessage = "حداکثر سه رقم اعشار وارد کنید."; return; }
        Result = new(SelectedWarehouse.Id, SelectedWarehouse.Name, VariantEditor.Format(value));
        Accepted?.Invoke();
    }
}
