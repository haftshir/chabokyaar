using Chabokyaar.UI.Helpers;

namespace Chabokyaar.UI.ViewModels.Platform;

public sealed partial class PlatformDashboardViewModel
{
    partial void LoadDesignData()
    {
        if (!DesignMode.IsInDesign) return;
        BusinessName = "عطر نمونه";
        UserFullName = "مدیر نمونه";
        ProductCount = "۰";
        ShowFirstProductBanner = Loaded = true;
    }
}
