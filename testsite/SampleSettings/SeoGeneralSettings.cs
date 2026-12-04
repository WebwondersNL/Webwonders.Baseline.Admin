using Webwonders.Baseline.Admin.Attributes;

namespace Webwonders.Admin.TestSite.SampleSettings;

public enum SeoMode
{
    Off,
    Basic,
    Advanced,
}

/// <summary>Sample page 1 of the "SEO Toolkit" package (default database store).</summary>
[AdminSettings("seoToolkit.general", "General",
    Package = "SEO Toolkit",
    PackageIcon = "icon-search",
    Icon = "icon-settings",
    SortOrder = 0,
    Description = "Global SEO behaviour")]
public class SeoGeneralSettings
{
    [AdminSetting(Label = "Site name", Description = "Appended to page titles", Group = "Titles", Mandatory = true, Config = "{\"maxChars\":60}")]
    public string SiteName { get; set; } = "";

    [AdminSetting(Label = "Title separator", Group = "Titles", ValidationRegex = "^.{1,3}$", ValidationMessage = "Use 1 to 3 characters")]
    public string TitleSeparator { get; set; } = " | ";

    [AdminSetting(Label = "Enabled")]
    public bool Enabled { get; set; } = true;

    [AdminSetting(Label = "Robots.txt", Editor = AdminEditor.TextArea, Group = "Crawling")]
    public string Robots { get; set; } = "User-agent: *\nDisallow:";

    [AdminSetting(Label = "Max items", Description = "Maximum number of items in the sitemap", Group = "Crawling")]
    public int MaxItems { get; set; } = 10;

    [AdminSetting(Label = "Mode")]
    public SeoMode Mode { get; set; } = SeoMode.Basic;

    [AdminSetting(Label = "Blocked paths", Group = "Crawling")]
    public List<string> BlockedPaths { get; set; } = new() { "/umbraco" };

    // No attribute: not shown and not stored.
    public string NotShown { get; set; } = "";
}
