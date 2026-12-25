using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using Chabokyaar.UI.Views.Components;
using Chabokyaar.UI.ViewModels.Base;

namespace Chabokyaar.UI.Views.Shells;

public abstract class StatePageShellBase : PageShellBase
{
    public static readonly DependencyProperty IsBusyProperty = DependencyProperty.Register(
        nameof(IsBusy), typeof(bool), typeof(StatePageShellBase), new PropertyMetadata(false, OnStateChanged));

    public bool IsBusy
    {
        get => (bool)GetValue(IsBusyProperty);
        set => SetValue(IsBusyProperty, value);
    }

    public static readonly DependencyProperty IsEmptyProperty = DependencyProperty.Register(
        nameof(IsEmpty), typeof(bool), typeof(StatePageShellBase), new PropertyMetadata(false, OnStateChanged));

    public bool IsEmpty
    {
        get => (bool)GetValue(IsEmptyProperty);
        set => SetValue(IsEmptyProperty, value);
    }

    public static readonly DependencyProperty HasErrorProperty = DependencyProperty.Register(
        nameof(HasError), typeof(bool), typeof(StatePageShellBase), new PropertyMetadata(false, OnStateChanged));

    public bool HasError
    {
        get => (bool)GetValue(HasErrorProperty);
        set => SetValue(HasErrorProperty, value);
    }

    public static readonly DependencyProperty HasLoadedContentProperty = DependencyProperty.Register(
        nameof(HasLoadedContent), typeof(bool), typeof(StatePageShellBase), new PropertyMetadata(false, OnStateChanged));

    public bool HasLoadedContent
    {
        get => (bool)GetValue(HasLoadedContentProperty);
        set => SetValue(HasLoadedContentProperty, value);
    }

    public static readonly DependencyProperty ErrorProperty = DependencyProperty.Register(
        nameof(Error), typeof(PageError), typeof(StatePageShellBase));

    public PageError? Error
    {
        get => (PageError?)GetValue(ErrorProperty);
        set => SetValue(ErrorProperty, value);
    }

    public static readonly DependencyProperty RetryCommandProperty = DependencyProperty.Register(
        nameof(RetryCommand), typeof(ICommand), typeof(StatePageShellBase));

    public ICommand? RetryCommand
    {
        get => (ICommand?)GetValue(RetryCommandProperty);
        set => SetValue(RetryCommandProperty, value);
    }

    public static readonly DependencyProperty EmptyTitleProperty = DependencyProperty.Register(
        nameof(EmptyTitle), typeof(string), typeof(StatePageShellBase), new PropertyMetadata("داده‌ای یافت نشد"));

    public string EmptyTitle
    {
        get => (string)GetValue(EmptyTitleProperty);
        set => SetValue(EmptyTitleProperty, value);
    }

    public static readonly DependencyProperty EmptyMessageProperty = DependencyProperty.Register(
        nameof(EmptyMessage), typeof(string), typeof(StatePageShellBase), new PropertyMetadata("برای شروع، مورد جدیدی اضافه کنید یا فیلترها را تغییر دهید."));

    public string EmptyMessage
    {
        get => (string)GetValue(EmptyMessageProperty);
        set => SetValue(EmptyMessageProperty, value);
    }

    public static readonly DependencyProperty EmptyIconProperty = DependencyProperty.Register(
        nameof(EmptyIcon), typeof(Geometry), typeof(StatePageShellBase));

    public Geometry? EmptyIcon
    {
        get => (Geometry?)GetValue(EmptyIconProperty);
        set => SetValue(EmptyIconProperty, value);
    }

    public static readonly DependencyProperty EmptyActionTextProperty = DependencyProperty.Register(
        nameof(EmptyActionText), typeof(string), typeof(StatePageShellBase));

    public string? EmptyActionText
    {
        get => (string?)GetValue(EmptyActionTextProperty);
        set => SetValue(EmptyActionTextProperty, value);
    }

    public static readonly DependencyProperty EmptyActionCommandProperty = DependencyProperty.Register(
        nameof(EmptyActionCommand), typeof(ICommand), typeof(StatePageShellBase));

    public ICommand? EmptyActionCommand
    {
        get => (ICommand?)GetValue(EmptyActionCommandProperty);
        set => SetValue(EmptyActionCommandProperty, value);
    }

    public static readonly DependencyProperty SkeletonLayoutProperty = DependencyProperty.Register(
        nameof(SkeletonLayout), typeof(SkeletonLayout), typeof(StatePageShellBase), new PropertyMetadata(SkeletonLayout.Table));

    public SkeletonLayout SkeletonLayout
    {
        get => (SkeletonLayout)GetValue(SkeletonLayoutProperty);
        set => SetValue(SkeletonLayoutProperty, value);
    }

    private static readonly DependencyPropertyKey ViewStatePropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(ViewState), typeof(PageShellState), typeof(StatePageShellBase),
        new PropertyMetadata(PageShellState.Idle));

    public static readonly DependencyProperty ViewStateProperty = ViewStatePropertyKey.DependencyProperty;
    public PageShellState ViewState => (PageShellState)GetValue(ViewStateProperty);

    private static void OnStateChanged(DependencyObject owner, DependencyPropertyChangedEventArgs args)
    {
        var shell = (StatePageShellBase)owner;
        var state = shell switch
        {
            { IsBusy: true } => PageShellState.Busy,
            { HasError: true } => PageShellState.Error,
            { IsEmpty: true } => PageShellState.Empty,
            { HasLoadedContent: true } => PageShellState.Ready,
            _ => PageShellState.Idle
        };

        shell.SetValue(ViewStatePropertyKey, state);
    }
}

public enum PageShellState
{
    Idle,
    Busy,
    Error,
    Empty,
    Ready
}
