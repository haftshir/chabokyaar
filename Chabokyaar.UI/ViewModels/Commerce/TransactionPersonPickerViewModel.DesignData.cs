using Core.SharedKernel.Ids;

namespace Chabokyaar.UI.ViewModels.Commerce;

public sealed partial class TransactionPersonPickerViewModel
{
    partial void LoadDesignData()
    {
        SearchText = "نازنین";
        People = [new(PartyId.New(), "نازنین محمدی", true, true, false)];
        Loaded = true;
    }
}
