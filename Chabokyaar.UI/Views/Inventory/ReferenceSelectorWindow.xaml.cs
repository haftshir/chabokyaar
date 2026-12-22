using System.Windows;
using System.ComponentModel;
using Chabokyaar.UI.ViewModels.Inventory;
namespace Chabokyaar.UI.Views.Inventory;
public partial class ReferenceSelectorWindow : Window
{
    private bool completed;
    public ReferenceSelectorWindow() => InitializeComponent();
    private async void OnLoaded(object sender, RoutedEventArgs e)
    { if (DataContext is ReferenceSelectorViewModel vm) { vm.CloseRequested += () => { completed = true; DialogResult = true; }; await vm.ReloadAsync(); } }
    private void OnClosing(object? sender, CancelEventArgs e)
    { if (DataContext is ReferenceSelectorViewModel vm && !completed) { if (vm.IsBusy && !completed) e.Cancel = true; } }
}
