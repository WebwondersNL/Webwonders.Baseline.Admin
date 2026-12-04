# Webwonders.Baseline.Admin: architecture and contract

An extensible **Admin** section for Umbraco 17. Any package registers a plain C# settings class,
tagged with attributes. The Admin section shows it in a tree, renders it with standard Umbraco
property editors, and stores the values in its own database table, never as content.

## Developer experience (the public API)

```csharp
[AdminSettings("seoToolkit.general", "General",
    Package = "SEO Toolkit",          // tree folder node; pages with the same Package are grouped
    PackageIcon = "icon-search",
    Icon = "icon-settings",
    SortOrder = 0,
    Description = "Global SEO behaviour")]
public class SeoGeneralSettings
{
    [AdminSetting(Label = "Site name", Description = "Appended to page titles", Group = "Titles", Mandatory = true)]
    public string SiteName { get; set; } = "";

    [AdminSetting(Label = "Enabled")]                       // bool   -> Toggle
    public bool Enabled { get; set; } = true;

    [AdminSetting(Label = "Robots.txt", Editor = AdminEditor.TextArea)]
    public string Robots { get; set; } = "";

    [AdminSetting(Label = "Max items")]                     // int    -> Integer
    public int MaxItems { get; set; } = 10;

    [AdminSetting(Label = "Mode")]                          // enum   -> Dropdown
    public SeoMode Mode { get; set; }

    [AdminSetting(Label = "Blocked paths")]                 // List<string> / string[] -> MultipleTextString
    public List<string> BlockedPaths { get; set; } = new();

    public string NotShown { get; set; } = "";              // no attribute -> not shown, not stored
}

// Registration (in the consuming package's composer):
builder.AddAdminSettings<SeoGeneralSettings>();
// or scan an assembly for [AdminSettings] classes:
builder.AddAdminSettingsFromAssembly(typeof(MyComposer).Assembly);

// with a custom store (see "Storage"):
builder.AddAdminSettings<NewsletterSettings>(o => o.UseStore<MyNewsletterStore>());

// Consumption (any DI scope; singleton-safe):
public MyService(IAdminSettings<SeoGeneralSettings> settings) { var name = settings.Value.SiteName; }
// or:
IAdminSettingsService.Get<SeoGeneralSettings>();          // also Get(alias), GetAsync<T>(), GetAsync(alias)
IAdminSettingsService.SaveAsync(SeoGeneralSettings value, Guid? userKey = null); // validates, throws AdminSettingsValidationException
IAdminSettingsService.Invalidate<SeoGeneralSettings>();   // or Invalidate(alias): clear the cache on all servers
```

Namespaces: attributes in `Webwonders.Baseline.Admin.Attributes`, the builder extensions in
`Webwonders.Baseline.Admin.Configuration`, `IAdminSettings<T>` / `IAdminSettingsService` in
`Webwonders.Baseline.Admin.Services`, the store interfaces in `Webwonders.Baseline.Admin.Stores`.

