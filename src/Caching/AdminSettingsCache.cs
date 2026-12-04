using System.Collections.Concurrent;

namespace Webwonders.Baseline.Admin.Caching;

/// <summary>
/// In-memory cache of the deserialised settings objects, keyed by alias. Cleared by
/// <see cref="AdminSettingsCacheRefresher"/> so all servers stay in sync.
/// </summary>
public sealed class AdminSettingsCache
{
    private readonly ConcurrentDictionary<string, object> _items = new(StringComparer.OrdinalIgnoreCase);
    private long _generation;

    /// <summary>Changes every time something is cleared; used to avoid caching values loaded before a clear.</summary>
    internal long Generation => Interlocked.Read(ref _generation);

    internal bool TryGet(string alias, out object? value)
    {
        var found = _items.TryGetValue(alias, out var item);
        value = item;
        return found;
    }

    /// <summary>Caches the value unless the cache was cleared since <paramref name="generation"/>.</summary>
    internal void Set(string alias, object value, long generation)
    {
        if (Generation != generation)
            return;

        _items[alias] = value;

        // A clear may have run between the check and the write.
        if (Generation != generation)
            _items.TryRemove(alias, out _);
    }

    public void Clear(string alias)
    {
        Interlocked.Increment(ref _generation);
        _items.TryRemove(alias, out _);
    }

    public void ClearAll()
    {
        Interlocked.Increment(ref _generation);
        _items.Clear();
    }
}
