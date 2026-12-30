namespace Chabokyaar.UI.ViewModels.AiFragrance;

public sealed partial class WorkshopSettingsViewModel
{
    partial void LoadDesignData()
    {
        SyncChipSelections();
        Loaded = true;
    }
}
