using Chabokyaar.Application.Modules.Commerce.DTOs;

namespace Chabokyaar.UI.ViewModels.Commerce;

public sealed partial class SalesCustomerPickerViewModel
{
    partial void LoadDesignData()
    {
        Customers =
        [
            new(new SalesCustomerCardDto(Guid.NewGuid(), "مشتری رهگذر", null, 0m, true)),
            new(new SalesCustomerCardDto(Guid.NewGuid(), "سارا محمدی", "09123456789", 2_500_000m, false))
        ];
        Loaded = true;
    }
}
