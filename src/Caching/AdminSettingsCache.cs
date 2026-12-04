using System.Collections.Concurrent;

namespace Webwonders.Baseline.Admin.Caching;

/// <summary>
/// In-memory cache of the settings, keyed by alias. It holds the normalised settings JSON (only the
/// <c>[AdminSetting]</c> properties, camelCase), not settings objects: every read deserialises a new
/// instance, so no consumer can change the cached value. Cleared by
/// <see cref="AdminSettingsCacheRefresher"/> so all servers stay in sync.
/// </summary>
public sealed class AdminSettingsCache
{
    private readonly ConcurrentDictionary<string, string> _items = new(StringComparer.OrdinalIgnoreCase);
    private long _generation;

    /// <summary>Changes every time something is cleared; used to avoid caching values loaded before a clear.</summary>
    internal long Generation => Interlocked.Read(ref _generation);

    internal bool TryGet(string alias, out string? json)
    {
        var found = _items.TryGetValue(alias, out var item);
        json = item;
        return found;
    }

    /// <summary>Caches the JSON unless the cache was cleared since <paramref name="generation"/>.</summary>
    internal void Set(string alias, string json, long generation)
    {
        if (Generation != generation)
            return;

        _items[alias] = json;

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
