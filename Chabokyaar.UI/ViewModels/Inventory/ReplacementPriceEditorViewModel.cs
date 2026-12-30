using Chabokyaar.Application.Abstractions;
using Chabokyaar.Application.Modules.Catalog.Commands;
using Chabokyaar.Application.Modules.Catalog.DTOs;
using Chabokyaar.Application.Modules.Inventory.DTOs;
using Chabokyaar.UI.Helpers;
using Chabokyaar.UI.Services;
using Chabokyaar.UI.ViewModels.Base;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Globalization;

namespace Chabokyaar.UI.ViewModels.Inventory;

public sealed partial class ReplacementPriceEditorViewModel(
    CatalogItemDto item,
    ICommandHandler<SetReplacementPriceCommand, InventoryResult<CatalogItemDto>> save,
    Action<CatalogItemDto> complete) : PageViewModelBase, IDirtyState
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PriceError))]
    private decimal? priceTomans = item.ReplacementPriceRials / 10m;

    [ObservableProperty] private bool showValidationErrors;

    public string ItemName => item.Name;
    public string CurrentPrice => PersianDigits.ToFa((item.ReplacementPriceRials / 10m).ToString("#,##0.###", CultureInfo.InvariantCulture));
    public string? PriceError => PriceTomans is null ? "قیمت را وارد کنید." : null;
    public bool HasUnsavedChanges => PriceTomans != item.ReplacementPriceRials / 10m;
    public string UnsavedChangesDescription => "قیمت جایگزینی ذخیره نشده است.";

    [RelayCommand]
    private async Task SaveAsync()
    {
        ShowValidationErrors = true;
        if (PriceTomans is null)
            return;

        CatalogItemDto? saved = null;
        await RunSafeAsync(async token =>
        {
            var result = await save.HandleAsync(new(item.Id, checked(PriceTomans.Value * 10m)), token);
            if (result.Error is { } error)
                Error = new("قیمت ذخیره نشد.", error.Message, "مبلغ را بررسی و دوباره تلاش کنید.");
            else
                saved = result.Value;
        }, "قیمت ذخیره نشد.", "دوباره تلاش کنید.");

        if (saved is not null)
            complete(saved);
    }
}
