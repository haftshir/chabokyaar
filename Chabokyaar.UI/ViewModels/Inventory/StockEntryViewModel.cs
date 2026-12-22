using Chabokyaar.UI.Services;
using Chabokyaar.UI.ViewModels.Base;
using CommunityToolkit.Mvvm.Input;
namespace Chabokyaar.UI.ViewModels.Inventory;
public partial class StockEntryViewModel : PageViewModelBase
{
    private readonly InitialStockSession? _session;
    public StockEntryViewModel() { }
    public StockEntryViewModel(InitialStockSession session) { _session = session; }
    [RelayCommand] public void Open() => _session?.Open(false);
}
