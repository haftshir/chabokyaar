using CommunityToolkit.Mvvm.ComponentModel;

namespace Chabokyaar.UI.ViewModels.Base;

public partial class PageViewModelBase : ObservableObject, IDisposable
{
    private readonly List<IDisposable> _subscriptions = [];
    private CancellationTokenSource? _operation;
    private bool _disposed;

    [ObservableProperty] private bool isBusy;
    [ObservableProperty] private bool isEmpty;
    [ObservableProperty] private bool loaded;
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError))]
    private PageError? error;

    public bool HasError => Error is not null;

    protected void TrackSubscription(IDisposable subscription)
    {
        if (_disposed) subscription.Dispose();
        else _subscriptions.Add(subscription);
    }

    protected async Task RunSafeAsync(Func<CancellationToken, Task> operation, string errorWhat,
        string errorActionHint, string errorWhy = "درخواست کامل نشد.", bool emptyIsLoaded = true)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        var current = new CancellationTokenSource();
        var previous = _operation;
        _operation = current;
        previous?.Cancel();
        IsBusy = true;
        IsEmpty = false;
        Loaded = false;
        Error = null;

        try
        {
            await operation(current.Token);
            if (_operation == current && !current.IsCancellationRequested)
                Loaded = emptyIsLoaded || !IsEmpty;
        }
        catch (OperationCanceledException) when (current.IsCancellationRequested) { }
        catch (Exception ex)
        {
            System.Diagnostics.Trace.TraceError(ex.ToString());
            if (_operation == current && !current.IsCancellationRequested)
                Error = new PageError(errorWhat, errorWhy, errorActionHint);
        }
        finally
        {
            if (_operation == current)
            {
                _operation = null;
                IsBusy = false;
            }
            current.Dispose();
        }
    }

    public virtual void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _operation?.Cancel();
        foreach (var subscription in _subscriptions)
            subscription.Dispose();
        _subscriptions.Clear();
    }
}

public sealed record PageError(string What, string Why, string ActionHint);
