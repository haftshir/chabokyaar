using System.Windows;
using System.Windows.Controls;
using Chabokyaar.UI.ViewModels.Inventory;
namespace Chabokyaar.UI.Views.Inventory;
public partial class WarehouseManagementView : UserControl
{
    public WarehouseManagementView() => InitializeComponent();
    private async void OnLoaded(object sender, RoutedEventArgs e) { if (DataContext is WarehouseManagementViewModel vm) await vm.ReloadAsync(); }
}
