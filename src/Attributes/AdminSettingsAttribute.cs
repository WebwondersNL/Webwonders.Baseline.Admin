namespace Webwonders.Baseline.Admin.Attributes;

/// <summary>
/// Marks a class as an Admin settings page. Register it with
/// <c>builder.AddAdminSettings&lt;T&gt;()</c> or <c>builder.AddAdminSettingsFromAssembly(...)</c>.
/// </summary>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
public sealed class AdminSettingsAttribute : Attribute
{
    public AdminSettingsAttribute(string alias, string name)
    {
        Alias = alias;
        Name = name;
    }

    /// <summary>Unique alias of the settings page, e.g. <c>seoToolkit.general</c>. Also the storage key.</summary>
    public string Alias { get; }

    /// <summary>Display name of the page in the tree.</summary>
    public string Name { get; }

    /// <summary>Tree folder node. Pages with the same package are grouped.</summary>
    public string? Package { get; set; }

    /// <summary>Icon of the package folder node.</summary>
    public string? PackageIcon { get; set; }

    /// <summary>Icon of the page node.</summary>
    public string? Icon { get; set; }

    /// <summary>Sort order of the page within its package.</summary>
    public int SortOrder { get; set; }

    public string? Description { get; set; }

    /// <summary>
    /// Optional custom store. Must implement <c>IAdminSettingsStore</c> or <c>IAdminSettingsStore&lt;T&gt;</c>
    /// for this class. Defaults to the database table <c>wwAdminSettings</c>.
    /// </summary>
    public Type? Store { get; set; }
}
