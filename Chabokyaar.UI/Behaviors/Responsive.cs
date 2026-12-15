using System.Windows;

namespace Chabokyaar.UI.Behaviors;

public enum Breakpoint
{
    Compact,
    Medium,
    Expanded
}

public static class Responsive
{
    public const double CompactMax = 720;
    public const double MediumMax  = 1100;

    public static readonly DependencyProperty BreakpointProperty =
        DependencyProperty.RegisterAttached(
            "Breakpoint",
            typeof(Breakpoint),
            typeof(Responsive),
            new FrameworkPropertyMetadata(
                Breakpoint.Expanded,
                FrameworkPropertyMetadataOptions.Inherits));

    public static Breakpoint GetBreakpoint(DependencyObject d) => (Breakpoint)d.GetValue(BreakpointProperty);
    public static void SetBreakpoint(DependencyObject d, Breakpoint value) => d.SetValue(BreakpointProperty, value);
}

public static class ResponsiveHost
{
    public static readonly DependencyProperty IsEnabledProperty =
        DependencyProperty.RegisterAttached(
            "IsEnabled",
            typeof(bool),
            typeof(ResponsiveHost),
            new PropertyMetadata(false, OnIsEnabledChanged));

    public static bool GetIsEnabled(DependencyObject d) => (bool)d.GetValue(IsEnabledProperty);
    public static void SetIsEnabled(DependencyObject d, bool value) => d.SetValue(IsEnabledProperty, value);

    private static void OnIsEnabledChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not FrameworkElement fe) return;

        if ((bool)e.NewValue)
        {
            fe.SizeChanged += OnSizeChanged;
            fe.Loaded += OnLoaded;
            if (fe.IsLoaded) Update(fe);
        }
        else
        {
            fe.SizeChanged -= OnSizeChanged;
            fe.Loaded -= OnLoaded;
        }
    }

    private static void OnLoaded(object sender, RoutedEventArgs e) => Update((FrameworkElement)sender);
    private static void OnSizeChanged(object sender, SizeChangedEventArgs e) => Update((FrameworkElement)sender);

    private static void Update(FrameworkElement fe)
    {
        var width = fe.ActualWidth;
        var bp = width < Responsive.CompactMax ? Breakpoint.Compact
               : width < Responsive.MediumMax  ? Breakpoint.Medium
               : Breakpoint.Expanded;

        if (Responsive.GetBreakpoint(fe) != bp)
            Responsive.SetBreakpoint(fe, bp);
    }
}
