# Webwonders.Baseline.Admin

An extensible **Admin** section for Umbraco 17. Any package (or your own site) registers a plain C#
settings class tagged with attributes. The Admin section shows it in a tree, renders it with standard
Umbraco property editors and stores the values in its own database table, so configuration never
ends up stored as content.

## Install

Requires Umbraco 17 (.NET 10).

```
dotnet add package Webwonders.Baseline.Admin
```

On startup the package migration creates the `wwAdminSettings` table and gives the `admin` user group
access to the **Admin** section. Give other user groups access in the **Users** section under
*User groups* > (group) > *Sections*.

## Register a settings page

```csharp
using Webwonders.Baseline.Admin.Attributes;

public enum SeoMode { Off, Basic, Advanced }

[AdminSettings("seoToolkit.general", "General",
    Package = "SEO Toolkit",           // tree folder; pages with the same Package are grouped
    PackageIcon = "icon-search",
    Icon = "icon-settings",
    SortOrder = 0,
    Description = "Global SEO behaviour")]
public class SeoGeneralSettings
{
    [AdminSetting(Label = "Site name", Description = "Appended to page titles", Group = "Titles",
        Mandatory = true, Config = "{\"maxChars\":60}")]
    public string SiteName { get; set; } = "";

    [AdminSetting(Label = "Enabled")]
    public bool Enabled { get; set; } = true;

    [AdminSetting(Label = "Robots.txt", Editor = AdminEditor.TextArea)]
    public string Robots { get; set; } = "";

    [AdminSetting(Label = "Mode")]
    public SeoMode Mode { get; set; } = SeoMode.Basic;

    [AdminSetting(Label = "Blocked paths")]
    public List<string> BlockedPaths { get; set; } = new();

    public string NotShown { get; set; } = "";   // no attribute: not shown, not stored
}
```

Register it in a composer:

```csharp
using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.DependencyInjection;
using Webwonders.Baseline.Admin.Configuration;

public class MySettingsComposer : IComposer
{
    public void Compose(IUmbracoBuilder builder)
    {
        builder.AddAdminSettings<SeoGeneralSettings>();

        // or register every [AdminSettings] class in an assembly instead:
        // builder.AddAdminSettingsFromAssembly(typeof(MySettingsComposer).Assembly);
    }
}
```

The page now shows up in the **Admin** section under *SEO Toolkit > General*.
The property initialisers are the defaults until someone saves the page. Properties that are missing
from the stored values keep their defaults, so adding a property is a safe change.
Aliases must be unique: a duplicate alias, an unsupported property type or invalid `Config` JSON throws
at startup with a clear message.

### Attribute options

`[AdminSettings(alias, name)]`: `Package`, `PackageIcon`, `Icon`, `SortOrder`, `Description`, `Store`.

`[AdminSetting]`: `Label`, `Description`, `Group` (box; properties without a group go in "General"),
`SortOrder` (otherwise declaration order), `Mandatory`, `ValidationRegex`, `ValidationMessage`,
`Editor`, `Config` (data type configuration as a JSON object), and the raw overrides `EditorUiAlias` /
`EditorAlias` to use any property editor, including third-party ones (the value is passed as raw JSON
and bound to the property when its type allows it).

### Supported types

| CLR type | Editor | Property editor UI |
|---|---|---|
| `string` | TextBox (default), `TextArea`, `ColorPicker` | Text box, Textarea, Eye dropper |
| `bool` | Toggle | Toggle |
| `int`, `long` (and other integer types) | Integer (default), `Decimal` | Integer, Decimal |
| `decimal`, `double`, `float` | Decimal | Decimal |
| any `enum` | Dropdown | Dropdown (the enum names) |
| `DateTime`, `DateTimeOffset` | DateTime | Date picker (with time) |
| `List<string>`, `string[]`, `IEnumerable<string>`, `IReadOnlyList<string>`, ... | MultipleTextString | Repeatable text strings |
| `Guid` / `Guid?` + `Editor = AdminEditor.ContentPicker` | ContentPicker | Document picker (stores the document key) |
| `Guid` / `Guid?` + `Editor = AdminEditor.MediaPicker` | MediaPicker | Media picker (stores the media key) |

Nullable versions (`int?`, `DateTime?`, ...) are supported too.

## Read the settings

Inject `IAdminSettings<T>` wherever dependency injection is available (controllers, view components,
views with `@inject`, your own services):

```csharp
using Webwonders.Baseline.Admin.Services;

public class MyService
{
    private readonly IAdminSettings<SeoGeneralSettings> _settings;

    public MyService(IAdminSettings<SeoGeneralSettings> settings) => _settings = settings;

    public string Title(string page) => $"{page} | {_settings.Value.SiteName}";
}
```

`IAdminSettings<T>.Value` always returns the current settings and is safe to use in singletons
(register your own classes as usual, e.g. `builder.Services.AddSingleton<MyService>()` in the composer).
To read and write settings from code, inject `IAdminSettingsService` (same namespace):

```csharp
var settings = adminSettingsService.Get<SeoGeneralSettings>();  // or await GetAsync<SeoGeneralSettings>()
settings.SiteName = "My site";                                   // change the copy you got back...
await adminSettingsService.SaveAsync(settings);                  // ...then save it: validates, then saves (optional: userKey)

adminSettingsService.Invalidate<SeoGeneralSettings>();           // only needed when a custom store's data changed elsewhere
```

