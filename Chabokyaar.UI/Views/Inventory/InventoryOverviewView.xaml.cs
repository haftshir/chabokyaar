using System.Windows;
using System.Windows.Controls;
using Chabokyaar.UI.ViewModels.Inventory;
namespace Chabokyaar.UI.Views.Inventory;
public partial class InventoryOverviewView : UserControl
{
    public InventoryOverviewView() => InitializeComponent();
    private async void OnLoaded(object sender, RoutedEventArgs e) { if (DataContext is InventoryOverviewViewModel vm) await vm.ReloadAsync(); }
    private async void OnOperation(object sender, RoutedEventArgs e)
    { if (DataContext is InventoryOverviewViewModel vm && sender is Button button && Enum.TryParse<StockEditorMode>(button.Tag?.ToString(), out var mode)) await vm.OpenOperationAsync(mode); }
    private async void OnRowOperation(object sender, RoutedEventArgs e)
    { if (DataContext is InventoryOverviewViewModel vm && sender is Button button && button.DataContext is InventoryRow row && Enum.TryParse<StockEditorMode>(button.Tag?.ToString(), out var mode)) await vm.OpenOperationAsync(mode, row); }
    private void OnMore(object sender, RoutedEventArgs e)
    { if (sender is Button button && button.ContextMenu is { } menu) { menu.PlacementTarget = button; menu.DataContext = button.DataContext; menu.Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom; menu.IsOpen = true; } }
    private async void OnMenuOperation(object sender, RoutedEventArgs e)
    { if (DataContext is InventoryOverviewViewModel vm && sender is MenuItem item && item.DataContext is InventoryRow row && Enum.TryParse<StockEditorMode>(item.Tag?.ToString(), out var mode)) await vm.OpenOperationAsync(mode, row); }
    private async void OnReplacementPrice(object sender, RoutedEventArgs e)
    { if (DataContext is InventoryOverviewViewModel vm && sender is MenuItem item && item.DataContext is InventoryRow row) await vm.OpenReplacementPriceAsync(row); }
}
