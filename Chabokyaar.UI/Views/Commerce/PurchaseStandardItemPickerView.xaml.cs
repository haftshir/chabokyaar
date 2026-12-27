using System.Windows;
using Chabokyaar.UI.ViewModels.Commerce;
using Chabokyaar.UI.Views.Shells;

namespace Chabokyaar.UI.Views.Commerce;

public partial class PurchaseStandardItemPickerView : ModalDrawerFormShell
{
    public PurchaseStandardItemPickerView() => InitializeComponent();

    private async void OnViewLoaded(object sender, RoutedEventArgs e)
    {
        if (DataContext is PurchaseStandardItemPickerViewModel vm)
            await vm.InitializeAsync();
    }
}
