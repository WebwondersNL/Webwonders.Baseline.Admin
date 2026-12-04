namespace Webwonders.Baseline.Admin;

public static class Constants
{
    /// <summary>Package name, also the name of the package migration plan.</summary>
    public const string PackageName = "Webwonders.Baseline.Admin";

    /// <summary>Alias of the backoffice section (registered by the client manifest).</summary>
    public const string SectionAlias = "Webwonders.Admin";

    /// <summary>Name of the Swagger/OpenAPI document and the MapToApi name of the controllers.</summary>
    public const string ApiName = "webwonders-admin";

    /// <summary>Authorization policy that requires access to the <see cref="SectionAlias"/> section.</summary>
    public const string SectionAccessPolicy = "WebwondersAdminSectionAccess";

    /// <summary>Default database table for stored settings.</summary>
    public const string TableName = "wwAdminSettings";

    /// <summary>Unique id of <see cref="Caching.AdminSettingsCacheRefresher"/>.</summary>
    public const string CacheRefresherId = "8E3C2B0A-6F7D-4C55-9C1E-3A7B5D2F9E41";

    /// <summary>Group name used for properties without a <c>Group</c>.</summary>
    public const string DefaultGroupName = "General";

    /// <summary>Package (tree folder) name used for settings without a <c>Package</c>.</summary>
    public const string DefaultPackageName = "Settings";

    public const string DefaultPackageIcon = "icon-folder";
    public const string DefaultPageIcon = "icon-settings";

    /// <summary>Date/time format used for the DateTime editor value.</summary>
    public const string DateTimeFormat = "yyyy-MM-dd HH:mm:ss";
}
