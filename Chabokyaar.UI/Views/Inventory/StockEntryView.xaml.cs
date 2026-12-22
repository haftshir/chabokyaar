using System.Windows;
using System.Windows.Controls;
using Chabokyaar.UI.ViewModels.Inventory;
namespace Chabokyaar.UI.Views.Inventory;
public partial class StockEntryView : UserControl
{
    public StockEntryView() => InitializeComponent();
    private void OnLoaded(object sender, RoutedEventArgs e) { if (DataContext is StockEntryViewModel vm) vm.Open(); }
}
