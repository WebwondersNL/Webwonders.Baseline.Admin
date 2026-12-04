namespace Webwonders.Baseline.Admin.Services;

/// <summary>
/// Injectable accessor for a registered settings class, like <c>IOptions&lt;T&gt;</c>. Safe to keep in
/// singletons: <see cref="Value"/> always reflects the current settings.
/// </summary>
public interface IAdminSettings<out T> where T : class
{
    /// <summary>
    /// A new copy of the current settings (the class defaults when nothing has been stored).
    /// </summary>
    /// <remarks>
    /// <para>
    /// Every read returns a fresh deep copy made from the cache. Changing it is not saved and is not seen
    /// by anyone else; to store a change, pass the changed object to
    /// <see cref="IAdminSettingsService.SaveAsync{T}"/>.
    /// </para>
    /// <para>
    /// Each read deserialises the cached JSON (microseconds, plus allocations), so read it once per
    /// operation (<c>var s = settings.Value;</c>) instead of calling <see cref="Value"/> in a tight loop.
    /// </para>
    /// <para>
    /// Only <c>[AdminSetting]</c> properties are copied; other properties have their class defaults.
    /// </para>
    /// </remarks>
    T Value { get; }
}
