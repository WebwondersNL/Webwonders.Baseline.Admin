namespace Webwonders.Baseline.Admin.Services;

/// <summary>
/// Injectable accessor for a registered settings class, like <c>IOptions&lt;T&gt;</c>.
/// <see cref="Value"/> always returns the current (cached) settings, so it is safe to keep in singletons.
/// </summary>
public interface IAdminSettings<out T> where T : class
{
    T Value { get; }
}
