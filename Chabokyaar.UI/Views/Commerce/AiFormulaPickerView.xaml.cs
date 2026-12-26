using System.Windows;
using Chabokyaar.UI.ViewModels.Commerce;
using Chabokyaar.UI.Views.Shells;

namespace Chabokyaar.UI.Views.Commerce;

public partial class AiFormulaPickerView : ModalDrawerFormShell
{
    public AiFormulaPickerView() => InitializeComponent();

    private async void OnViewLoaded(object sender, RoutedEventArgs e)
    {
        if (DataContext is AiFormulaPickerViewModel vm)
            await vm.InitializeAsync();
    }
}
