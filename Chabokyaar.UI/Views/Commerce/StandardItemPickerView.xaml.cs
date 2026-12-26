using System.Windows;
using Chabokyaar.UI.ViewModels.Commerce;
using Chabokyaar.UI.Views.Shells;

namespace Chabokyaar.UI.Views.Commerce;

public partial class StandardItemPickerView : ModalDrawerFormShell
{
    public StandardItemPickerView() => InitializeComponent();

    private async void OnViewLoaded(object sender, RoutedEventArgs e)
    {
        if (DataContext is StandardItemPickerViewModel vm)
            await vm.InitializeAsync();
    }
}
