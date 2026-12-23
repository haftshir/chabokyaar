using System.Windows; using Chabokyaar.UI.ViewModels.Treasury;
namespace Chabokyaar.UI.Views.Treasury; public partial class TreasuryTransfersView : System.Windows.Controls.UserControl { public TreasuryTransfersView() => InitializeComponent(); private async void OnLoaded(object sender, RoutedEventArgs e) { if (DataContext is TreasuryTransfersViewModel vm) await vm.ReloadAsync(); } }
