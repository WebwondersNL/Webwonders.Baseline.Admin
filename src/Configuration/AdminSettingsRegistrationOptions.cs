using Webwonders.Baseline.Admin.Stores;

namespace Webwonders.Baseline.Admin.Configuration;

/// <summary>Options for one settings registration.</summary>
public sealed class AdminSettingsRegistrationOptions
{
    /// <summary>The custom store type, or null for the default store.</summary>
    public Type? StoreType { get; private set; }

    /// <summary>
    /// Stores this settings page with <typeparamref name="TStore"/>, which implements
    /// <see cref="IAdminSettingsStore"/> or <see cref="IAdminSettingsStore{T}"/> for the settings class.
    /// The store is resolved from DI (it is registered as scoped when it is not registered yet).
    /// </summary>
    public AdminSettingsRegistrationOptions UseStore<TStore>() where TStore : class => UseStore(typeof(TStore));

    /// <inheritdoc cref="UseStore{TStore}"/>
    public AdminSettingsRegistrationOptions UseStore(Type storeType)
    {
        StoreType = storeType ?? throw new ArgumentNullException(nameof(storeType));
        return this;
    }
}
