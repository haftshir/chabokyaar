using System.Windows;
using System.Windows.Controls;
using Chabokyaar.UI.ViewModels.Inventory;
namespace Chabokyaar.UI.Views.Inventory;
public partial class InventoryOverviewView : UserControl
{
    public InventoryOverviewView() => InitializeComponent();
    private async void OnLoaded(object sender, RoutedEventArgs e) { if (DataContext is InventoryOverviewViewModel vm) await vm.ReloadAsync(); }
}
