using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Chabokyaar.UI.Helpers;

namespace Chabokyaar.UI.Behaviors;

public static class PriceInput
{
    public static readonly DependencyProperty IsEnabledProperty = DependencyProperty.RegisterAttached(
        "IsEnabled", typeof(bool), typeof(PriceInput), new PropertyMetadata(false, OnEnabledChanged));

    private static readonly DependencyProperty FormattingProperty = DependencyProperty.RegisterAttached(
        "Formatting", typeof(bool), typeof(PriceInput), new PropertyMetadata(false));

    public static bool GetIsEnabled(DependencyObject element) => (bool)element.GetValue(IsEnabledProperty);
    public static void SetIsEnabled(DependencyObject element, bool value) => element.SetValue(IsEnabledProperty, value);

    private static void OnEnabledChanged(DependencyObject element, DependencyPropertyChangedEventArgs args)
    {
        if (element is not TextBox box) return;
        if (args.NewValue is true)
        {
            box.PreviewTextInput += OnPreviewTextInput;
            box.PreviewKeyDown += OnPreviewKeyDown;
            box.TextChanged += OnTextChanged;
            DataObject.AddPastingHandler(box, OnPaste);
            Format(box);
        }
        else
        {
            box.PreviewTextInput -= OnPreviewTextInput;
            box.PreviewKeyDown -= OnPreviewKeyDown;
            box.TextChanged -= OnTextChanged;
            DataObject.RemovePastingHandler(box, OnPaste);
        }
    }

    private static string? Normalize(string text)
    {
        var result = new StringBuilder();
        var decimalSeen = false;
        foreach (var character in text)
        {
            if (character is ',' or '٬') continue;
            if (character is '.' or '٫')
            {
                if (decimalSeen) return null;
                decimalSeen = true;
                result.Append('.');
            }
            else if (character is >= '0' and <= '9') result.Append(character);
            else if (character is >= '۰' and <= '۹') result.Append((char)('0' + character - '۰'));
            else if (character is >= '٠' and <= '٩') result.Append((char)('0' + character - '٠'));
            else return null;
        }
        return result.ToString();
    }

    private static string ProposedText(TextBox box, string input) =>
        box.Text.Remove(box.SelectionStart, box.SelectionLength).Insert(box.SelectionStart, input);

    private static void OnPreviewTextInput(object sender, TextCompositionEventArgs args)
    {
        if (sender is TextBox box) args.Handled = Normalize(ProposedText(box, args.Text)) is null;
    }

    private static void OnPaste(object sender, DataObjectPastingEventArgs args)
    {
        if (sender is not TextBox box || !args.DataObject.GetDataPresent(DataFormats.UnicodeText)
            || args.DataObject.GetData(DataFormats.UnicodeText) is not string input
            || Normalize(ProposedText(box, input)) is null) args.CancelCommand();
    }

    private static void OnPreviewKeyDown(object sender, KeyEventArgs args)
    {
        if (sender is not TextBox box || box.SelectionLength != 0) return;
        var caret = box.CaretIndex;
        if (args.Key == Key.Back && caret > 0 && box.Text[caret - 1] == '٬') box.CaretIndex--;
        else if (args.Key == Key.Delete && caret < box.Text.Length && box.Text[caret] == '٬') box.CaretIndex++;
    }

    private static void OnTextChanged(object sender, TextChangedEventArgs args)
    {
        if (sender is TextBox box) Format(box);
    }

    private static void Format(TextBox box)
    {
        if (box.GetValue(FormattingProperty) is true || Normalize(box.Text) is not { } raw) return;
        var parts = raw.Split('.');
        var integer = parts[0];
        var formatted = new StringBuilder();
        for (var index = 0; index < integer.Length; index++)
        {
            if (index > 0 && (integer.Length - index) % 3 == 0) formatted.Append(',');
            formatted.Append(integer[index]);
        }
        if (parts.Length == 2) formatted.Append('.').Append(parts[1]);
        var result = PersianDigits.ToFa(formatted.ToString());
        if (result == box.Text) return;
        var significant = Normalize(box.Text[..Math.Min(box.CaretIndex, box.Text.Length)])?.Length ?? 0;
        box.SetValue(FormattingProperty, true);
        try
        {
            box.SetCurrentValue(TextBox.TextProperty, result);
            var index = 0;
            while (index < result.Length && significant > 0)
                if (result[index++] != '٬') significant--;
            box.CaretIndex = index;
        }
        finally { box.SetValue(FormattingProperty, false); }
    }
}
