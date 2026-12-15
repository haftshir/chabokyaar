using System.Collections.ObjectModel;
using System.Windows.Media;

namespace Chabokyaar.UI.Services;

/// <summary>
/// سرویس جستجوی سراسری. Command Palette با Ctrl+K باز می‌شود.
/// </summary>
public sealed class CommandPaletteService
{
    private readonly List<CommandItem> _items = new();
    private readonly object _lock = new();

    public IReadOnlyList<CommandItem> All => _items;

    public void Register(CommandItem item)
    {
        lock (_lock) { _items.Add(item); }
    }

    public void RegisterRange(IEnumerable<CommandItem> items)
    {
        lock (_lock) { _items.AddRange(items); }
    }

    public void Clear() { lock (_lock) { _items.Clear(); } }

    /// <summary>فیلتر fuzzy ساده. تطابق substring (case-insensitive) + ranking.</summary>
    public IReadOnlyList<CommandItem> Search(string? query, int max = 20)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            lock (_lock) return _items.Take(max).ToList();
        }

        var q = query.Trim();
        var results = new List<(CommandItem item, int score)>();

        lock (_lock)
        {
            foreach (var item in _items)
            {
                var score = Score(item, q);
                if (score > 0) results.Add((item, score));
            }
        }

        return results
            .OrderByDescending(x => x.score)
            .ThenBy(x => x.item.Title.Length)
            .Take(max)
            .Select(x => x.item)
            .ToList();
    }

    private static int Score(CommandItem item, string query)
    {
        var t = item.Title;
        if (t.Equals(query, StringComparison.OrdinalIgnoreCase)) return 1000;
        if (t.StartsWith(query, StringComparison.OrdinalIgnoreCase)) return 500;
        if (t.Contains(query, StringComparison.OrdinalIgnoreCase)) return 200;
        if (item.Description?.Contains(query, StringComparison.OrdinalIgnoreCase) == true) return 100;
        if (item.Category?.Contains(query, StringComparison.OrdinalIgnoreCase) == true) return 50;
        return 0;
    }
}

public sealed class CommandItem
{
    public string Id { get; init; } = Guid.NewGuid().ToString();
    public string Title { get; init; } = "";
    public string? Description { get; init; }
    public string? Category { get; init; }
    public string? Shortcut { get; init; }
    public Geometry? Icon { get; init; }
    public Func<Task>? Execute { get; init; }
}
