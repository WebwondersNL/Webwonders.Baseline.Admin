using Webwonders.Baseline.Admin.Attributes;

namespace Webwonders.Admin.TestSite.SampleSettings;

/// <summary>Sample page 2 of the "SEO Toolkit" package (default database store).</summary>
[AdminSettings("seoToolkit.social", "Social sharing",
    Package = "SEO Toolkit",
    Icon = "icon-share-alt",
    SortOrder = 1,
    Description = "Open Graph and social defaults")]
public class SeoSocialSettings
{
    [AdminSetting(Label = "Default share image", Editor = AdminEditor.MediaPicker, Group = "Open Graph")]
    public Guid? DefaultShareImage { get; set; }

    [AdminSetting(Label = "Home page", Editor = AdminEditor.ContentPicker, Group = "Open Graph")]
    public Guid? HomePage { get; set; }

    [AdminSetting(Label = "Brand colour", Editor = AdminEditor.ColorPicker, Group = "Open Graph")]
    public string BrandColor { get; set; } = "#1b264f";

    [AdminSetting(Label = "Hashtags", Group = "Twitter / X")]
    public string[] Hashtags { get; set; } = [];

    [AdminSetting(Label = "Image quality", Description = "0.1 to 1.0", Group = "Images")]
    public decimal ImageQuality { get; set; } = 0.8m;

    [AdminSetting(Label = "Max image size (bytes)", Group = "Images")]
    public long MaxImageSize { get; set; } = 5_000_000;

    [AdminSetting(Label = "Campaign starts", SortOrder = -1)]
    public DateTime? CampaignStart { get; set; }
}
