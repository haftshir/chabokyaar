using System.Windows;
using System.Windows.Controls;
using Chabokyaar.UI.ViewModels.Platform;

namespace Chabokyaar.UI.Views.Platform;

public partial class PlatformDashboardView : UserControl
{
    public PlatformDashboardView() => InitializeComponent();

    private void LoadDashboard(object sender, RoutedEventArgs args)
    {
        if (DataContext is PlatformDashboardViewModel model && model.LoadCommand.CanExecute(null))
            model.LoadCommand.Execute(null);
    }
}
