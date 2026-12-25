using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using Chabokyaar.UI.ViewModels;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WpfApp = System.Windows.Application;

namespace Chabokyaar.UI.Services;

public sealed class InteractionService : ObservableObject, IInteractionService
{
    private readonly ObservableCollection<InteractionEntry> _entries = [];

    public InteractionService()
    {
        Entries = new ReadOnlyObservableCollection<InteractionEntry>(_entries);
    }

    public ReadOnlyObservableCollection<InteractionEntry> Entries { get; }
    public bool IsOpen => _entries.Count > 0;
    private InteractionEntry? Active => _entries.Count == 0 ? null : _entries[^1];

    public Task<InteractionResult<TResult>> ShowModalAsync<TViewModel, TResult>(
        string title, Func<Action<TResult>, TViewModel> createViewModel,
        InteractionContentLayout layout = InteractionContentLayout.Standard) where TViewModel : class
        => ShowAsync(title, false, createViewModel, layout);

    public Task<InteractionResult<TResult>> ShowDrawerAsync<TViewModel, TResult>(
        string title, Func<Action<TResult>, TViewModel> createViewModel,
        InteractionContentLayout layout = InteractionContentLayout.Standard) where TViewModel : class
        => ShowAsync(title, true, createViewModel, layout);

    public Task<bool> ConfirmMediumRiskAsync(string title, string summary)
        => ConfirmRiskAsync(title, summary, null);

    public Task<bool> ConfirmHighRiskAsync(string title, string consequence, string confirmationPhrase)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(confirmationPhrase);
        return ConfirmRiskAsync(title, consequence, confirmationPhrase);
    }

    private async Task<bool> ConfirmRiskAsync(string title, string message, string? phrase)
    {
        var result = await ShowModalAsync<RiskConfirmationViewModel, bool>(
            title, complete => new RiskConfirmationViewModel(message, phrase, () => complete(true)));
        return result.IsAccepted && result.Value;
    }

    internal async Task<bool> ConfirmLeaveAsync(object? viewModel, IToastService toast)
    {
        if (!HasUnsavedChanges(viewModel, out var dirty))
            return true;

        var draft = dirty as IDraftable;
        var response = await ShowModalAsync<UnsavedChangesViewModel, UnsavedChangesResult>(
            "تغییرات ذخیره‌نشده",
            complete => new UnsavedChangesViewModel(dirty.UnsavedChangesDescription, draft is not null, complete));

        if (!response.IsAccepted)
            return false;

        switch (response.Value)
        {
            case UnsavedChangesResult.Discard:
                draft?.DiscardChanges();
                return true;
            case UnsavedChangesResult.Save when draft is not null:
                var outcome = await draft.SaveAsync();
                if (!outcome.Success)
                    toast.Show(outcome.ErrorMessage ?? "ذخیرهٔ تغییرات انجام نشد.", "danger");
                return outcome.Success;
            default:
                return false;
        }
    }

    internal Task DismissActiveAsync() => Active?.DismissCommand.ExecuteAsync(null) ?? Task.CompletedTask;

    private async Task<InteractionResult<TResult>> ShowAsync<TViewModel, TResult>(
        string title, bool isDrawer, Func<Action<TResult>, TViewModel> createViewModel, InteractionContentLayout layout)
        where TViewModel : class
    {
        var dispatcher = WpfApp.Current.Dispatcher;
        if (!dispatcher.CheckAccess())
            return await (await dispatcher.InvokeAsync(() => ShowAsync(title, isDrawer, createViewModel, layout)));

        if (WpfApp.Current.MainWindow is not MainWindow { IsVisible: true, DataContext: MainViewModel shell }
            || !ReferenceEquals(shell.Interactions, this))
            throw new InvalidOperationException("The interaction host is unavailable.");

        var result = new TaskCompletionSource<InteractionResult<TResult>>(TaskCreationOptions.RunContinuationsAsynchronously);
        InteractionEntry? entry = null;

        void Finish(InteractionResult<TResult> outcome)
        {
            dispatcher.VerifyAccess();
            if (entry is null || !ReferenceEquals(entry, Active))
                return;

            _entries.RemoveAt(_entries.Count - 1);
            if (Active is { } parent)
                parent.IsActive = true;
            OnPropertyChanged(nameof(IsOpen));
            result.TrySetResult(outcome);

            var next = Active;
            dispatcher.InvokeAsync(() =>
            {
                if (ReferenceEquals(next, Active) && entry.PreviousFocus is { } focus)
                    Keyboard.Focus(focus);
            }, DispatcherPriority.Input);
        }

        var viewModel = createViewModel(value => Finish(new InteractionResult<TResult>(true, value)));
        entry = new InteractionEntry(title, viewModel, isDrawer, Keyboard.FocusedElement, async () =>
        {
            if (!ReferenceEquals(entry, Active))
                return;

            if (HasUnsavedChanges(viewModel, out _))
            {
                var confirmed = await ConfirmMediumRiskAsync(
                    "بستن فرم", "تغییرات ذخیره‌نشده از بین می‌روند. فرم بسته شود؟");
                if (!confirmed)
                    return;

                (viewModel as IDraftable)?.DiscardChanges();
            }

            Finish(new InteractionResult<TResult>(false, default));
        }, layout);

        if (Active is { } previous)
            previous.IsActive = false;
        _entries.Add(entry);
        OnPropertyChanged(nameof(IsOpen));
        return await result.Task;
    }

    private static bool HasUnsavedChanges(
        object? viewModel, [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out IDirtyState? dirty)
    {
        dirty = viewModel as IDirtyState;
        if (dirty is null)
            return false;

        if (Keyboard.FocusedElement is TextBox input)
            input.GetBindingExpression(TextBox.TextProperty)?.UpdateSource();

        return dirty.HasUnsavedChanges;
    }
}

public sealed partial class InteractionEntry(
    string title, object viewModel, bool isDrawer, IInputElement? previousFocus, Func<Task> dismiss,
    InteractionContentLayout layout = InteractionContentLayout.Standard)
    : ObservableObject
{
    public string Title { get; } = title;
    public object ViewModel { get; } = viewModel;
    public bool IsDrawer { get; } = isDrawer;
    public InteractionContentLayout Layout { get; } = layout;
    internal IInputElement? PreviousFocus { get; } = previousFocus;
    public IAsyncRelayCommand DismissCommand { get; } = new AsyncRelayCommand(dismiss);

    [ObservableProperty] private bool isActive = true;
}
