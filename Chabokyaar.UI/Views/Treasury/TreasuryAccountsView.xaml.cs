using System.Windows; using Chabokyaar.UI.ViewModels.Treasury;
namespace Chabokyaar.UI.Views.Treasury; public partial class TreasuryAccountsView : System.Windows.Controls.UserControl { public TreasuryAccountsView() => InitializeComponent(); private async void OnLoaded(object sender, RoutedEventArgs e) { if (DataContext is TreasuryAccountsViewModel vm) await vm.ReloadAsync(); } }
