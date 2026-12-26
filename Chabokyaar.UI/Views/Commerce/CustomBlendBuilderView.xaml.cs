using System.Windows;
using Chabokyaar.UI.ViewModels.Commerce;
using Chabokyaar.UI.Views.Shells;

namespace Chabokyaar.UI.Views.Commerce;

public partial class CustomBlendBuilderView : ModalDrawerFormShell
{
    public CustomBlendBuilderView() => InitializeComponent();

    private async void OnViewLoaded(object sender, RoutedEventArgs e)
    {
        if (DataContext is CustomBlendBuilderViewModel vm)
            await vm.InitializeAsync();
    }
}
