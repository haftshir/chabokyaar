namespace Chabokyaar.UI.ViewModels.AiFragrance;

public sealed partial class PerfumeShowcaseViewModel
{
    partial void LoadDesignData()
    {
        ActiveFilterTags.Add(new("brand:Dior", "Dior", "برند", "Dior"));
        Loaded = true;
    }
}
