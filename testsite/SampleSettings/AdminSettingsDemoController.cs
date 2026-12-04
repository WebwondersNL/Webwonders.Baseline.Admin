using Microsoft.AspNetCore.Mvc;
using Webwonders.Baseline.Admin.Services;

namespace Webwonders.Admin.TestSite.SampleSettings;

/// <summary>Front-end demo at <c>/admin-settings-demo</c>: shows how to read settings in code.</summary>
public class AdminSettingsDemoController : Controller
{
    private readonly IAdminSettings<SeoGeneralSettings> _seoGeneral;
    private readonly IAdminSettingsService _settingsService;

    public AdminSettingsDemoController(IAdminSettings<SeoGeneralSettings> seoGeneral, IAdminSettingsService settingsService)
    {
        _seoGeneral = seoGeneral;
        _settingsService = settingsService;
    }

    [HttpGet("admin-settings-demo")]
    public IActionResult Index() => View("~/Views/AdminSettingsDemo.cshtml", new AdminSettingsDemoModel(
        _seoGeneral.Value,
        _settingsService.Get<SeoSocialSettings>(),
        _settingsService.Get<NewsletterSettings>()));
}

public record AdminSettingsDemoModel(SeoGeneralSettings SeoGeneral, SeoSocialSettings SeoSocial, NewsletterSettings Newsletter);
