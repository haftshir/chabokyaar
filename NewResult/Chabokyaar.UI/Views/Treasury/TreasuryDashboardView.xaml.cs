using System.Windows;
using Chabokyaar.UI.ViewModels.Treasury;
namespace Chabokyaar.UI.Views.Treasury;
public partial class TreasuryDashboardView : System.Windows.Controls.UserControl { public TreasuryDashboardView() => InitializeComponent(); private async void OnLoaded(object sender, RoutedEventArgs e) { if (DataContext is TreasuryDashboardViewModel vm) await vm.ReloadAsync(); } }
