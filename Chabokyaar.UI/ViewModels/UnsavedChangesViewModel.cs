using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Chabokyaar.UI.Services;

namespace Chabokyaar.UI.ViewModels;

public partial class UnsavedChangesViewModel(
    string description, bool canSave, Action<UnsavedChangesResult> complete) : ObservableObject
{
    public string Description { get; } = description;
    public bool CanSave { get; } = canSave;

    [RelayCommand(CanExecute = nameof(CanSave))]
    private void Save() => complete(UnsavedChangesResult.Save);

    [RelayCommand]
    private void Discard() => complete(UnsavedChangesResult.Discard);
}

