using System.Windows;
using Chabokyaar.UI.ViewModels.Commerce;
using Chabokyaar.UI.Views.Shells;

namespace Chabokyaar.UI.Views.Commerce;

public partial class PurchaseSupplierPickerView : ModalDrawerFormShell
{
    public PurchaseSupplierPickerView() => InitializeComponent();

    private async void OnViewLoaded(object sender, RoutedEventArgs e)
    {
        if (DataContext is PurchaseSupplierPickerViewModel vm)
            await vm.InitializeAsync();
    }
}
