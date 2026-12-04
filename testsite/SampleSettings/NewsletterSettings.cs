using Webwonders.Baseline.Admin.Attributes;

namespace Webwonders.Admin.TestSite.SampleSettings;

public enum NewsletterFrequency
{
    Daily,
    Weekly,
    Monthly,
}

/// <summary>
/// Sample page of the "Newsletter" package. Stored in a JSON file by <see cref="JsonFileNewsletterStore"/>
/// (registered with <c>o.UseStore&lt;JsonFileNewsletterStore&gt;()</c> in <see cref="SampleSettingsComposer"/>).
/// </summary>
[AdminSettings("newsletter.settings", "Newsletter",
    Package = "Newsletter",
    PackageIcon = "icon-message",
    Icon = "icon-mailbox",
    Description = "Sender and schedule of the newsletter (stored in App_Data/newsletter-settings.json)")]
public class NewsletterSettings
{
    [AdminSetting(Label = "Sender name", Mandatory = true, Group = "Sender")]
    public string SenderName { get; set; } = "Webwonders";

    [AdminSetting(Label = "Sender email", Mandatory = true, Group = "Sender",
        ValidationRegex = @"^[^@\s]+@[^@\s]+\.[^@\s]+$", ValidationMessage = "Enter a valid email address")]
    public string SenderEmail { get; set; } = "newsletter@example.com";

    [AdminSetting(Label = "Double opt-in")]
    public bool DoubleOptIn { get; set; } = true;

    [AdminSetting(Label = "Frequency", Group = "Schedule")]
    public NewsletterFrequency Frequency { get; set; } = NewsletterFrequency.Weekly;

    [AdminSetting(Label = "Next send", Group = "Schedule")]
    public DateTimeOffset? NextSend { get; set; }

    [AdminSetting(Label = "Thank-you page", Editor = AdminEditor.ContentPicker)]
    public Guid ThankYouPage { get; set; }

    [AdminSetting(Label = "Unsubscribe rate alert (%)")]
    public double UnsubscribeAlert { get; set; } = 2.5;
}
