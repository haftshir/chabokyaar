using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Chabokyaar.UI.Views.Components;

public sealed class PageHeaderBar : Control
{
    public static readonly DependencyProperty BackButtonStyleProperty = DependencyProperty.Register(
        nameof(BackButtonStyle), typeof(Style), typeof(PageHeaderBar));

    public Style? BackButtonStyle
    {
        get => (Style?)GetValue(BackButtonStyleProperty);
        set => SetValue(BackButtonStyleProperty, value);
    }

    public static readonly DependencyProperty TitleProperty = DependencyProperty.Register(
        nameof(Title), typeof(string), typeof(PageHeaderBar));

    public string? Title
    {
        get => (string?)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public static readonly DependencyProperty SubtitleProperty = DependencyProperty.Register(
        nameof(Subtitle), typeof(string), typeof(PageHeaderBar));

    public string? Subtitle
    {
        get => (string?)GetValue(SubtitleProperty);
        set => SetValue(SubtitleProperty, value);
    }

    public static readonly DependencyProperty BreadcrumbProperty = DependencyProperty.Register(
        nameof(Breadcrumb), typeof(string), typeof(PageHeaderBar));

    public string? Breadcrumb
    {
        get => (string?)GetValue(BreadcrumbProperty);
        set => SetValue(BreadcrumbProperty, value);
    }

    public static readonly DependencyProperty ShowBackButtonProperty = DependencyProperty.Register(
        nameof(ShowBackButton), typeof(bool), typeof(PageHeaderBar), new PropertyMetadata(false));

    public bool ShowBackButton
    {
        get => (bool)GetValue(ShowBackButtonProperty);
        set => SetValue(ShowBackButtonProperty, value);
    }

    public static readonly DependencyProperty BackCommandProperty = DependencyProperty.Register(
        nameof(BackCommand), typeof(ICommand), typeof(PageHeaderBar));

    public ICommand? BackCommand
    {
        get => (ICommand?)GetValue(BackCommandProperty);
        set => SetValue(BackCommandProperty, value);
    }

    public static readonly DependencyProperty SecondaryActionsProperty = DependencyProperty.Register(
        nameof(SecondaryActions), typeof(object), typeof(PageHeaderBar));

    public object? SecondaryActions
    {
        get => (object?)GetValue(SecondaryActionsProperty);
        set => SetValue(SecondaryActionsProperty, value);
    }

    public static readonly DependencyProperty PrimaryActionTextProperty = DependencyProperty.Register(
        nameof(PrimaryActionText), typeof(string), typeof(PageHeaderBar), new PropertyMetadata("اقدام اصلی"));

    public string PrimaryActionText
    {
        get => (string)GetValue(PrimaryActionTextProperty);
        set => SetValue(PrimaryActionTextProperty, value);
    }

    public static readonly DependencyProperty PrimaryActionCommandProperty = DependencyProperty.Register(
        nameof(PrimaryActionCommand), typeof(ICommand), typeof(PageHeaderBar));

    public ICommand? PrimaryActionCommand
    {
        get => (ICommand?)GetValue(PrimaryActionCommandProperty);
        set => SetValue(PrimaryActionCommandProperty, value);
    }

    public static readonly DependencyProperty PrimaryActionIconProperty = DependencyProperty.Register(
        nameof(PrimaryActionIcon), typeof(Geometry), typeof(PageHeaderBar));

    public Geometry? PrimaryActionIcon
    {
        get => (Geometry?)GetValue(PrimaryActionIconProperty);
        set => SetValue(PrimaryActionIconProperty, value);
    }
}
