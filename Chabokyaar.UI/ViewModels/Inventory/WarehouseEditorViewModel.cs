using Chabokyaar.Application.Abstractions;
using Chabokyaar.Application.Modules.Inventory.Commands;
using Chabokyaar.Application.Modules.Inventory.DTOs;
using Chabokyaar.UI.Helpers;
using Chabokyaar.UI.Services;
using Chabokyaar.UI.ViewModels.Base;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Chabokyaar.UI.ViewModels.Inventory;

public sealed partial class WarehouseEditorViewModel(
    WarehouseDto? warehouse,
    ICommandHandler<SaveWarehouseCommand, InventoryResult<WarehouseDto>> save,
    Action<WarehouseDto> complete) : PageViewModelBase, IDirtyState
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(NameError))]
    private string name = warehouse?.Name ?? "";

    [ObservableProperty] private string description = warehouse?.Description ?? "";
    [ObservableProperty] private bool showValidationErrors;

    public string DisplayCode => warehouse is null
        ? "هنگام ذخیره ساخته می‌شود"
        : PersianDigits.ToFa(warehouse.Code);

    public string? NameError => string.IsNullOrWhiteSpace(Name) ? "نام انبار را وارد کنید." : null;
    public bool HasUnsavedChanges => Name != (warehouse?.Name ?? "") || Description != (warehouse?.Description ?? "");
    public string UnsavedChangesDescription => "تغییرات انبار ذخیره نشده است.";

    [RelayCommand]
    private async Task SaveAsync()
    {
        ShowValidationErrors = true;
        if (NameError is not null)
            return;

        WarehouseDto? saved = null;
        await RunSafeAsync(async token =>
        {
            var result = await save.HandleAsync(new(new(Name.Trim(), Description.Trim()), warehouse?.Id), token);
            if (result.Error is { } error)
                Error = new("انبار ذخیره نشد.", error.Message, "اطلاعات را بررسی و دوباره تلاش کنید.");
            else
                saved = result.Value;
        }, "انبار ذخیره نشد.", "دوباره تلاش کنید.");

        if (saved is not null)
            complete(saved);
    }
}
