using System.Windows;
using System.Windows.Threading;
using Chabokyaar.UI.Views.Components;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Chabokyaar.UI.Services;

public interface IToastService
{
    void Show(string message, string severity = "info", Action? undoAction = null);
    void ShowSuccess(string message, Action? undoAction = null);
}

public partial class ToastService : ObservableObject, IToastService, IDisposable
{
    private readonly DispatcherTimer _timer;
    private Action? _undo;
    [ObservableProperty] private string? message;
    [ObservableProperty] private string severity = "info";
    [ObservableProperty] private bool canUndo;

    public ToastService()
    {
        _timer = new DispatcherTimer();
        _timer.Tick += OnTimeout;
    }

    public void ShowSuccess(string message, Action? undoAction = null) => Show(message, "success", undoAction);

    public void Show(string message, string severity = "info", Action? undoAction = null)
    {
        if (!_timer.Dispatcher.CheckAccess())
        {
            _timer.Dispatcher.InvokeAsync(() => Show(message, severity, undoAction));
            return;
        }
        _timer.Stop();
        _undo = undoAction;
        CanUndo = undoAction is not null;
        Severity = severity;
        Message = message;
        _timer.Interval = TimeSpan.FromSeconds(CanUndo ? 12 : 5);
        _timer.Start();
    }

    [RelayCommand]
    private void Undo()
    {
        var action = _undo;
        Dismiss();
        if (action is null) return;
        try { action(); }
        catch (Exception ex)
        {
            System.Diagnostics.Trace.TraceError(ex.ToString());
            Show("واگرد انجام نشد. دوباره تلاش کنید.", "danger");
        }
    }

    [RelayCommand]
    private void Dismiss()
    {
        _timer.Stop();
        _undo = null;
        CanUndo = false;
        Message = null;
    }

    private void OnTimeout(object? sender, EventArgs args) => Dismiss();

    public void Dispose()
    {
        Dismiss();
        _timer.Tick -= OnTimeout;
    }
}

public interface IConfirmationService
{
    Task<bool> ConfirmMediumRiskAsync(string title, string summary);
    Task<bool> ConfirmHighRiskAsync(string title, string consequence, string confirmationPhrase);
}

public sealed class ConfirmationService : IConfirmationService
{
    public Task<bool> ConfirmMediumRiskAsync(string title, string summary)
        => ShowAsync(title, summary, null);

    public Task<bool> ConfirmHighRiskAsync(string title, string consequence, string confirmationPhrase)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(confirmationPhrase);
        return ShowAsync(title, consequence, confirmationPhrase);
    }

    private static async Task<bool> ShowAsync(string title, string message, string? phrase)
    {
        var app = System.Windows.Application.Current;
        return await app.Dispatcher.InvokeAsync(() =>
        {
            var dialog = new RiskConfirmDialog(title, message, phrase);
            if (app.MainWindow is { IsVisible: true } owner) dialog.Owner = owner;
            return dialog.ShowDialog() == true;
        });
    }
}
