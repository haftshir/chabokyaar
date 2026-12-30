namespace Chabokyaar.UI.ViewModels.AiFragrance;

public sealed partial class AtelierDashboardViewModel
{
    partial void LoadDesignData()
    {
        ReadyEssenceCount = 10m;
        PerfumesWithImageCount = 10m;
        SavedFormulasCount = 6m;
        ShortageNoticeText = "۱ فرمول مشتری دارای کسری اسانس است.";
        IsEmpty = false;
        Loaded = true;
    }
}
