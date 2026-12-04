using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Umbraco.Cms.Core.Cache;
using Webwonders.Baseline.Admin.Caching;
using Webwonders.Baseline.Admin.Models;
using Webwonders.Baseline.Admin.Stores;

namespace Webwonders.Baseline.Admin.Services;

internal sealed class AdminSettingsService : IAdminSettingsService
{
    private readonly IAdminSettingsRegistry _registry;
    private readonly AdminSettingsCache _cache;
    private readonly Action<string> _refreshServers;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<AdminSettingsService> _logger;

    public AdminSettingsService(
        IAdminSettingsRegistry registry,
        AdminSettingsCache cache,
        DistributedCache distributedCache,
        IServiceScopeFactory scopeFactory,
        ILogger<AdminSettingsService> logger)
        : this(
            registry,
            cache,
            alias => distributedCache.RefreshByPayload(
                AdminSettingsCacheRefresher.UniqueId,
                new[] { new AdminSettingsCacheRefresher.JsonPayload(alias) }),
            scopeFactory,
            logger)
    {
    }

    /// <summary>
    /// Test seam: <paramref name="refreshServers"/> replaces the distributed cache refresh, which needs a
    /// running Umbraco. Internal, so DI (public constructors only) never picks it.
    /// </summary>
    internal AdminSettingsService(
        IAdminSettingsRegistry registry,
        AdminSettingsCache cache,
        Action<string> refreshServers,
        IServiceScopeFactory scopeFactory,
        ILogger<AdminSettingsService> logger)
    {
        _registry = registry;
        _cache = cache;
        _refreshServers = refreshServers;
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    public T Get<T>() where T : class => (T)Get(GetDescriptor(typeof(T)));

    public object Get(string alias) => Get(GetDescriptor(alias));

    public async Task<T> GetAsync<T>(CancellationToken cancellationToken = default) where T : class =>
        (T)await GetAsync(GetDescriptor(typeof(T)), cancellationToken);

    public Task<object> GetAsync(string alias, CancellationToken cancellationToken = default) =>
        GetAsync(GetDescriptor(alias), cancellationToken);

    public Task SaveAsync<T>(T value, Guid? userKey = null, CancellationToken cancellationToken = default) where T : class
    {
        ArgumentNullException.ThrowIfNull(value);
        // typeof(T), so an instance of a subclass of a registered class saves as that class.
        var type = typeof(T) == typeof(object) ? value.GetType() : typeof(T);
        return SaveAsync(GetDescriptor(type), value, userKey, cancellationToken);
    }

    public Task SaveAsync(string alias, object value, Guid? userKey = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(value);
        return SaveAsync(GetDescriptor(alias), value, userKey, cancellationToken);
    }

    public void Invalidate(string alias)
    {
        var descriptor = GetDescriptor(alias);
        _cache.Clear(descriptor.Alias);
        _refreshServers(descriptor.Alias);
    }

    public void Invalidate<T>() where T : class => Invalidate(GetDescriptor(typeof(T)).Alias);

    /// <summary>Validates a settings object; returns the errors keyed by property alias (empty when valid).</summary>
    internal static Dictionary<string, string[]> Validate(AdminSettingsDescriptor descriptor, object value)
    {
        var errors = new Dictionary<string, string[]>();
        foreach (var property in descriptor.Properties)
        {
            var messages = AdminValueConverter.Validate(property, property.Property.GetValue(value));
            if (messages.Count > 0)
                errors[property.Alias] = messages.ToArray();
        }

        return errors;
    }

    // Copy-on-read: the cache holds the normalised JSON and every read deserialises a new instance.
    // No caller ever gets an object that the cache or another caller also holds, so mutating a
    // returned object cannot leak into later reads.

    internal object Get(AdminSettingsDescriptor descriptor)
    {
        if (_cache.TryGet(descriptor.Alias, out var cached) && cached is not null)
            return AdminSettingsSerializer.Deserialize(descriptor, cached);

        // Sync-over-async: the default store completes synchronously; custom stores should not
        // depend on a synchronization context (there is none in ASP.NET Core).
        return GetAsync(descriptor, CancellationToken.None).GetAwaiter().GetResult();
    }

    internal async Task<object> GetAsync(AdminSettingsDescriptor descriptor, CancellationToken cancellationToken)
    {
        if (_cache.TryGet(descriptor.Alias, out var cached) && cached is not null)
            return AdminSettingsSerializer.Deserialize(descriptor, cached);

        var generation = _cache.Generation;
        var stored = await WithStoreAsync(descriptor, store => store.LoadAsync(descriptor, cancellationToken));

        // Read the stored JSON once (logging values that cannot be read), then cache the normalised JSON of
        // the result, so later reads only deserialise clean JSON. The instance returned here is not cached.
        var value = AdminSettingsSerializer.Deserialize(descriptor, stored, _logger);
        _cache.Set(descriptor.Alias, AdminSettingsSerializer.Serialize(descriptor, value), generation);
        return value;
    }

    internal async Task SaveAsync(AdminSettingsDescriptor descriptor, object value, Guid? userKey, CancellationToken cancellationToken)
    {
        if (!descriptor.ClrType.IsInstanceOfType(value))
            throw new ArgumentException($"Value is not a '{descriptor.ClrType.FullName}'.", nameof(value));

        var errors = Validate(descriptor, value);
        if (errors.Count > 0)
            throw new AdminSettingsValidationException(descriptor.Alias, errors);

        var json = AdminSettingsSerializer.Serialize(descriptor, value);
        await WithStoreAsync(descriptor, async store =>
        {
            await store.SaveAsync(descriptor, json, userKey, cancellationToken);
            return true;
        });

        Invalidate(descriptor.Alias);
    }

    internal AdminSettingsDescriptor GetDescriptor(string alias) =>
        _registry.TryGet(alias, out var descriptor)
            ? descriptor
            : throw new ArgumentException($"No admin settings are registered with alias '{alias}'.", nameof(alias));

    internal AdminSettingsDescriptor GetDescriptor(Type type) =>
        _registry.TryGet(type, out var descriptor)
            ? descriptor
            : throw new InvalidOperationException(
                $"'{type.FullName}' is not registered as admin settings. Call builder.AddAdminSettings<{type.Name}>() in a composer.");

    private async Task<TResult> WithStoreAsync<TResult>(AdminSettingsDescriptor descriptor, Func<IAdminSettingsStore, Task<TResult>> action)
    {
        await using var scope = _scopeFactory.CreateAsyncScope();
        var store = ResolveStore(scope.ServiceProvider, descriptor);
        return await action(store);
    }

    private static IAdminSettingsStore ResolveStore(IServiceProvider services, AdminSettingsDescriptor descriptor)
    {
        if (descriptor.StoreType is null)
            return services.GetRequiredService<IAdminSettingsStore>();

        var instance = ActivatorUtilities.GetServiceOrCreateInstance(services, descriptor.StoreType);

        var typedInterface = typeof(IAdminSettingsStore<>).MakeGenericType(descriptor.ClrType);
        if (typedInterface.IsInstanceOfType(instance))
        {
            var adapterType = typeof(TypedAdminSettingsStoreAdapter<>).MakeGenericType(descriptor.ClrType);
            return (IAdminSettingsStore)Activator.CreateInstance(adapterType, instance)!;
        }

        return (IAdminSettingsStore)instance;
    }
}

internal sealed class AdminSettings<T> : IAdminSettings<T> where T : class
{
    private readonly IAdminSettingsService _service;

    public AdminSettings(IAdminSettingsService service) => _service = service;

    public T Value => _service.Get<T>();
}
