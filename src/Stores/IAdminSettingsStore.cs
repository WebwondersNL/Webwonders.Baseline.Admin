using Webwonders.Baseline.Admin.Models;

namespace Webwonders.Baseline.Admin.Stores;

/// <summary>
/// Where the values of a settings page are stored, as JSON (camelCase property names, only the
/// <c>[AdminSetting]</c> properties). The default store is the <c>wwAdminSettings</c> table.
/// Caching and cache refreshing are done by the settings service around any store.
/// </summary>
/// <remarks>
/// Stores are resolved from DI in a new service scope per call, so scoped dependencies are fine.
/// Replace the default store for all pages by registering your own <see cref="IAdminSettingsStore"/>,
/// or use a store for one page with <c>AddAdminSettings&lt;T&gt;(o =&gt; o.UseStore&lt;TStore&gt;())</c>
/// or <c>[AdminSettings(..., Store = typeof(TStore))]</c>.
/// </remarks>
public interface IAdminSettingsStore
{
    /// <summary>Returns the stored JSON, or null when nothing has been stored yet (the class defaults apply).</summary>
    Task<string?> LoadAsync(AdminSettingsDescriptor descriptor, CancellationToken cancellationToken);

    /// <summary>Stores the JSON. Throw to fail the save; the error message is returned to the backoffice.</summary>
    Task SaveAsync(AdminSettingsDescriptor descriptor, string json, Guid? userKey, CancellationToken cancellationToken);
}

/// <summary>
/// Typed store for one settings class: load and save your own POCO wherever you like (your own table,
/// a file, an external API...). Opt in per class with <c>o.UseStore&lt;TStore&gt;()</c> or
/// <c>[AdminSettings(..., Store = typeof(TStore))]</c>.
/// </summary>
public interface IAdminSettingsStore<T> where T : class
{
    /// <summary>Returns the stored settings, or null when nothing has been stored yet (the class defaults apply).</summary>
    Task<T?> LoadAsync(CancellationToken cancellationToken);

    /// <summary>Stores the settings. Throw to fail the save; the error message is returned to the backoffice.</summary>
    Task SaveAsync(T value, Guid? userKey, CancellationToken cancellationToken);
}
