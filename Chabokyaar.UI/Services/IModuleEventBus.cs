namespace Chabokyaar.UI.Services;

/// <summary>
/// گذرگاه رویداد سبک (In-Process Event Bus) برای ارتباط غیرمستقیم و بدون وابستگی بین ماژول‌ها و Shell.
/// </summary>
public interface IModuleEventBus
{
    void Publish<T>(T @event) where T : class;
    void Subscribe<T>(Action<T> handler) where T : class;
    IDisposable SubscribeDisposable<T>(Action<T> handler) where T : class;
    void Unsubscribe<T>(Action<T> handler) where T : class;
}

public sealed class ModuleEventBus : IModuleEventBus
{
    private readonly Dictionary<Type, List<Delegate>> _handlers = new();
    private readonly object _lock = new();

    public void Publish<T>(T @event) where T : class
    {
        List<Delegate>? handlers;
        lock (_lock)
        {
            if (!_handlers.TryGetValue(typeof(T), out handlers)) return;
            handlers = handlers.ToList();
        }
        foreach (var h in handlers)
        {
            if (h is Action<T> action)
            {
                try { action(@event); }
                catch { /* خطای یک مشترک نباید سایر مشترک‌ها را متوقف کند */ }
            }
        }
    }

    public void Subscribe<T>(Action<T> handler) where T : class
    {
        lock (_lock)
        {
            if (!_handlers.TryGetValue(typeof(T), out var list))
            {
                list = new List<Delegate>();
                _handlers[typeof(T)] = list;
            }
            if (!list.Contains(handler)) list.Add(handler);
        }
    }

    public IDisposable SubscribeDisposable<T>(Action<T> handler) where T : class
    {
        ArgumentNullException.ThrowIfNull(handler);
        Action<T> subscription = item => handler(item);
        Subscribe(subscription);
        return new Subscription(() => Unsubscribe(subscription));
    }

    private sealed class Subscription(Action unsubscribe) : IDisposable
    {
        private Action? _unsubscribe = unsubscribe;
        public void Dispose() => Interlocked.Exchange(ref _unsubscribe, null)?.Invoke();
    }

    public void Unsubscribe<T>(Action<T> handler) where T : class
    {
        lock (_lock)
        {
            if (_handlers.TryGetValue(typeof(T), out var list) && list.Remove(handler) && list.Count == 0)
                _handlers.Remove(typeof(T));
        }
    }
}

// ═══════════════ Generic Shell Event Contracts ═══════════════

/// <summary>اعلان بازخورد سراسری (Toast/Banner) مطابق الگوی بازخورد بلوپرینت طراحی.</summary>
public sealed record NotificationToastEvent(
    string Message,
    string Severity = "info", // success | warn | danger | info
    string? ActionLabel = null);

/// <summary>رویداد به‌روزرسانی نشانگر (Badge) یک ماژول یا صفحه در سایدبار.</summary>
public sealed record ModuleBadgeUpdatedEvent(
    string ModuleKey,
    string? BadgeText,
    string? BadgeKind = "accent"); // mint | warn | danger | accent | surface
