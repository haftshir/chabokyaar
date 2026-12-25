using System.Windows;

namespace Chabokyaar.UI.Views.Shells;

public class SplitMasterDetailShell : StatePageShellBase
{
    static SplitMasterDetailShell()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(SplitMasterDetailShell), new FrameworkPropertyMetadata(typeof(SplitMasterDetailShell)));
    }

    public static readonly DependencyProperty MasterContentProperty = DependencyProperty.Register(
        nameof(MasterContent), typeof(UIElement), typeof(SplitMasterDetailShell));

    public UIElement? MasterContent
    {
        get => (UIElement?)GetValue(MasterContentProperty);
        set => SetValue(MasterContentProperty, value);
    }

    public static readonly DependencyProperty DetailContentProperty = DependencyProperty.Register(
        nameof(DetailContent), typeof(UIElement), typeof(SplitMasterDetailShell));

    public UIElement? DetailContent
    {
        get => (UIElement?)GetValue(DetailContentProperty);
        set => SetValue(DetailContentProperty, value);
    }

    public static readonly DependencyProperty MasterWidthProperty = DependencyProperty.Register(
        nameof(MasterWidth), typeof(GridLength), typeof(SplitMasterDetailShell), new PropertyMetadata(new GridLength(2, GridUnitType.Star)));

    public GridLength MasterWidth
    {
        get => (GridLength)GetValue(MasterWidthProperty);
        set => SetValue(MasterWidthProperty, value);
    }
}
