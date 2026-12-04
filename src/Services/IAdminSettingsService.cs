namespace Webwonders.Baseline.Admin.Services;

/// <summary>
/// Reads and writes registered settings. Singleton-safe; values are cached in memory and the cache
/// is cleared on every server when settings are saved or invalidated.
/// </summary>
/// <remarks>
/// <para>
/// Every <c>Get</c>/<c>GetAsync</c> call returns a new deep copy of the cached settings, never a shared
/// instance. Changes to a returned object are not saved and not shared with other callers; to store them,
/// pass the object to <see cref="SaveAsync{T}"/> (e.g. <c>var s = service.Get&lt;T&gt;(); s.X = 1; await service.SaveAsync(s);</c>).
/// </para>
/// <para>
/// Each read deserialises the cached JSON (microseconds, plus allocations): read once per operation,
/// not in a tight loop. Only <c>[AdminSetting]</c> properties are copied; properties without the
/// attribute have their class defaults on every read.
/// </para>
/// </remarks>
public interface IAdminSettingsService
{
    /// <summary>A new copy of the current settings (the class defaults when nothing has been stored).</summary>
    T Get<T>() where T : class;

    /// <summary>A new copy of the current settings of the page with this alias.</summary>
    object Get(string alias);

    /// <inheritdoc cref="Get{T}"/>
    Task<T> GetAsync<T>(CancellationToken cancellationToken = default) where T : class;

    /// <inheritdoc cref="Get(string)"/>
    Task<object> GetAsync(string alias, CancellationToken cancellationToken = default);

    /// <summary>
    /// Validates (mandatory and regex) and saves the settings, then refreshes the cache on all servers.
    /// Throws <see cref="AdminSettingsValidationException"/> when validation fails.
    /// </summary>
    Task SaveAsync<T>(T value, Guid? userKey = null, CancellationToken cancellationToken = default) where T : class;

    /// <inheritdoc cref="SaveAsync{T}"/>
    Task SaveAsync(string alias, object value, Guid? userKey = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Clears the cached settings of this alias on all servers. Use it when a custom store's data
    /// changes outside the Admin section.
    /// </summary>
    void Invalidate(string alias);

    /// <inheritdoc cref="Invalidate(string)"/>
    void Invalidate<T>() where T : class;
}

/// <summary>Thrown by <see cref="IAdminSettingsService.SaveAsync{T}"/> when validation fails.</summary>
public sealed class AdminSettingsValidationException : Exception
{
    public AdminSettingsValidationException(string alias, IDictionary<string, string[]> errors)
        : base($"Admin settings '{alias}' are not valid: " +
               string.Join("; ", errors.SelectMany(e => e.Value.Select(m => $"{e.Key}: {m}"))))
    {
        Alias = alias;
        Errors = errors;
    }

    public string Alias { get; }

    /// <summary>Error messages keyed by property alias.</summary>
    public IDictionary<string, string[]> Errors { get; }
}
