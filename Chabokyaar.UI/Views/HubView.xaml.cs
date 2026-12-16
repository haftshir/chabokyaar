using System.Windows.Controls;
using System.Windows.Input;
using Chabokyaar.UI.ViewModels;

namespace Chabokyaar.UI.Views;

public partial class HubView : UserControl
{
    public HubView() => InitializeComponent();

    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (DataContext is not HubViewModel vm) return;
        if (e.Key == Key.F5)
        {
            vm.ReloadCommand.Execute(null);
            e.Handled = true;
        }
    }
}
