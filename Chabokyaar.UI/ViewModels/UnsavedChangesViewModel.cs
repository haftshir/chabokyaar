using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Chabokyaar.UI.Services;

namespace Chabokyaar.UI.ViewModels;

public partial class UnsavedChangesViewModel : ObservableObject
{
    private readonly TaskCompletionSource<UnsavedChangesResult> _tcs = new();

    public string PageName { get; }
    public string Description { get; }

    public Task<UnsavedChangesResult> Result => _tcs.Task;

    // برای Design-Time
    public UnsavedChangesViewModel() : this("Page", "Description") { }

    public UnsavedChangesViewModel(string pageName, string description)
    {
        PageName = pageName;
        Description = description;
    }

    [RelayCommand] private void Save() => _tcs.TrySetResult(UnsavedChangesResult.Save);
    [RelayCommand] private void Discard() => _tcs.TrySetResult(UnsavedChangesResult.Discard);
    [RelayCommand] private void Cancel() => _tcs.TrySetResult(UnsavedChangesResult.Cancel);
}

