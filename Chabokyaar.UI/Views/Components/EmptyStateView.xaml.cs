using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Chabokyaar.UI.Views.Components;

public partial class EmptyStateView : UserControl
{
    public EmptyStateView() => InitializeComponent();

    public static readonly DependencyProperty TitleProperty = DependencyProperty.Register(nameof(Title), typeof(string), typeof(EmptyStateView));
    public static readonly DependencyProperty MessageProperty = DependencyProperty.Register(nameof(Message), typeof(string), typeof(EmptyStateView));
    public static readonly DependencyProperty ActionLabelProperty = DependencyProperty.Register(nameof(ActionLabel), typeof(string), typeof(EmptyStateView));
    public static readonly DependencyProperty ActionProperty = DependencyProperty.Register(nameof(Action), typeof(ICommand), typeof(EmptyStateView));
    public static readonly DependencyProperty IconProperty = DependencyProperty.Register(nameof(Icon), typeof(Geometry), typeof(EmptyStateView));

    public string? Title { get => (string?)GetValue(TitleProperty); set => SetValue(TitleProperty, value); }
    public string? Message { get => (string?)GetValue(MessageProperty); set => SetValue(MessageProperty, value); }
    public string? ActionLabel { get => (string?)GetValue(ActionLabelProperty); set => SetValue(ActionLabelProperty, value); }
    public ICommand? Action { get => (ICommand?)GetValue(ActionProperty); set => SetValue(ActionProperty, value); }
    public Geometry? Icon { get => (Geometry?)GetValue(IconProperty); set => SetValue(IconProperty, value); }
}
