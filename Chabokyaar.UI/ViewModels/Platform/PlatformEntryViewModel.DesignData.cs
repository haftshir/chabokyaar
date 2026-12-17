using Chabokyaar.Application.Modules.Platform.DTOs;
using Chabokyaar.UI.Helpers;

namespace Chabokyaar.UI.ViewModels.Platform;

public sealed partial class PlatformEntryViewModel
{
    partial void LoadDesignData()
    {
        if (!DesignMode.IsInDesign) return;
        Destination = StartupDestination.Onboarding;
        DatabaseStatus = ServiceStatus = "آماده";
        BusinessName = "عطر نمونه";
        Loaded = true;
    }
}
