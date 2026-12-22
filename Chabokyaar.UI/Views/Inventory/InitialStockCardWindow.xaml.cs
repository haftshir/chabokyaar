using System.Windows;
using System.ComponentModel;
using Chabokyaar.UI.ViewModels.Inventory;
namespace Chabokyaar.UI.Views.Inventory;
public partial class InitialStockCardWindow : Window
{
    private bool completed;
    public InitialStockCardWindow() => InitializeComponent();
    private void OnSizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (FormContainer is null) return;
        var breakpoint = (double)FindResource("Breakpoint.MediumMax");
        FormContainer.Width = Math.Max(0, e.NewSize.Width * (e.NewSize.Width > breakpoint ? 0.5 : 2.0 / 3.0) - 48);
    }
    private async void OnLoaded(object sender, RoutedEventArgs e)
    { if (DataContext is InitialStockCardViewModel vm) { vm.CloseRequested += () => { completed = true; DialogResult = true; }; vm.CancelRequested += Close; await vm.LoadAsync(); } }
    private void OnClosing(object? sender, CancelEventArgs e)
    { if (DataContext is InitialStockCardViewModel vm && !completed) { if (vm.IsBusy && !vm.Saved) { e.Cancel = true; return; } if (vm.HasUnsavedChanges && MessageBox.Show(vm.UnsavedChangesDescription, "خروج از فرم", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) e.Cancel = true; } }
}
