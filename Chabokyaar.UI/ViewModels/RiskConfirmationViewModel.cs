using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Chabokyaar.UI.ViewModels;

public sealed partial class RiskConfirmationViewModel(string message, string? phrase, Action confirm)
    : ObservableObject
{
    public string Message { get; } = message;
    public string? Phrase { get; } = phrase;
    public bool IsHighRisk => Phrase is not null;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ConfirmCommand))]
    private string enteredPhrase = "";

    private bool CanConfirm()
        => !IsHighRisk || string.Equals(EnteredPhrase.Trim(), Phrase, StringComparison.Ordinal);

    [RelayCommand(CanExecute = nameof(CanConfirm))]
    private void Confirm()
    {
        if (CanConfirm())
            confirm();
    }
}
