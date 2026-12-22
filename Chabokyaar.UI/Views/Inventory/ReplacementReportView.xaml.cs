using System.Windows;
using System.Windows.Controls;
using Chabokyaar.UI.ViewModels.Inventory;
namespace Chabokyaar.UI.Views.Inventory;
public partial class ReplacementReportView : UserControl
{
    public ReplacementReportView() => InitializeComponent();
    private async void OnLoaded(object sender, RoutedEventArgs e) { if (DataContext is InventoryInsightViewModel vm) await vm.ReloadAsync(); }
}
