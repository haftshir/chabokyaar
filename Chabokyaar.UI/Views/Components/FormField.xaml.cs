using System.Windows;
using System.Windows.Controls;

namespace Chabokyaar.UI.Views.Components;

public partial class FormField : UserControl
{
    private bool _wasVisited;

    public FormField()
    {
        InitializeComponent();
        IsKeyboardFocusWithinChanged += OnKeyboardFocusWithinChanged;
        DataContextChanged += (_, _) =>
        {
            _wasVisited = false;
            UpdateVisibleError();
        };
    }

    public static readonly DependencyProperty LabelProperty = DependencyProperty.Register(
        nameof(Label), typeof(string), typeof(FormField), new PropertyMetadata(""));
    public static readonly DependencyProperty HelpTextProperty = DependencyProperty.Register(
        nameof(HelpText), typeof(string), typeof(FormField), new PropertyMetadata(""));
    public static readonly DependencyProperty ErrorTextProperty = DependencyProperty.Register(
        nameof(ErrorText), typeof(string), typeof(FormField), new PropertyMetadata("", OnErrorStateChanged));
    public static readonly DependencyProperty HintTextProperty = DependencyProperty.Register(
        nameof(HintText), typeof(string), typeof(FormField));
    public static readonly DependencyProperty ErrorMessageProperty = DependencyProperty.Register(
        nameof(ErrorMessage), typeof(string), typeof(FormField), new PropertyMetadata(null, OnErrorStateChanged));
    public static readonly DependencyProperty ShowValidationErrorsProperty = DependencyProperty.Register(
        nameof(ShowValidationErrors), typeof(bool), typeof(FormField), new PropertyMetadata(false, OnErrorStateChanged));
    private static readonly DependencyPropertyKey VisibleErrorPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(VisibleError), typeof(string), typeof(FormField), new PropertyMetadata(null));
    public static readonly DependencyProperty VisibleErrorProperty = VisibleErrorPropertyKey.DependencyProperty;
    public static readonly DependencyProperty IsRequiredProperty = DependencyProperty.Register(
        nameof(IsRequired), typeof(bool), typeof(FormField));
    public static readonly DependencyProperty FieldProperty = DependencyProperty.Register(
        nameof(Field), typeof(FrameworkElement), typeof(FormField));

    public string Label { get => (string)GetValue(LabelProperty); set => SetValue(LabelProperty, value); }
    public string HelpText { get => (string)GetValue(HelpTextProperty); set => SetValue(HelpTextProperty, value); }
    public string ErrorText { get => (string)GetValue(ErrorTextProperty); set => SetValue(ErrorTextProperty, value); }
    public bool IsRequired { get => (bool)GetValue(IsRequiredProperty); set => SetValue(IsRequiredProperty, value); }
    public FrameworkElement? Field { get => (FrameworkElement?)GetValue(FieldProperty); set => SetValue(FieldProperty, value); }

    public string? HintText
    {
        get => (string?)GetValue(HintTextProperty);
        set => SetValue(HintTextProperty, value);
    }

    public string? ErrorMessage
    {
        get => (string?)GetValue(ErrorMessageProperty);
        set => SetValue(ErrorMessageProperty, value);
    }

    public bool ShowValidationErrors
    {
        get => (bool)GetValue(ShowValidationErrorsProperty);
        set => SetValue(ShowValidationErrorsProperty, value);
    }

    public string? VisibleError => (string?)GetValue(VisibleErrorProperty);

    private void OnKeyboardFocusWithinChanged(object sender, DependencyPropertyChangedEventArgs args)
    {
        if (args.NewValue is false)
            _wasVisited = true;

        UpdateVisibleError();
    }

    private static void OnErrorStateChanged(DependencyObject owner, DependencyPropertyChangedEventArgs args)
        => ((FormField)owner).UpdateVisibleError();

    private void UpdateVisibleError()
    {
        var error = ErrorMessage is null
            ? ErrorText
            : _wasVisited || ShowValidationErrors ? ErrorMessage : null;
        SetValue(VisibleErrorPropertyKey, error);
    }
}
