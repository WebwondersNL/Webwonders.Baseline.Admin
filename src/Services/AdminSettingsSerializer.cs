using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;
using Webwonders.Baseline.Admin.Models;

namespace Webwonders.Baseline.Admin.Services;

/// <summary>
/// Serialises settings objects to and from the stored JSON. Only <c>[AdminSetting]</c> properties are
/// written, with camelCase names. Properties missing from the JSON (or that cannot be read) keep the
/// class defaults.
/// </summary>
public static class AdminSettingsSerializer
{
    /// <summary>Options used for the stored JSON.</summary>
    public static readonly JsonSerializerOptions StorageOptions = CreateOptions();

    private static JsonSerializerOptions CreateOptions()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web)
        {
            WriteIndented = false,
        };
        options.Converters.Add(new JsonStringEnumConverter());
        options.MakeReadOnly(populateMissingResolver: true);
        return options;
    }

    public static string Serialize(AdminSettingsDescriptor descriptor, object value)
    {
        ArgumentNullException.ThrowIfNull(value);
        if (!descriptor.ClrType.IsInstanceOfType(value))
            throw new ArgumentException($"Value is not a '{descriptor.ClrType.FullName}'.", nameof(value));

        var json = new JsonObject();
        foreach (var property in descriptor.Properties)
            json[property.Alias] = JsonSerializer.SerializeToNode(property.Property.GetValue(value), property.PropertyType, StorageOptions);

        return json.ToJsonString(StorageOptions);
    }

    /// <summary>
    /// Creates a new instance with the class defaults and applies the stored values on top of it.
    /// </summary>
    public static object Deserialize(AdminSettingsDescriptor descriptor, string? json, ILogger? logger = null)
    {
        var instance = descriptor.CreateInstance();
        if (string.IsNullOrWhiteSpace(json))
            return instance;

        JsonObject? stored;
        try
        {
            stored = JsonNode.Parse(json) as JsonObject;
        }
        catch (JsonException ex)
        {
            logger?.LogWarning(ex, "Stored JSON of admin settings '{Alias}' is invalid; using the defaults.", descriptor.Alias);
            return instance;
        }

        if (stored is null)
            return instance;

        foreach (var property in descriptor.Properties)
        {
            if (!TryGetCaseInsensitive(stored, property.Alias, out var node))
                continue;

            try
            {
                var value = node?.Deserialize(property.PropertyType, StorageOptions);
                if (value is null && !property.AllowsNull)
                    value = AdminValueConverter.EmptyValue(property);
                property.Property.SetValue(instance, value);
            }
            catch (Exception ex) when (ex is JsonException or NotSupportedException or InvalidOperationException or ArgumentException)
            {
                logger?.LogWarning(ex,
                    "Stored value of '{Alias}.{Property}' cannot be read as {Type}; keeping the default.",
                    descriptor.Alias, property.Alias, property.PropertyType.Name);
            }
        }

        return instance;
    }

    /// <summary>Deep copy of a settings object (only the <c>[AdminSetting]</c> properties are copied).</summary>
    public static object Clone(AdminSettingsDescriptor descriptor, object value) =>
        Deserialize(descriptor, Serialize(descriptor, value));

    private static bool TryGetCaseInsensitive(JsonObject obj, string key, out JsonNode? node)
    {
        if (obj.TryGetPropertyValue(key, out node))
            return true;

        foreach (var (k, v) in obj)
        {
            if (string.Equals(k, key, StringComparison.OrdinalIgnoreCase))
            {
                node = v;
                return true;
            }
        }

        node = null;
        return false;
    }
}