`SaveAsync` stores the whole object and throws `AdminSettingsValidationException` (with the errors per
property) when a `Mandatory` or `ValidationRegex` rule fails.

Values are cached in memory; saving clears the cache on every server through a distributed cache
refresher, so load-balanced setups stay in sync.

Every read (`.Value`, `Get`, `GetAsync`) returns a **fresh copy**. Changing it affects nobody else and
is not stored until you call `SaveAsync`. A read costs a few microseconds, so read once per operation
(e.g. `var s = _settings.Value;`) rather than inside a loop.

## Custom storage

By default values are stored as JSON in the `wwAdminSettings` table. A settings page can use its own
store instead (your own table, a file, an external API...). Implement `IAdminSettingsStore<T>`; this
example keeps the values in a JSON file:

```csharp
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Webwonders.Baseline.Admin.Attributes;
using Webwonders.Baseline.Admin.Stores;

[AdminSettings("newsletter.settings", "Newsletter", Package = "Newsletter")]
public class NewsletterSettings
{
    [AdminSetting(Label = "Sender address", Mandatory = true)]
    public string SenderAddress { get; set; } = "";
}

public class NewsletterSettingsStore : IAdminSettingsStore<NewsletterSettings>
{
    private readonly string _path;

    public NewsletterSettingsStore(IWebHostEnvironment env) =>
        _path = Path.Combine(env.ContentRootPath, "App_Data", "newsletter-settings.json");

    public async Task<NewsletterSettings?> LoadAsync(CancellationToken cancellationToken)
    {
        // return null when nothing is stored yet: the class defaults apply
        if (!File.Exists(_path)) return null;
        await using var stream = File.OpenRead(_path);
        return await JsonSerializer.DeserializeAsync<NewsletterSettings>(stream, cancellationToken: cancellationToken);
    }

    public async Task SaveAsync(NewsletterSettings value, Guid? userKey, CancellationToken cancellationToken)
    {
        // throw to fail the save: the message is shown in the backoffice
        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
        await using var stream = File.Create(_path);
        await JsonSerializer.SerializeAsync(stream, value, cancellationToken: cancellationToken);
    }
}
```

and opt in per class, in the composer or on the attribute:

```csharp
builder.AddAdminSettings<NewsletterSettings>(o => o.UseStore<NewsletterSettingsStore>());
// or: [AdminSettings("newsletter.settings", "Newsletter", Package = "Newsletter", Store = typeof(NewsletterSettingsStore))]
```

Stores are resolved from dependency injection in a new scope per call (they are registered as scoped
if you did not register them), so scoped dependencies are fine. Validation runs before the store is
called, and caching stays in the Admin package around your store. If your data can change outside the
Admin section, call `IAdminSettingsService.Invalidate<T>()` afterwards.

There is also a JSON based `IAdminSettingsStore` (it receives the settings descriptor and the stored
JSON). Register your own implementation as `IAdminSettingsStore` to replace the default database store
for every page that has no store of its own.

## AI agent skill

The package ships an [Agent Skill](https://github.com/WebwondersNL/Webwonders.Baseline.Admin/tree/main/skills/webwonders-baseline-admin)
(`SKILL.md`) that teaches coding agents such as Claude Code or OpenAI Codex how to add, read, save and
custom-store settings with this package. Copy the `webwonders-baseline-admin` folder into your agent's
skills folder (for Claude Code: `.claude/skills/` in your repo, or `~/.claude/skills/`). The same file is
also inside the NuGet package (`skills/webwonders-baseline-admin/SKILL.md`), matching the installed version.

## API

The backoffice uses a Management API at `/umbraco/webwonders-admin/api/v1` (Swagger document
`webwonders-admin`), which requires a backoffice user with access to the Admin section.

## Development

Repository layout:

- `src/`: the package (`Webwonders.Baseline.Admin.csproj`). C# in `Attributes/`, `Configuration/`,
  `Controllers/`, `Services/`, `Stores/`, `Persistence/`, `Migrations/`, `Caching/`, `Security/`, `OpenApi/`.
- `src/Client/`: the TypeScript backoffice extension (Vite), built into `src/wwwroot/App_Plugins/Webwonders-Admin/`.
- `testsite/`: an Umbraco 17 site that references the package project directly.
- `docs/ARCHITECTURE.md`: the contract between the C# backend and the client (API shapes, storage).

Run the test site:

```
cd src/Client && npm install && npm run build   # builds the backoffice extension
cd ../../testsite && dotnet run
```

In Development the site installs unattended with `admin@example.com` / `adminpassword123!`
at https://localhost:44363/umbraco (use HTTPS: the backoffice login does not work over plain HTTP).
The sample settings in `testsite/SampleSettings/` cover every editor type across two packages ("SEO Toolkit" with two pages in the database, "Newsletter" with a custom
JSON file store in `testsite/App_Data/`). `/admin-settings-demo` renders the current values.
Swagger: `/umbraco/swagger/?urls.primaryName=Webwonders%20Admin%20API`
(JSON at `/umbraco/swagger/webwonders-admin/swagger.json`).

If the API returns 404 instead of 401 after adding controllers to an existing checkout, delete
`testsite/obj` and rebuild: the generated MVC application-part list of the test site can be stale.
