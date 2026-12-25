using System.Windows;
using Chabokyaar.UI.ViewModels.Inventory;
using Chabokyaar.UI.Views.Shells;

namespace Chabokyaar.UI.Views.Inventory;

public partial class WarehouseManagementView : PagedDataPageShell
{
    public WarehouseManagementView() => InitializeComponent();

    private async void OnLoaded(object sender, RoutedEventArgs args)
    {
        if (DataContext is WarehouseManagementViewModel viewModel && viewModel.ReloadCommand.CanExecute(null))
            await viewModel.ReloadCommand.ExecuteAsync(null);
    }
}
