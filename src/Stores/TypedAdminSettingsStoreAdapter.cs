using Webwonders.Baseline.Admin.Models;
using Webwonders.Baseline.Admin.Services;

namespace Webwonders.Baseline.Admin.Stores;

/// <summary>Adapts an <see cref="IAdminSettingsStore{T}"/> to the JSON based <see cref="IAdminSettingsStore"/>.</summary>
internal sealed class TypedAdminSettingsStoreAdapter<T> : IAdminSettingsStore where T : class
{
    private readonly IAdminSettingsStore<T> _inner;

    public TypedAdminSettingsStoreAdapter(IAdminSettingsStore<T> inner) => _inner = inner;

    public async Task<string?> LoadAsync(AdminSettingsDescriptor descriptor, CancellationToken cancellationToken)
    {
        var value = await _inner.LoadAsync(cancellationToken);
        return value is null ? null : AdminSettingsSerializer.Serialize(descriptor, value);
    }

    public Task SaveAsync(AdminSettingsDescriptor descriptor, string json, Guid? userKey, CancellationToken cancellationToken)
    {
        var value = (T)AdminSettingsSerializer.Deserialize(descriptor, json);
        return _inner.SaveAsync(value, userKey, cancellationToken);
    }
}
