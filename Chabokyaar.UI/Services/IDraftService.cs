using System.Collections.Concurrent;

namespace Chabokyaar.UI.Services;

/// <summary>
/// ذخیره‌ی draft هر ماژول به‌صورت جداگانه.
/// کلید = (module, itemKey). itemKey می‌تواند شناسه‌ی موجودیت یا یک رشته‌ی یکتا باشد.
/// </summary>
public interface IDraftService
{
    bool HasDraft(string module, string itemKey);
    T? GetDraft<T>(string module, string itemKey) where T : class;
    void SetDraft<T>(string module, string itemKey, T draft) where T : class;
    void ClearDraft(string module, string itemKey);
    void ClearModule(string module);
    IReadOnlyCollection<(string Module, string ItemKey)> GetDrafts(string module);
}

public sealed class DraftService : IDraftService
{
    private readonly ConcurrentDictionary<(string Module, string ItemKey), object> _store = new();

    public bool HasDraft(string module, string itemKey)
        => _store.ContainsKey((module, itemKey));

    public T? GetDraft<T>(string module, string itemKey) where T : class
        => _store.TryGetValue((module, itemKey), out var value) ? value as T : null;

    public void SetDraft<T>(string module, string itemKey, T draft) where T : class
        => _store[(module, itemKey)] = draft;

    public void ClearDraft(string module, string itemKey)
        => _store.TryRemove((module, itemKey), out _);

    public void ClearModule(string module)
    {
        foreach (var key in _store.Keys.Where(k => k.Module == module).ToList())
            _store.TryRemove(key, out _);
    }

    public IReadOnlyCollection<(string Module, string ItemKey)> GetDrafts(string module)
        => _store.Keys.Where(k => k.Module == module).ToList();
}
