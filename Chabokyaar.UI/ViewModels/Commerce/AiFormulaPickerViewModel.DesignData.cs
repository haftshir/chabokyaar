using Chabokyaar.Application.Modules.Commerce.DTOs;

namespace Chabokyaar.UI.ViewModels.Commerce;

public sealed partial class AiFormulaPickerViewModel
{
    partial void LoadDesignData()
    {
        Formulas =
        [
            new(new AiFormulaDto(
                Guid.NewGuid(),
                "فرمول خنک و چوبی روزانه",
                "ترکیب متعادل مرکبات و چوب سدر با ماندگاری بالا",
                [
                    new AiFormulaIngredientDto(Guid.NewGuid(), "اونتوس", "A++", 60m, 15m, 180m, true),
                    new AiFormulaIngredientDto(Guid.NewGuid(), "دیور ساواج", "A+", 40m, 10m, 120m, true)
                ],
                true))
        ];
        SelectedFormula = Formulas[0];
        Loaded = true;
    }
}
