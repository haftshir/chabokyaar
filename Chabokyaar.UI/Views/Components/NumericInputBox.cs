using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Chabokyaar.UI.Views.Components;

[TemplatePart(Name = EditorPart, Type = typeof(TextBox))]
public class NumericInputBox : Control
{
    private const string EditorPart = "PART_Editor";

    private TextBox? _editor;
    private string _acceptedText = "";
    private bool _settingText;
    private bool _updatingValue;

    public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
        nameof(Value), typeof(decimal?), typeof(NumericInputBox), new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnValueChanged));

    public decimal? Value
    {
        get => (decimal?)GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    public static readonly DependencyProperty UnitProperty = DependencyProperty.Register(
        nameof(Unit), typeof(string), typeof(NumericInputBox));

    public string? Unit
    {
        get => (string?)GetValue(UnitProperty);
        set => SetValue(UnitProperty, value);
    }

    public static readonly DependencyProperty InputNameProperty = DependencyProperty.Register(
        nameof(InputName), typeof(string), typeof(NumericInputBox), new PropertyMetadata("مقدار"));

    public string InputName
    {
        get => (string)GetValue(InputNameProperty);
        set => SetValue(InputNameProperty, value);
    }

    public static readonly DependencyProperty AllowFractionProperty = DependencyProperty.Register(
        nameof(AllowFraction), typeof(bool), typeof(NumericInputBox), new PropertyMetadata(true));

    public bool AllowFraction
    {
        get => (bool)GetValue(AllowFractionProperty);
        set => SetValue(AllowFractionProperty, value);
    }

    public static readonly DependencyProperty AllowNegativeProperty = DependencyProperty.Register(
        nameof(AllowNegative), typeof(bool), typeof(NumericInputBox), new PropertyMetadata(true));

    public bool AllowNegative
    {
        get => (bool)GetValue(AllowNegativeProperty);
        set => SetValue(AllowNegativeProperty, value);
    }

    public override void OnApplyTemplate()
    {
        if (_editor is not null)
        {
            _editor.GotKeyboardFocus -= OnEditorFocused;
            _editor.LostKeyboardFocus -= OnEditorBlurred;
            _editor.TextChanged -= OnEditorTextChanged;
        }

        base.OnApplyTemplate();
        _editor = GetTemplateChild(EditorPart) as TextBox;
        if (_editor is null)
            return;

        _editor.GotKeyboardFocus += OnEditorFocused;
        _editor.LostKeyboardFocus += OnEditorBlurred;
        _editor.TextChanged += OnEditorTextChanged;
        DisplayValue(_editor.IsKeyboardFocused);
    }

    private static void OnValueChanged(DependencyObject owner, DependencyPropertyChangedEventArgs args)
    {
        var input = (NumericInputBox)owner;
        if (!input._updatingValue)
            input.DisplayValue(input._editor?.IsKeyboardFocused == true);
    }

    private void OnEditorFocused(object sender, KeyboardFocusChangedEventArgs args)
    {
        if (_editor is null)
            return;

        var start = NumericInputText.WithoutGrouping(_editor.Text[.._editor.SelectionStart]).Length;
        var end = NumericInputText.WithoutGrouping(_editor.Text[..(_editor.SelectionStart + _editor.SelectionLength)]).Length;
        SetEditorText(NumericInputText.WithoutGrouping(_editor.Text), start, end - start);
    }

    private void OnEditorBlurred(object sender, KeyboardFocusChangedEventArgs args)
        => DisplayValue(editing: false);

    private void OnEditorTextChanged(object sender, TextChangedEventArgs args)
    {
        if (_editor is null || _settingText)
            return;

        var text = _editor.Text;
        if (!NumericInputText.TryParse(text, AllowFraction, AllowNegative, out var value))
        {
            var change = args.Changes.FirstOrDefault();
            var caret = change?.Offset ?? _editor.CaretIndex;
            SetEditorText(_acceptedText, caret);
            return;
        }

        var editText = NumericInputText.WithoutGrouping(text);
        if (editText != text)
        {
            var caret = NumericInputText.WithoutGrouping(text[.._editor.CaretIndex]).Length;
            SetEditorText(editText, caret);
        }
        else
        {
            _acceptedText = editText;
        }

        _updatingValue = true;
        try
        {
            SetCurrentValue(ValueProperty, value);
        }
        finally
        {
            _updatingValue = false;
        }
    }

    private void DisplayValue(bool editing)
    {
        if (_editor is null)
            return;

        var text = NumericInputText.Format(Value, editing);
        SetEditorText(text, _editor.CaretIndex);
    }

    private void SetEditorText(string value, int start = 0, int length = 0)
    {
        if (_editor is null)
            return;

        _settingText = true;
        try
        {
            if (_editor.Text != value)
                _editor.Text = value;

            _acceptedText = value;
            var index = Math.Clamp(start, 0, value.Length);
            _editor.Select(index, Math.Min(length, value.Length - index));
        }
        finally
        {
            _settingText = false;
        }
    }
}
