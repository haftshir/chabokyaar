using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Chabokyaar.UI.Views.Components;

public sealed class ErrorStateBanner : Control
{
    public static readonly DependencyProperty WhatProperty = DependencyProperty.Register(
        nameof(What), typeof(string), typeof(ErrorStateBanner));

    public string? What
    {
        get => (string?)GetValue(WhatProperty);
        set => SetValue(WhatProperty, value);
    }

    public static readonly DependencyProperty WhyProperty = DependencyProperty.Register(
        nameof(Why), typeof(string), typeof(ErrorStateBanner));

    public string? Why
    {
        get => (string?)GetValue(WhyProperty);
        set => SetValue(WhyProperty, value);
    }

    public static readonly DependencyProperty ActionHintProperty = DependencyProperty.Register(
        nameof(ActionHint), typeof(string), typeof(ErrorStateBanner));

    public string? ActionHint
    {
        get => (string?)GetValue(ActionHintProperty);
        set => SetValue(ActionHintProperty, value);
    }

    public static readonly DependencyProperty RetryCommandProperty = DependencyProperty.Register(
        nameof(RetryCommand), typeof(ICommand), typeof(ErrorStateBanner));

    public ICommand? RetryCommand
    {
        get => (ICommand?)GetValue(RetryCommandProperty);
        set => SetValue(RetryCommandProperty, value);
    }
}
