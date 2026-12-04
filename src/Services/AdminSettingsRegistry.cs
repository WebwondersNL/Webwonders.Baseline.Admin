using System.Diagnostics.CodeAnalysis;
using Webwonders.Baseline.Admin.Models;
using Webwonders.Baseline.Admin.Stores;

namespace Webwonders.Baseline.Admin.Services;

/// <summary>
/// Holds the descriptors of all registered settings classes. Filled while composing; the descriptors
/// are built once, at registration.
/// </summary>
internal sealed class AdminSettingsRegistry : IAdminSettingsRegistry
{
    private readonly Dictionary<string, AdminSettingsDescriptor> _byAlias = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<Type, AdminSettingsDescriptor> _byType = new();
    private readonly object _lock = new();

    public IReadOnlyCollection<AdminSettingsDescriptor> Descriptors
    {
        get
        {
            lock (_lock) return _byAlias.Values.ToList();
        }
    }

    public bool TryGet(string alias, [NotNullWhen(true)] out AdminSettingsDescriptor? descriptor)
    {
        lock (_lock) return _byAlias.TryGetValue(alias, out descriptor);
    }

    public bool TryGet(Type type, [NotNullWhen(true)] out AdminSettingsDescriptor? descriptor)
    {
        lock (_lock) return _byType.TryGetValue(type, out descriptor);
    }

    /// <summary>
    /// Registers a settings class. Registering the same class again is a no-op (a store given
    /// the second time replaces the first). A different class with the same alias throws.
    /// </summary>
    internal AdminSettingsDescriptor Register(Type type, Type? storeType)
    {
        lock (_lock)
        {
            if (_byType.TryGetValue(type, out var existing))
            {
                if (storeType is not null)
                {
                    ValidateStore(existing, storeType);
                    existing.StoreType = storeType;
                }

                return existing;
            }

            var descriptor = AdminSchemaBuilder.Build(type);

            if (_byAlias.TryGetValue(descriptor.Alias, out var clash))
                throw new InvalidOperationException(
                    $"Duplicate admin settings alias '{descriptor.Alias}': it is used by both '{clash.ClrType.FullName}' and '{type.FullName}'. Aliases must be unique.");

            if (storeType is not null)
                descriptor.StoreType = storeType;
            if (descriptor.StoreType is not null)
                ValidateStore(descriptor, descriptor.StoreType);

            _byAlias[descriptor.Alias] = descriptor;
            _byType[type] = descriptor;
            return descriptor;
        }
    }

    private static void ValidateStore(AdminSettingsDescriptor descriptor, Type storeType)
    {
        if (storeType.IsAbstract || storeType.IsInterface || storeType.IsGenericTypeDefinition)
            throw new InvalidOperationException(
                $"Store '{storeType.FullName}' for admin settings '{descriptor.Alias}' must be a concrete class.");

        var typed = typeof(IAdminSettingsStore<>).MakeGenericType(descriptor.ClrType);
        if (!typeof(IAdminSettingsStore).IsAssignableFrom(storeType) && !typed.IsAssignableFrom(storeType))
            throw new InvalidOperationException(
                $"Store '{storeType.FullName}' for admin settings '{descriptor.Alias}' must implement IAdminSettingsStore or IAdminSettingsStore<{descriptor.ClrType.Name}>.");
    }
}
