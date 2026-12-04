namespace Webwonders.Baseline.Admin.Models;

/// <summary>
/// The schema of a registered settings class. Built once at startup by the registry.
/// </summary>
public sealed class AdminSettingsDescriptor
{
    internal AdminSettingsDescriptor(
        Type clrType,
        string alias,
        string name,
        string package,
        string? packageIcon,
        string icon,
        int sortOrder,
        string? description,
        Type? storeType,
        IReadOnlyList<AdminPropertyDescriptor> properties)
    {
        ClrType = clrType;
        Alias = alias;
        Name = name;
        Package = package;
        PackageIcon = packageIcon;
        Icon = icon;
        SortOrder = sortOrder;
        Description = description;
        StoreType = storeType;
        Properties = properties;
    }

    public Type ClrType { get; }
    public string Alias { get; }
    public string Name { get; }
    public string Package { get; }
    public string? PackageIcon { get; }
    public string Icon { get; }
    public int SortOrder { get; }
    public string? Description { get; }

    /// <summary>The custom store type, or null for the default store.</summary>
    public Type? StoreType { get; internal set; }

    /// <summary>Properties in display order.</summary>
    public IReadOnlyList<AdminPropertyDescriptor> Properties { get; }

    /// <summary>Creates a new instance with the class defaults.</summary>
    public object CreateInstance() => Activator.CreateInstance(ClrType)!;
}
