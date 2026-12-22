using System.Windows;
using System.ComponentModel;
using Chabokyaar.UI.ViewModels.Inventory;
namespace Chabokyaar.UI.Views.Inventory;
public partial class ExistingOpeningWindow : Window
{
    private bool completed;
    public ExistingOpeningWindow() => InitializeComponent();
    private async void OnLoaded(object sender, RoutedEventArgs e)
    { if (DataContext is ExistingOpeningViewModel vm) { vm.CloseRequested += () => { completed = true; DialogResult = true; }; await Task.CompletedTask; } }
    private void OnClosing(object? sender, CancelEventArgs e)
    { if (DataContext is ExistingOpeningViewModel vm && !completed) { if (vm.IsBusy && !completed) e.Cancel = true; } }
}