**Copy-on-read.** `IAdminSettings<T>.Value` and every `Get`/`GetAsync` return a new deep copy of the
current settings, never a cached or shared instance. Changing a returned object (including adding to a
list such as `BlockedPaths`) is not saved and is not seen by any other caller or request. To store a
change, save it: `var s = settings.Value; s.SiteName = "x"; await service.SaveAsync(s);`.
A read costs one deserialisation of the cached JSON (a few microseconds for a ~10-property class, plus
allocations), so read `.Value` once per operation, not in a tight loop.
Only `[AdminSetting]` properties are copied: properties without the attribute always have their class
defaults (property initialisers / constructor) on a returned object, because they are never stored.
`SaveAsync<T>` uses the registration of `T`, so an instance of a subclass saves as the registered class
(only the registered class's `[AdminSetting]` properties are stored).

Registration problems (duplicate alias, unsupported property type, a Guid without a picker editor,
invalid `Config` JSON or regex, a store that does not implement a store interface) throw an
`InvalidOperationException` with a clear message while composing, so at startup.
`AdminSettingAttribute` also has `ValidationMessage` (message used when `ValidationRegex` fails;
default "{Label} is not valid").

The defaults in the class (property initialisers) apply until someone saves the page.
Properties that are missing from the stored JSON keep their defaults, so adding a property is a
safe change.

### Type to editor mapping (`AdminEditor.Auto`)

| CLR type | AdminEditor | Schema alias | UI alias | Value shape (JSON) |
|---|---|---|---|---|
| string | TextBox | Umbraco.TextBox | Umb.PropertyEditorUi.TextBox | string |
| string + `Editor = TextArea` | TextArea | Umbraco.TextArea | Umb.PropertyEditorUi.TextArea | string |
| bool | Toggle | Umbraco.TrueFalse | Umb.PropertyEditorUi.Toggle | boolean |
| int / long (also short, byte, ...) | Integer | Umbraco.Integer | Umb.PropertyEditorUi.Integer | number |
| decimal / double / float | Decimal | Umbraco.Decimal | Umb.PropertyEditorUi.Decimal | number |
| enum | Dropdown | Umbraco.DropDown.Flexible | Umb.PropertyEditorUi.Dropdown | string[] (one item, the enum name) |
| DateTime / DateTimeOffset | DateTime | Umbraco.DateTime | Umb.PropertyEditorUi.DatePicker | string "yyyy-MM-dd HH:mm:ss" |
| List<string> / string[] (also IList, IEnumerable, IReadOnlyList of string) | MultipleTextString | Umbraco.MultipleTextstring | Umb.PropertyEditorUi.MultipleTextString | string[] |
| Guid / Guid? + `Editor = ContentPicker` | ContentPicker | Umbraco.ContentPicker | Umb.PropertyEditorUi.DocumentPicker | string (document key) or null |
| Guid / Guid? + `Editor = MediaPicker` | MediaPicker | Umbraco.MediaPicker3 | Umb.PropertyEditorUi.MediaPicker | `[{ "key": "...", "mediaKey": "<guid>" }]` |
| string + `Editor = ColorPicker` | ColorPicker | Umbraco.ColorPicker.EyeDropper | Umb.PropertyEditorUi.EyeDropper | string |

`AdminSettingAttribute` also has `EditorUiAlias` and `EditorAlias` (raw overrides, which can point
at any property editor, including third-party ones; the value is then stored as raw JSON and bound
when the property type allows it) and `Config` (a JSON object string with the editor's data type
configuration, e.g. `"{\"maxChars\":60}"`).
Some editors get a default configuration that `Config` overrides per key: Dropdown (`multiple`, `items`),
DateTime (`format`), MediaPicker (`multiple`, `validationLimit`), ColorPicker (`showAlpha`, `showPalette`),
Integer (`step` 1) and Decimal (`step` 0.000001; without a step the browser only accepts whole numbers).
`SortOrder` orders properties; otherwise declaration order is used. `Group` puts properties in boxes
(the first-seen order of the groups is kept; properties without a group go in a box called "General").

## Storage

Storage is pluggable per settings class; the default is the `wwAdminSettings` table.

```csharp
// Internal abstraction (works on the stored JSON: camelCase names, only [AdminSetting] properties):
public interface IAdminSettingsStore
{
    Task<string?> LoadAsync(AdminSettingsDescriptor d, CancellationToken ct);   // null = nothing stored, defaults apply
    Task SaveAsync(AdminSettingsDescriptor d, string json, Guid? userKey, CancellationToken ct);
}

// Friendlier API for package authors: load/save your own POCO (own table, file, external API...):
public interface IAdminSettingsStore<T> where T : class
{
    Task<T?> LoadAsync(CancellationToken ct);
    Task SaveAsync(T value, Guid? userKey, CancellationToken ct);
}
```

- Opt in per class: `builder.AddAdminSettings<T>(o => o.UseStore<TStore>())` or
  `[AdminSettings(..., Store = typeof(TStore))]` (the builder option wins). `TStore` implements either
  interface; a typed store is adapted to the JSON one internally.
- Stores are resolved from DI in a new service scope per call (`IServiceScopeFactory`), so scoped
  dependencies work. A store type that is not registered yet is registered as scoped.
- The default store is `DatabaseAdminSettingsStore`, registered as `IAdminSettingsStore`; replacing that
  registration replaces the default for every class without its own store.
- Caching and the cache refresher stay in `IAdminSettingsService`, around whatever store is used.
  A package whose data changes outside the Admin section calls `IAdminSettingsService.Invalidate(alias)`
  / `Invalidate<T>()`.
- Validation happens before the store's `SaveAsync`. When the store throws, nothing is cached or
  refreshed and the `PUT` returns a 500 problem (see below).

Default table `wwAdminSettings` (created by a package migration plan `Webwonders.Baseline.Admin`):

| Column | Type | Notes |
|---|---|---|
| Alias | nvarchar(255) | PK, the settings alias |
| Value | nvarchar(max) (TEXT on SQLite) | JSON of the settings object (camelCase property names) |
| UpdateDate | datetime | |
| UpdatedBy | uniqueidentifier, nullable | user key |

The migration also grants the section `Webwonders.Admin` to the `admin` user group (idempotent;
only the table is created when missing). Umbraco 17 has no server-side section registry: a user
group's allowed sections are plain aliases, so the section itself only exists in the client manifest.

Caching: the in-memory cache (`AdminSettingsCache`) holds the normalised JSON per alias, not objects.
On a cache miss the service loads the stored JSON, deserialises it once (logging values that cannot be
read and keeping their defaults), and caches the re-serialised result; each read then deserialises that
JSON into a new instance (copy-on-read, see above). It is cleared through an Umbraco distributed cache
refresher (`AdminSettingsCacheRefresher`), so load-balanced servers stay in sync.

## Management API (backoffice, authenticated)

Base: `/umbraco/webwonders-admin/api/v1`, Swagger document `webwonders-admin`.
The controllers use the Management API backoffice auth policy and are protected by the policy for
access to the `Webwonders.Admin` section (401 without a token, 403 without section access).
Auth works like the core Management API: the backoffice sends `Authorization: Bearer [redacted]`
with the HTTP-only `__Host-umbAccessToken` cookie (so call it through the backoffice's auth-aware
fetch/client with credentials, not a plain `fetch`).

### `GET /tree`
The whole tree in one call (it is small).
```json
[
  {
    "name": "SEO Toolkit", "icon": "icon-search", "key": "pkg:SEO Toolkit",
    "pages": [ { "alias": "seoToolkit.general", "name": "General", "icon": "icon-settings", "description": "..." } ]
  }
]
```
Packages are sorted by name, pages by SortOrder and then name.

### `GET /settings/{alias}`
```json
{
  "alias": "seoToolkit.general", "name": "General", "package": "SEO Toolkit", "description": "...",
  "groups": [
    { "name": "Titles", "properties": [
      { "alias": "siteName", "label": "Site name", "description": "...",
        "editorAlias": "Umbraco.TextBox", "editorUiAlias": "Umb.PropertyEditorUi.TextBox",
        "config": [ { "alias": "maxChars", "value": 60 } ],
        "mandatory": true, "validationRegex": null, "validationMessage": null }
    ] }
  ],
  "values": { "siteName": "My site", "enabled": true }
}
```
`validationMessage` is the message used when `validationRegex` fails (the attribute's
`ValidationMessage`, or "{Label} is not valid"); it is null when there is no regex.
`values` has a key for every property (the default when nothing has been stored), in the
editor value shape from the table above. Returns 404 for an unknown alias.

### `PUT /settings/{alias}`
Body: `{ "values": { "siteName": "...", ... } }`. The server converts each value to the CLR type,
validates (mandatory and regex), saves, and refreshes the cache.
- 200 with the same body as GET when it succeeds
- 400 with `{ "errors": { "siteName": ["Site name is required"] } }` when validation fails
  (a value that cannot be converted gives "{Label} has an invalid value")
- 404 for an unknown alias
- 500 with a problem details body (`{ "title": "Saving the settings failed", "detail": "<store error message>", "status": 500 }`)
  when the store throws
Properties missing from `values` keep their current value.

## Backoffice (client)

- Section `Webwonders.Admin` labelled "Admin" (pathname `admin`), with a section sidebar menu
  that holds the tree.
- Tree `Webwonders.Admin.Tree`: package folder nodes, then page nodes (entity type
  `webwonders-admin-settings`, unique = alias). It is built with the backoffice tree
  repository/data source abstractions and backed by `GET /tree`.
- Workspace for entity type `webwonders-admin-settings`: one view that fetches `GET /settings/{alias}`,
  renders each group as a `uui-box` and each property with `<umb-property>` inside an
  `umb-property-dataset`, and saves through `PUT` with a Save button (success and error notifications,
  server validation errors shown on the right property).
- A section dashboard for the root (when no page is selected) lists the registered packages/pages.
- Build: Vite library build into `src/wwwroot/App_Plugins/Webwonders-Admin/` with `umbraco-package.json`
  (a bundle), like the other Webwonders packages.

### Client implementation notes

These are client-side details; they do not change the server contract above.

- Extra entity types that exist only in the client: `webwonders-admin-root` (the hidden tree root) and
  `webwonders-admin-package` (a package folder node). A package node's `unique` is a URL-safe slug of
  the package `key` (`"pkg:SEO Toolkit"` becomes `"pkg-seo-toolkit"`), because the unique ends up in
  the backoffice URL. Clicking a package node opens a small read-only overview of its pages.
- The client calls the API with `fetch`, using the backoffice auth context's OpenAPI configuration:
  `credentials: 'include'` plus `Authorization: Bearer <token>` (with cookie auth in Umbraco 17 the
  token is `[redacted]` and the server reads the real token from the httpOnly cookie). On a 401 it asks
  the auth context to refresh the token once and retries. The server must therefore accept the normal
  backoffice cookie/bearer auth, as the core Management API controllers do.
- 400 responses: the client reads the top-level `errors` object, so both the plain
  `{ "errors": { ... } }` body above and an ASP.NET `ValidationProblemDetails` body work. Keys are
  property aliases (matched case-insensitively; a `values.` prefix is tolerated). Errors whose key is not
  a known property alias (for example `""`) are shown in a box above the form.
- Mandatory and `validationRegex` are also checked in the browser before saving, so the server check is the
  second line of defence. `umb-property` only enforces `mandatory` (Umbraco does not run `regEx` in the
  browser), so the workspace context tests `validationRegex` itself (with a JavaScript `RegExp`; a pattern JS
  cannot parse is left to the server) and adds a failure as a "server" validation message on the property, with
  `validationMessage`. Such messages, and the ones from a 400 response, clear when the value changes and are
  removed at the start of every save.
- Opening a settings page by URL (deep link or reload) expands its package folder in the tree.

## Tests and CI

- `tests/Webwonders.Baseline.Admin.Tests` (xunit): schema building, startup errors, value conversion,
  validation, the serializer, store resolution and the copy-on-read guarantee. No database and no running
  Umbraco: the tests build an `AdminSettingsRegistry` and an `AdminSettingsService` around in-memory stores,
  using the service's internal constructor that takes the "refresh other servers" action instead of
  Umbraco's `DistributedCache` (`InternalsVisibleTo` in the main csproj).
- `SkillSamplesTests` compiles every ```` ```csharp ```` block of `skills/webwonders-baseline-admin/SKILL.md`
  (with Roslyn, against the package and its Umbraco dependencies), so the agent skill cannot drift from the
  public API. Every block in the skill must therefore be a complete file. The skill is packed into the
  nupkg under `skills/`.
- `.github/workflows/build.yml` (push and pull requests to `main` and `release/**`): builds the client
  bundle, fails when the committed bundle in `src/wwwroot` differs from a fresh build (the Vite output,
  content-hashed file names included, is deterministic), then `dotnet build` and `dotnet test` in Release.
