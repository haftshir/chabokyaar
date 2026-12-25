using Chabokyaar.Application.Abstractions;
using Chabokyaar.Application.Modules.Inventory.Commands;
using Chabokyaar.Application.Modules.Inventory.DTOs;
using Chabokyaar.UI.Services;
using Chabokyaar.UI.ViewModels.Base;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Chabokyaar.UI.ViewModels.Inventory;

public sealed partial class WarehouseDefaultsFormViewModel(
    IReadOnlyList<WarehouseDto> activeWarehouses,
    WarehouseDefaultsDto defaults,
    ICommandHandler<SetWarehouseDefaultsCommand, InventoryResult<WarehouseDefaultsDto>> save,
    Action<WarehouseDefaultsDto> complete) : PageViewModelBase, IDirtyState
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(GeneralError))]
    private Guid? generalId = defaults.GeneralId;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PurchaseError))]
    private Guid? purchaseId = defaults.PurchaseId;

    [ObservableProperty] private bool showValidationErrors;

    public IReadOnlyList<WarehouseDto> ActiveWarehouses { get; } = activeWarehouses;
    public string? GeneralError => GeneralId is null ? "انبار عمومی را انتخاب کنید." : null;
    public string? PurchaseError => PurchaseId is null ? "انبار خرید را انتخاب کنید." : null;
    public bool HasUnsavedChanges => GeneralId != defaults.GeneralId || PurchaseId != defaults.PurchaseId;
    public string UnsavedChangesDescription => "تغییرات انبارهای پیش‌فرض ذخیره نشده است.";

    [RelayCommand]
    private async Task SaveAsync()
    {
        ShowValidationErrors = true;
        if (GeneralId is not { } general || PurchaseId is not { } purchase)
            return;

        WarehouseDefaultsDto? saved = null;
        await RunSafeAsync(async token =>
        {
            var result = await save.HandleAsync(new(general, purchase), token);
            if (result.Error is { } error)
                Error = new("انبارهای پیش‌فرض ذخیره نشدند.", error.Message, "انتخاب‌ها را بررسی کنید.");
            else
                saved = result.Value;
        }, "انبارهای پیش‌فرض ذخیره نشدند.", "دوباره تلاش کنید.");

        if (saved is not null)
            complete(saved);
    }
}
