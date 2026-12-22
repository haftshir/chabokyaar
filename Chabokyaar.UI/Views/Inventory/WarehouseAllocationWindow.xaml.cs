using System.Windows;
using Chabokyaar.UI.ViewModels.Inventory;

namespace Chabokyaar.UI.Views.Inventory;

public partial class WarehouseAllocationWindow : Window
{
    public WarehouseAllocationWindow() => InitializeComponent();
    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (DataContext is WarehouseAllocationViewModel vm) vm.Accepted += () => DialogResult = true;
    }
}
