using System.Windows;
using Chabokyaar.UI.ViewModels.Commerce;
using Chabokyaar.UI.Views.Shells;

namespace Chabokyaar.UI.Views.Commerce;

public partial class SalesCustomerPickerView : ModalDrawerFormShell
{
    public SalesCustomerPickerView() => InitializeComponent();

    private async void OnViewLoaded(object sender, RoutedEventArgs e)
    {
        if (DataContext is SalesCustomerPickerViewModel vm)
            await vm.InitializeAsync();
    }
}
