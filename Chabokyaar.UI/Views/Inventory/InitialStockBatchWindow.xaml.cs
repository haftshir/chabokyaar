using System.Windows;
using System.ComponentModel;
using Chabokyaar.UI.ViewModels.Inventory;
namespace Chabokyaar.UI.Views.Inventory;
public partial class InitialStockBatchWindow : Window
{
    private bool completed;
    public InitialStockBatchWindow() => InitializeComponent();
    private async void OnLoaded(object sender, RoutedEventArgs e)
    { if (DataContext is InitialStockBatchViewModel vm) { vm.CloseRequested += () => { completed = true; DialogResult = true; }; await vm.ReloadAsync(); } }
    private void OnClosing(object? sender, CancelEventArgs e)
    { if (DataContext is InitialStockBatchViewModel vm && !completed) { if (vm.IsBusy && !completed) e.Cancel = true; } }
}
