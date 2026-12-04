using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Webwonders.Baseline.Admin.Attributes;
using Webwonders.Baseline.Admin.Caching;
using Webwonders.Baseline.Admin.Models;
using Webwonders.Baseline.Admin.Services;
using Webwonders.Baseline.Admin.Stores;

namespace Webwonders.Baseline.Admin.Tests;

public enum Mode
{
    Off,
    On,
    Auto,
}

/// <summary>One property per editor type of the ARCHITECTURE table.</summary>
[AdminSettings("test.all", "All", Package = "Tests")]
public class AllSettings
{
    [AdminSetting(Label = "Site name", Group = "Titles", Mandatory = true)]
    public string SiteName { get; set; } = "default site";

    [AdminSetting]
    public bool Enabled { get; set; } = true;

    [AdminSetting(Editor = AdminEditor.TextArea)]
    public string Robots { get; set; } = "";

    [AdminSetting]
    public int MaxItems { get; set; } = 10;

    [AdminSetting]
    public long BigNumber { get; set; }

    [AdminSetting]
    public decimal Price { get; set; } = 1.5m;

    [AdminSetting]
    public double Ratio { get; set; }

    [AdminSetting]
    public Mode Mode { get; set; } = Mode.On;

    [AdminSetting]
    public DateTime PublishAt { get; set; }

    [AdminSetting]
    public DateTimeOffset? Expires { get; set; }

    [AdminSetting(Label = "Blocked paths")]
    public List<string> BlockedPaths { get; set; } = new() { "/a" };

    [AdminSetting]
    public string[] Tags { get; set; } = [];

    [AdminSetting(Editor = AdminEditor.ContentPicker)]
    public Guid? HomePage { get; set; }

    [AdminSetting(Editor = AdminEditor.MediaPicker)]
    public Guid Logo { get; set; }

    [AdminSetting(Editor = AdminEditor.ColorPicker)]
    public string Color { get; set; } = "#ffffff";

    [AdminSetting(Label = "Nickname")]
    public string? Nickname { get; set; }

    public string NotStored { get; set; } = "class default";
}

/// <summary>A subclass of a registered class (itself not registered).</summary>
public class DerivedAllSettings : AllSettings
{
    public string Extra { get; set; } = "";
}

[AdminSettings("test.order", "Order")]
public class OrderSettings
{
    [AdminSetting(Group = "B")]
    public string Third { get; set; } = "";

    [AdminSetting]
    public string Fourth { get; set; } = "";

    [AdminSetting(Group = "A", SortOrder = -1)]
    public string First { get; set; } = "";

    [AdminSetting(Group = "B", SortOrder = -1)]
    public string Second { get; set; } = "";

    [AdminSetting(SortOrder = 5)]
    public string Last { get; set; } = "";
}

[AdminSettings("test.validation", "Validation")]
public class ValidationSettings
{
    [AdminSetting(Label = "Code", ValidationRegex = "^[A-Z]{3}$", ValidationMessage = "Use three capitals")]
    public string Code { get; set; } = "ABC";

    [AdminSetting(Label = "Slug", ValidationRegex = "^[a-z-]+$")]
    public string Slug { get; set; } = "";

    [AdminSetting(Label = "Paths", ValidationRegex = "^/")]
    public List<string> Paths { get; set; } = new();

    [AdminSetting(Label = "Page", Editor = AdminEditor.ContentPicker, Mandatory = true)]
    public Guid Page { get; set; } = Guid.Parse("11111111-1111-1111-1111-111111111111");

    [AdminSetting(Label = "Items", Mandatory = true)]
    public List<string> Items { get; set; } = new() { "x" };
}

[AdminSettings("test.config", "Config")]
public class ConfigSettings
{
    [AdminSetting(Config = "{\"maxChars\":60}")]
    public string Title { get; set; } = "";

    [AdminSetting(Config = "{\"step\":\"0.01\",\"min\":0}")]
    public decimal Amount { get; set; }

    [AdminSetting(EditorUiAlias = "My.Custom.Editor")]
    public string Raw { get; set; } = "";
}

// ---- store fixtures ----

[AdminSettings("test.attrStore", "Attr store", Store = typeof(AttributeStore))]
public class AttributeStoreSettings
{
    [AdminSetting]
    public string Name { get; set; } = "default";
}

[AdminSettings("test.typedStore", "Typed store")]
public class TypedStoreSettings
{
    [AdminSetting]
    public string Name { get; set; } = "default";

    [AdminSetting]
    public List<string> Items { get; set; } = new();
}

/// <summary>In-memory JSON store; counts loads.</summary>
public class InMemoryStore : IAdminSettingsStore
{
    public Dictionary<string, string> Data { get; } = new(StringComparer.OrdinalIgnoreCase);
    public int Loads { get; private set; }
    public Exception? ThrowOnSave { get; set; }
    public Guid? LastUserKey { get; private set; }

    public Task<string?> LoadAsync(AdminSettingsDescriptor descriptor, CancellationToken cancellationToken)
    {
        Loads++;
        return Task.FromResult(Data.TryGetValue(descriptor.Alias, out var json) ? json : null);
    }

    public Task SaveAsync(AdminSettingsDescriptor descriptor, string json, Guid? userKey, CancellationToken cancellationToken)
    {
        if (ThrowOnSave is not null)
            throw ThrowOnSave;
        Data[descriptor.Alias] = json;
        LastUserKey = userKey;
        return Task.CompletedTask;
    }
}

public sealed class AttributeStore : InMemoryStore;

public sealed class BuilderStore : InMemoryStore;

public sealed class TypedStore : IAdminSettingsStore<TypedStoreSettings>
{
    public TypedStoreSettings? Value { get; set; }

    public Task<TypedStoreSettings?> LoadAsync(CancellationToken cancellationToken) => Task.FromResult(Value);

    public Task SaveAsync(TypedStoreSettings value, Guid? userKey, CancellationToken cancellationToken)
    {
        Value = value;
        return Task.CompletedTask;
    }
}

public sealed class NotAStore;

public abstract class AbstractStore : InMemoryStore;

/// <summary>Builds a registry and an <see cref="AdminSettingsService"/> around in-memory stores.</summary>
internal sealed class TestHost
{
    public AdminSettingsRegistry Registry { get; } = new();
    public InMemoryStore DefaultStore { get; } = new();
    public AttributeStore AttributeStore { get; } = new();
    public BuilderStore BuilderStore { get; } = new();
    public TypedStore TypedStore { get; } = new();
    public AdminSettingsCache Cache { get; } = new();
    public List<string> Refreshed { get; } = new();

    public TestHost Register<T>(Type? storeType = null)
    {
        Registry.Register(typeof(T), storeType);
        return this;
    }

    public AdminSettingsService CreateService()
    {
        var services = new ServiceCollection();
        services.AddSingleton<IAdminSettingsStore>(DefaultStore);
        services.AddSingleton(AttributeStore);
        services.AddSingleton(BuilderStore);
        services.AddSingleton(TypedStore);
        var provider = services.BuildServiceProvider();

        return new AdminSettingsService(
            Registry,
            Cache,
            alias => Refreshed.Add(alias),
            provider.GetRequiredService<IServiceScopeFactory>(),
            NullLogger<AdminSettingsService>.Instance);
    }

    public static AdminPropertyDescriptor Property<T>(string alias) =>
        AdminSchemaBuilder.Build(typeof(T)).Properties.Single(p => p.Alias == alias);
}
