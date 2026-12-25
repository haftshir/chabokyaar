using System.Windows;

namespace Chabokyaar.UI.Views.Shells;

public class PagedDataPageShell : StatePageShellBase
{
    static PagedDataPageShell()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(PagedDataPageShell), new FrameworkPropertyMetadata(typeof(PagedDataPageShell)));
    }

    public static readonly DependencyProperty SummaryStripContentProperty = DependencyProperty.Register(
        nameof(SummaryStripContent), typeof(UIElement), typeof(PagedDataPageShell));

    public UIElement? SummaryStripContent
    {
        get => (UIElement?)GetValue(SummaryStripContentProperty);
        set => SetValue(SummaryStripContentProperty, value);
    }

    public static readonly DependencyProperty FilterBarContentProperty = DependencyProperty.Register(
        nameof(FilterBarContent), typeof(UIElement), typeof(PagedDataPageShell));

    public UIElement? FilterBarContent
    {
        get => (UIElement?)GetValue(FilterBarContentProperty);
        set => SetValue(FilterBarContentProperty, value);
    }

    public static readonly DependencyProperty DataContentProperty = DependencyProperty.Register(
        nameof(DataContent), typeof(UIElement), typeof(PagedDataPageShell));

    public UIElement? DataContent
    {
        get => (UIElement?)GetValue(DataContentProperty);
        set => SetValue(DataContentProperty, value);
    }

    public static readonly DependencyProperty ShowPaginationProperty = DependencyProperty.Register(
        nameof(ShowPagination), typeof(bool), typeof(PagedDataPageShell), new PropertyMetadata(true));

    public bool ShowPagination
    {
        get => (bool)GetValue(ShowPaginationProperty);
        set => SetValue(ShowPaginationProperty, value);
    }
}
