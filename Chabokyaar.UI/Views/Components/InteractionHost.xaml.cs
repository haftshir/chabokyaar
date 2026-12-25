using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using Chabokyaar.UI.Services;

namespace Chabokyaar.UI.Views.Components;

public partial class InteractionHost : UserControl
{
    public InteractionHost()
    {
        InitializeComponent();
    }

    private void OnSurfaceLoaded(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement surface)
        {
            Dispatcher.InvokeAsync(() =>
            {
                if (surface is { IsVisible: true, DataContext: InteractionEntry { IsActive: true } })
                    surface.MoveFocus(new TraversalRequest(FocusNavigationDirection.First));
            }, DispatcherPriority.Input);
        }
    }
}
