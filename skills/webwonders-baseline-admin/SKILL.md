---
name: webwonders-baseline-admin
description: Add, read, save or custom-store configuration with the Webwonders.Baseline.Admin Umbraco 17 package (the extensible "Admin" backoffice section). Use when a project references Webwonders.Baseline.Admin, when code uses [AdminSettings]/[AdminSetting], IAdminSettings<T>, IAdminSettingsService or IAdminSettingsStore, or when someone wants package or site settings editable in the Umbraco backoffice instead of storing them as content or in appsettings.json.
---

# Webwonders.Baseline.Admin

An Umbraco 17 (.NET 10) package. A settings page is a plain C# class tagged with attributes. The
**Admin** section shows it in a tree (package folder > page), renders each property with a standard
Umbraco property editor, validates it, and stores the values outside of content (by default as JSON
in the `wwAdminSettings` table). Code reads the values through a typed, cached accessor.

Use it for configuration editors should be able to change: API keys, feature toggles, sender
addresses, robots.txt, allowlists. Do not use it for content (anything that varies per page or culture).

## Workflow: add a settings page

1. Check that the project references the package (`dotnet add package Webwonders.Baseline.Admin`).
2. Write the settings class: `[AdminSettings(alias, name, Package = ...)]` on the class, `[AdminSetting]` on
   every property that should be editable. Give every property a sensible default in its initialiser.
3. Register it in a composer with `builder.AddAdminSettings<T>()`.
4. Inject `IAdminSettings<T>` where the values are needed and read `.Value`.
5. Build and run. Mistakes in the class fail at startup with a clear `InvalidOperationException`; read it
   rather than guessing. The page appears in the backoffice under **Admin** > *Package* > *Name*.
   Users need the Admin section on their user group (the `admin` group gets it automatically).

```csharp
using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.DependencyInjection;
using Webwonders.Baseline.Admin.Attributes;
using Webwonders.Baseline.Admin.Configuration;

namespace MyPackage.Settings;

public enum ShareMode { Off, Basic, Full }

[AdminSettings("myPackage.general", "General",
    Package = "My Package",          // tree folder; pages with the same Package are grouped
    PackageIcon = "icon-box",
    Icon = "icon-settings",
    Description = "Global behaviour of My Package")]
public class MyPackageSettings
{
    [AdminSetting(Label = "API key", Group = "Connection", Mandatory = true)]
    public string ApiKey { get; set; } = "";

    [AdminSetting(Label = "Endpoint", Group = "Connection",
        ValidationRegex = "^https://", ValidationMessage = "Use an https:// URL")]
    public string Endpoint { get; set; } = "https://api.example.com";

    [AdminSetting(Label = "Enabled")]
    public bool Enabled { get; set; } = true;

    [AdminSetting(Label = "Timeout (seconds)", Config = "{\"min\":1,\"max\":120}")]
    public int TimeoutSeconds { get; set; } = 30;

    [AdminSetting(Label = "Share mode")]
    public ShareMode Mode { get; set; } = ShareMode.Basic;

    [AdminSetting(Label = "Blocked paths")]
    public List<string> BlockedPaths { get; set; } = new();

    [AdminSetting(Label = "Thank-you page", Editor = AdminEditor.ContentPicker)]
    public Guid? ThankYouPage { get; set; }

    [AdminSetting(Label = "Notes", Editor = AdminEditor.TextArea)]
    public string Notes { get; set; } = "";
}

public class MyPackageSettingsComposer : IComposer
{
    public void Compose(IUmbracoBuilder builder) =>
        builder.AddAdminSettings<MyPackageSettings>();
        // or: builder.AddAdminSettingsFromAssembly(typeof(MyPackageSettingsComposer).Assembly);
}
```

## Types and editors

`Editor = AdminEditor.Auto` (the default) picks the editor from the property type:

| Property type | Editor (default first) |
|---|---|
| `string` | `TextBox`, `TextArea`, `ColorPicker` |
| `bool` | `Toggle` |
| `int`, `long`, other integers | `Integer`, `Decimal` |
| `decimal`, `double`, `float` | `Decimal` |
| any `enum` | `Dropdown` (shows and stores the enum member names) |
| `DateTime`, `DateTimeOffset` | `DateTime` |
| `List<string>`, `string[]`, `IEnumerable<string>`, `IReadOnlyList<string>` | `MultipleTextString` |
| `Guid` / `Guid?` | must set `ContentPicker` or `MediaPicker` (stores the document/media key) |

Nullable value types work too. Anything else (nested objects, dictionaries, lists of non-strings) is
not supported and throws at startup. Split complex config into several properties or pages instead.

`[AdminSetting]` options: `Label`, `Description`, `Group` (a box on the page; default "General"),
`SortOrder` (otherwise declaration order), `Mandatory`, `ValidationRegex` + `ValidationMessage` (strings and
string lists), `Editor`, `Config` (the data type configuration as a JSON object, e.g. `{"maxChars":60}`),
and the raw overrides `EditorUiAlias` / `EditorAlias` for any other property editor.
`[AdminSettings]` options: `Package`, `PackageIcon`, `Icon`, `SortOrder`, `Description`, `Store`.

## Read and save values

