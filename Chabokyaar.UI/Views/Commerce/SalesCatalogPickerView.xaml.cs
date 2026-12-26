using System.Windows;
using Chabokyaar.UI.ViewModels.Commerce;
using Chabokyaar.UI.Views.Shells;

namespace Chabokyaar.UI.Views.Commerce;

public partial class SalesCatalogPickerView : ModalDrawerFormShell
{
    public SalesCatalogPickerView() => InitializeComponent();

    private async void OnViewLoaded(object sender, RoutedEventArgs e)
    {
        if (DataContext is SalesCatalogPickerViewModel vm)
            await vm.InitializeAsync();
    }
}
