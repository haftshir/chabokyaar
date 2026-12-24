using System.Collections.Immutable;
using Chabokyaar.Application.Modules.Treasury.DTOs;
namespace Chabokyaar.UI.ViewModels.Treasury;
public partial class TreasuryDashboardViewModel
{
    partial void LoadDesignData()
    {
        var cash = new TreasuryResourceDto(Guid.NewGuid(), TreasuryResourceKind.CashBox, "صندوق اصلی", null, null, null, null, 25_000_000, Guid.NewGuid(), true, true, null);
        var bank = new TreasuryResourceDto(Guid.NewGuid(), TreasuryResourceKind.BankAccount, "حساب جاری ملت", "ملت", null, null, null, 100_000_000, Guid.NewGuid(), true, false, null);
        Dashboard = new(125_000_000, ImmutableArray.Create(cash, bank), ImmutableArray<TreasuryLedgerRowDto>.Empty); OnPropertyChanged(nameof(TotalBalance)); OnPropertyChanged(nameof(Resources)); Loaded = true;
    }
}
