using Chabokyaar.Application.Modules.Inventory.DTOs;
using Chabokyaar.UI.Helpers;
using Chabokyaar.UI.Views.Components;

namespace Chabokyaar.UI.ViewModels.Inventory;

public sealed record WarehouseRow(WarehouseDto Source, WarehouseDefaultsDto Defaults)
{
    public string DisplayCode => PersianDigits.ToFa(Source.Code);

    public string Roles => (Defaults.GeneralId == Source.Id, Defaults.PurchaseId == Source.Id) switch
    {
        (true, true) => "عمومی، خرید",
        (true, false) => "عمومی",
        (false, true) => "خرید",
        _ => "—"
    };

    public string Status => Source.IsActive ? "فعال" : "غیرفعال";
    public BadgeTone StatusTone => Source.IsActive ? BadgeTone.Success : BadgeTone.Neutral;
    public string ToggleLabel => Source.IsActive ? "غیرفعال‌سازی" : "فعال‌سازی";
}
