using System.Windows;
using System.Windows.Controls;

namespace Chabokyaar.UI.Views.Components;

public partial class RiskConfirmDialog : Window
{
    private readonly string? _phrase;

    public RiskConfirmDialog(string title, string summary, string? phrase)
    {
        _phrase = phrase;
        InitializeComponent();
        Title = Heading.Text = title;
        Summary.Text = summary;
        PhraseField.Visibility = phrase is null ? Visibility.Collapsed : Visibility.Visible;
        if (phrase is not null)
        {
            PhraseField.HelpText = $"برای ادامه، «{phrase}» را تایپ کنید.";
            RiskIcon.SetResourceReference(System.Windows.Shapes.Shape.FillProperty, "Danger");
            ConfirmButton.SetResourceReference(StyleProperty, "Button.Danger");
            ConfirmButton.IsEnabled = false;
        }
        ContentRendered += (_, _) =>
        {
            if (_phrase is not null) PhraseInput.Focus();
        };
    }

    private TextBox PhraseInput => (TextBox)PhraseField.Field!;

    private bool CanConfirm => _phrase is null || string.Equals(PhraseInput.Text.Trim(), _phrase, StringComparison.Ordinal);

    private void OnPhraseChanged(object sender, TextChangedEventArgs e)
    {
        if (ConfirmButton is not null) ConfirmButton.IsEnabled = CanConfirm;
    }

    private void OnConfirm(object sender, RoutedEventArgs e)
    {
        if (CanConfirm) DialogResult = true;
    }
}
