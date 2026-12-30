using Chabokyaar.Application.Modules.Inventory.DTOs;

namespace Chabokyaar.UI.ViewModels.Inventory;

public sealed partial class ReplacementReportViewModel
{
    partial void LoadDesignData()
    {
        ApplyReport(new ReplacementDashboardDto(12, 55, 1350, 45000000, 0,
        [
            new(Guid.Empty, "انبار اصلی", 35, 850, 30000000, 37500000, 0),
            new(Guid.Empty, "ویترین", 20, 500, 15000000, 18750000, 0)
        ]));
        Loaded = true;
    }
}
