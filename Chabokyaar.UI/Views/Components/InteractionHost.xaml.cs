using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using Chabokyaar.UI.Services;

namespace Chabokyaar.UI.Views.Components;

public partial class InteractionHost : UserControl
{
    public static readonly DependencyProperty EntryProperty = DependencyProperty.RegisterAttached(
        "Entry", typeof(InteractionEntry), typeof(InteractionHost),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.Inherits));

    public static InteractionEntry? GetEntry(DependencyObject element)
        => (InteractionEntry?)element.GetValue(EntryProperty);

    public static void SetEntry(DependencyObject element, InteractionEntry? entry)
        => element.SetValue(EntryProperty, entry);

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
