using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media.Animation;
using Chabokyaar.UI.Services;

namespace Chabokyaar.UI.Views.Components;

public partial class ToastHost : UserControl
{
    public ToastHost() => InitializeComponent();

    private void OnMessageUpdated(object sender, DataTransferEventArgs args)
    {
        BeginAnimation(OpacityProperty, null);
        if (DataContext is ToastService { Message: not null } && !ThemeService.ReducedMotion)
            BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, ThemeService.FadeDuration)
                { FillBehavior = FillBehavior.Stop });
    }
}
