using System.Text.Json;
using Webwonders.Baseline.Admin.Stores;

namespace Webwonders.Admin.TestSite.SampleSettings;

/// <summary>
/// Sample custom store: keeps <see cref="NewsletterSettings"/> in <c>App_Data/newsletter-settings.json</c>
/// instead of the wwAdminSettings table. Caching is done by the Admin package around the store.
/// </summary>
public class JsonFileNewsletterStore : IAdminSettingsStore<NewsletterSettings>
{
    private static readonly SemaphoreSlim Lock = new(1, 1);
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web) { WriteIndented = true };

    private readonly string _path;

    public JsonFileNewsletterStore(IWebHostEnvironment environment)
    {
        _path = Path.Combine(environment.ContentRootPath, "App_Data", "newsletter-settings.json");
    }

    public async Task<NewsletterSettings?> LoadAsync(CancellationToken cancellationToken)
    {
        if (!File.Exists(_path))
            return null;

        await using var stream = File.OpenRead(_path);
        return await JsonSerializer.DeserializeAsync<NewsletterSettings>(stream, JsonOptions, cancellationToken);
    }

    public async Task SaveAsync(NewsletterSettings value, Guid? userKey, CancellationToken cancellationToken)
    {
        await Lock.WaitAsync(cancellationToken);
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
            var temp = _path + ".tmp";
            await using (var stream = File.Create(temp))
            {
                await JsonSerializer.SerializeAsync(stream, value, JsonOptions, cancellationToken);
            }

            File.Move(temp, _path, overwrite: true);
        }
        finally
        {
            Lock.Release();
        }
    }
}
