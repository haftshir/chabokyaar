using System.Windows; using Chabokyaar.UI.ViewModels.Treasury;
namespace Chabokyaar.UI.Views.Treasury; public partial class TreasuryLedgerView : System.Windows.Controls.UserControl { public TreasuryLedgerView() => InitializeComponent(); private async void OnLoaded(object sender, RoutedEventArgs e) { if (DataContext is TreasuryLedgerViewModel vm) await vm.ReloadAsync(); } }
