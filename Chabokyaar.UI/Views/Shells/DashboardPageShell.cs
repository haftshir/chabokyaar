using System.Windows;

namespace Chabokyaar.UI.Views.Shells;

public class DashboardPageShell : StatePageShellBase
{
    static DashboardPageShell()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(DashboardPageShell), new FrameworkPropertyMetadata(typeof(DashboardPageShell)));
    }

    public static readonly DependencyProperty KpiCardsContentProperty = DependencyProperty.Register(
        nameof(KpiCardsContent), typeof(UIElement), typeof(DashboardPageShell));

    public UIElement? KpiCardsContent
    {
        get => (UIElement?)GetValue(KpiCardsContentProperty);
        set => SetValue(KpiCardsContentProperty, value);
    }

    public static readonly DependencyProperty QuickActionsContentProperty = DependencyProperty.Register(
        nameof(QuickActionsContent), typeof(UIElement), typeof(DashboardPageShell));

    public UIElement? QuickActionsContent
    {
        get => (UIElement?)GetValue(QuickActionsContentProperty);
        set => SetValue(QuickActionsContentProperty, value);
    }

    public static readonly DependencyProperty MainWidgetsContentProperty = DependencyProperty.Register(
        nameof(MainWidgetsContent), typeof(UIElement), typeof(DashboardPageShell));

    public UIElement? MainWidgetsContent
    {
        get => (UIElement?)GetValue(MainWidgetsContentProperty);
        set => SetValue(MainWidgetsContentProperty, value);
    }
}
