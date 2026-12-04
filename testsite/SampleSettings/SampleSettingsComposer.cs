using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.DependencyInjection;
using Webwonders.Baseline.Admin.Configuration;

namespace Webwonders.Admin.TestSite.SampleSettings;

/// <summary>Registers the sample settings pages, as a consuming package would.</summary>
public class SampleSettingsComposer : IComposer
{
    public void Compose(IUmbracoBuilder builder)
    {
        builder.AddAdminSettings<SeoGeneralSettings>();
        builder.AddAdminSettings<SeoSocialSettings>();
        builder.AddAdminSettings<NewsletterSettings>(o => o.UseStore<JsonFileNewsletterStore>());
    }
}
