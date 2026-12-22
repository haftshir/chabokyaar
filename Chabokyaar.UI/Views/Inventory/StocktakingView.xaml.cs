using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Chabokyaar.UI.ViewModels.Inventory;
namespace Chabokyaar.UI.Views.Inventory;
public partial class StocktakingView : UserControl
{
    public StocktakingView() => InitializeComponent();
    private async void OnLoaded(object sender, RoutedEventArgs e) { if (DataContext is StocktakingViewModel vm) await vm.ReloadAsync(); }
    private async void OnQuantityLostFocus(object sender, RoutedEventArgs e)
    {
        if (DataContext is StocktakingViewModel vm && sender is TextBox { DataContext: CountEditorRow row }) await vm.ReviewQuantityAsync(row);
    }
    private async void OnQuantityKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter || DataContext is not StocktakingViewModel vm || sender is not TextBox { DataContext: CountEditorRow row }) return;
        e.Handled = true;
        await vm.ReviewQuantityAsync(row);
    }
}
