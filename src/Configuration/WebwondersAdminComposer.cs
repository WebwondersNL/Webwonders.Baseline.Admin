using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.DependencyInjection;

namespace Webwonders.Baseline.Admin.Configuration;

public class WebwondersAdminComposer : IComposer
{
    public void Compose(IUmbracoBuilder builder)
    {
        builder.AddWebwondersAdmin();
    }
}