```csharp
using Webwonders.Baseline.Admin.Services;

namespace MyPackage.Settings;

public class MyPackageClient
{
    private readonly IAdminSettings<MyPackageSettings> _settings;
    private readonly IAdminSettingsService _settingsService;

    public MyPackageClient(IAdminSettings<MyPackageSettings> settings, IAdminSettingsService settingsService)
    {
        _settings = settings;
        _settingsService = settingsService;
    }

    public bool IsEnabled()
    {
        var settings = _settings.Value;     // read once per operation, then use the local
        return settings.Enabled && settings.ApiKey.Length > 0;
    }

    public async Task DisableAsync()
    {
        var settings = await _settingsService.GetAsync<MyPackageSettings>();
        settings.Enabled = false;                       // change the copy...
        await _settingsService.SaveAsync(settings);     // ...and save it (validates first)
    }
}
```

- `IAdminSettings<T>` is a singleton-safe accessor: inject it anywhere (services, controllers, view
  components, `@inject` in views). Register your own classes in the composer as usual, e.g.
  `builder.Services.AddSingleton<MyPackageClient>()`.
- Every read (`.Value`, `Get`, `GetAsync`) returns a **fresh copy** (a few microseconds). Mutating it never
  affects other requests and is not stored until `SaveAsync`. Don't read `.Value` inside a loop.
- `SaveAsync` throws `AdminSettingsValidationException` (with `Errors` per property alias) when a
  `Mandatory` or `ValidationRegex` rule fails. Saving refreshes the cache on every server.

## Custom storage

By default values live in `wwAdminSettings`. To keep a page's values somewhere else (your own table, a
file, an external system), implement `IAdminSettingsStore<T>` and opt in per class:

```csharp
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.DependencyInjection;
using Webwonders.Baseline.Admin.Attributes;
using Webwonders.Baseline.Admin.Configuration;
using Webwonders.Baseline.Admin.Stores;

namespace MyPackage.Newsletter;

[AdminSettings("myPackage.newsletter", "Newsletter", Package = "My Package")]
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
        if (!File.Exists(_path)) return null;           // null: the class defaults apply
        await using var stream = File.OpenRead(_path);
        return await JsonSerializer.DeserializeAsync<NewsletterSettings>(stream, cancellationToken: cancellationToken);
    }

    public async Task SaveAsync(NewsletterSettings value, Guid? userKey, CancellationToken cancellationToken)
    {
        // Throw to fail the save: the editor sees the exception message.
        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
        await using var stream = File.Create(_path);
        await JsonSerializer.SerializeAsync(stream, value, cancellationToken: cancellationToken);
    }
}

public class NewsletterComposer : IComposer
{
    public void Compose(IUmbracoBuilder builder) =>
        builder.AddAdminSettings<NewsletterSettings>(o => o.UseStore<NewsletterSettingsStore>());
        // or on the class: [AdminSettings(..., Store = typeof(NewsletterSettingsStore))]
}
```

The store is resolved from DI in a new scope per call (registered as scoped if you didn't register it),
so scoped dependencies such as `IScopeProvider` are fine. Validation runs before `SaveAsync`; caching
wraps the store. If the stored data can change outside the Admin section, call
`IAdminSettingsService.Invalidate<T>()` afterwards. To replace the default store for every page, register
your own `IAdminSettingsStore` (the JSON-based interface).

## Rules that are easy to get wrong

- **The alias is the storage key.** Never change an existing `[AdminSettings]` alias; it orphans the saved
  values. Use a stable `package.page` style, unique across the whole site (duplicates throw at startup).
- **Property names are storage keys too** (camelCase). Renaming a property, or an enum member used by a
  dropdown, silently resets that value to its default. Add a new property instead, or tell the user the
  value must be re-entered.
- Adding a property is safe: values that are missing from storage keep the class default.
- Properties without `[AdminSetting]` are not shown, not stored, and always have their class default.
- The class needs a public parameterless constructor and public setters for every `[AdminSetting]` property.
- `Guid` properties need `Editor = AdminEditor.ContentPicker` or `MediaPicker`; there is no default editor.
- `Config` must be a JSON object string; check the property editor's configuration keys in Umbraco.
- Don't use this for secrets that must never be visible to backoffice users with Admin section access:
  every user with the section can see and edit every page.

## Troubleshooting

- **Startup throws `InvalidOperationException`** mentioning `[AdminSetting]` or `[AdminSettings]`: the message
  names the class, property and problem (unsupported type, duplicate alias, bad regex or Config JSON,
  invalid store). Fix the class; don't catch it.
- **The Admin section is missing in the backoffice:** the user's group lacks the section. Users > User groups
  > (group) > Sections > add "Admin". Users must log in again.
- **The page is missing from the tree:** the class isn't registered (no `AddAdminSettings<T>()` call, or the
  composer is in an assembly Umbraco doesn't scan).
- **`'X' is not registered as admin settings`** when reading: same cause as above.
- **API:** the backoffice talks to `/umbraco/webwonders-admin/api/v1` (`GET /tree`, `GET/PUT /settings/{alias}`),
  which requires a backoffice user with the Admin section. It is not meant for front-end use; read values
  through `IAdminSettings<T>` instead.
