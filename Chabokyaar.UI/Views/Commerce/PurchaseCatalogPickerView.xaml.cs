using System.Windows;
using Chabokyaar.UI.ViewModels.Commerce;
using Chabokyaar.UI.Views.Shells;

namespace Chabokyaar.UI.Views.Commerce;

public partial class PurchaseCatalogPickerView : ModalDrawerFormShell
{
    public PurchaseCatalogPickerView() => InitializeComponent();

    private async void OnViewLoaded(object sender, RoutedEventArgs e)
    {
        if (DataContext is PurchaseCatalogPickerViewModel vm)
            await vm.InitializeAsync();
    }
}
