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
    public static readonly DependencyProperty ActionLabelProperty = DependencyProperty.Register(
        nameof(ActionLabel), typeof(string), typeof(EmptyStateView), new PropertyMetadata(null, OnActionChanged));
    public static readonly DependencyProperty ActionProperty = DependencyProperty.Register(
        nameof(Action), typeof(ICommand), typeof(EmptyStateView), new PropertyMetadata(null, OnActionChanged));
    public static readonly DependencyProperty IconProperty = DependencyProperty.Register(nameof(Icon), typeof(Geometry), typeof(EmptyStateView));

    public string? Title { get => (string?)GetValue(TitleProperty); set => SetValue(TitleProperty, value); }
    public string? Message { get => (string?)GetValue(MessageProperty); set => SetValue(MessageProperty, value); }
    public string? ActionLabel { get => (string?)GetValue(ActionLabelProperty); set => SetValue(ActionLabelProperty, value); }
    public ICommand? Action { get => (ICommand?)GetValue(ActionProperty); set => SetValue(ActionProperty, value); }
    public Geometry? Icon { get => (Geometry?)GetValue(IconProperty); set => SetValue(IconProperty, value); }

    public static readonly DependencyProperty PrimaryActionCommandProperty = DependencyProperty.Register(
        nameof(PrimaryActionCommand), typeof(ICommand), typeof(EmptyStateView), new PropertyMetadata(null, OnActionChanged));
    public static readonly DependencyProperty PrimaryActionTextProperty = DependencyProperty.Register(
        nameof(PrimaryActionText), typeof(string), typeof(EmptyStateView), new PropertyMetadata(null, OnActionChanged));

    private static readonly DependencyPropertyKey EffectiveCommandPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(EffectiveCommand), typeof(ICommand), typeof(EmptyStateView), new PropertyMetadata(null));
    private static readonly DependencyPropertyKey EffectiveActionTextPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(EffectiveActionText), typeof(string), typeof(EmptyStateView), new PropertyMetadata("ایجاد مورد جدید"));
    public static readonly DependencyProperty EffectiveCommandProperty = EffectiveCommandPropertyKey.DependencyProperty;
    public static readonly DependencyProperty EffectiveActionTextProperty = EffectiveActionTextPropertyKey.DependencyProperty;

    public ICommand? PrimaryActionCommand
    {
        get => (ICommand?)GetValue(PrimaryActionCommandProperty);
        set => SetValue(PrimaryActionCommandProperty, value);
    }

    public string? PrimaryActionText
    {
        get => (string?)GetValue(PrimaryActionTextProperty);
        set => SetValue(PrimaryActionTextProperty, value);
    }

    public ICommand? EffectiveCommand => (ICommand?)GetValue(EffectiveCommandProperty);
    public string EffectiveActionText => (string)GetValue(EffectiveActionTextProperty);

    private static void OnActionChanged(DependencyObject owner, DependencyPropertyChangedEventArgs args)
    {
        var view = (EmptyStateView)owner;
        view.SetValue(EffectiveCommandPropertyKey, view.PrimaryActionCommand ?? view.Action);
        view.SetValue(EffectiveActionTextPropertyKey, view.PrimaryActionText ?? view.ActionLabel ?? "ایجاد مورد جدید");
    }
}
