using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Chabokyaar.UI.ViewModels.Base;

namespace Chabokyaar.UI.Views.Shells;

public class ModalDrawerFormShell : Control
{
    static ModalDrawerFormShell()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ModalDrawerFormShell), new FrameworkPropertyMetadata(typeof(ModalDrawerFormShell)));
    }

    public static readonly DependencyProperty TitleProperty = DependencyProperty.Register(
        nameof(Title), typeof(string), typeof(ModalDrawerFormShell));

    public string? Title
    {
        get => (string?)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public static readonly DependencyProperty FormContentProperty = DependencyProperty.Register(
        nameof(FormContent), typeof(UIElement), typeof(ModalDrawerFormShell));

    public UIElement? FormContent
    {
        get => (UIElement?)GetValue(FormContentProperty);
        set => SetValue(FormContentProperty, value);
    }

    public static readonly DependencyProperty ErrorProperty = DependencyProperty.Register(
        nameof(Error), typeof(PageError), typeof(ModalDrawerFormShell));

    public PageError? Error
    {
        get => (PageError?)GetValue(ErrorProperty);
        set => SetValue(ErrorProperty, value);
    }

    public static readonly DependencyProperty IsBusyProperty = DependencyProperty.Register(
        nameof(IsBusy), typeof(bool), typeof(ModalDrawerFormShell), new PropertyMetadata(false));

    public bool IsBusy
    {
        get => (bool)GetValue(IsBusyProperty);
        set => SetValue(IsBusyProperty, value);
    }

    public static readonly DependencyProperty CancelCommandProperty = DependencyProperty.Register(
        nameof(CancelCommand), typeof(ICommand), typeof(ModalDrawerFormShell));

    public ICommand? CancelCommand
    {
        get => (ICommand?)GetValue(CancelCommandProperty);
        set => SetValue(CancelCommandProperty, value);
    }

    public static readonly DependencyProperty PrimaryActionTextProperty = DependencyProperty.Register(
        nameof(PrimaryActionText), typeof(string), typeof(ModalDrawerFormShell), new PropertyMetadata("ذخیره"));

    public string PrimaryActionText
    {
        get => (string)GetValue(PrimaryActionTextProperty);
        set => SetValue(PrimaryActionTextProperty, value);
    }

    public static readonly DependencyProperty PrimaryActionCommandProperty = DependencyProperty.Register(
        nameof(PrimaryActionCommand), typeof(ICommand), typeof(ModalDrawerFormShell));

    public ICommand? PrimaryActionCommand
    {
        get => (ICommand?)GetValue(PrimaryActionCommandProperty);
        set => SetValue(PrimaryActionCommandProperty, value);
    }
}
