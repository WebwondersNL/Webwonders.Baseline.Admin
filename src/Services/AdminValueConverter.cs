using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Webwonders.Baseline.Admin.Models;

namespace Webwonders.Baseline.Admin.Services;

/// <summary>
/// Converts between CLR property values and the property editor value shapes used by the backoffice.
/// Reading editor values is tolerant (e.g. a dropdown accepts a string or a one-item array).
/// </summary>
public static class AdminValueConverter
{
    private static readonly string[] DateTimeFormats =
    [
        Constants.DateTimeFormat,
        "yyyy-MM-dd HH:mm",
        "yyyy-MM-ddTHH:mm:ss",
        "yyyy-MM-ddTHH:mm",
        "yyyy-MM-ddTHH:mm:ss.FFFFFFF",
        "yyyy-MM-dd",
    ];

    internal static readonly JsonSerializerOptions RawJsonOptions = new(JsonSerializerDefaults.Web);

    /// <summary>Converts a CLR value to the editor value shape.</summary>
    public static JsonNode? ToEditorValue(AdminPropertyDescriptor property, object? value)
    {
        switch (property.ValueKind)
        {
            case AdminValueKind.String:
                return value is null ? (property.AllowsNull ? null : JsonValue.Create(string.Empty)) : JsonValue.Create((string)value);

            case AdminValueKind.Boolean:
                return value is null ? (property.AllowsNull ? null : JsonValue.Create(false)) : JsonValue.Create((bool)value);

            case AdminValueKind.Integer:
                return value is null ? null : JsonValue.Create(Convert.ToInt64(value, CultureInfo.InvariantCulture));

            case AdminValueKind.Decimal:
                return value is null ? null : JsonValue.Create(ToDecimalOrNull(value));

            case AdminValueKind.Enum:
                if (value is null) return new JsonArray();
                return new JsonArray(JsonValue.Create(Enum.GetName(property.UnderlyingType, value) ?? value.ToString()));

            case AdminValueKind.DateTime:
                return value switch
                {
                    DateTime dt when dt != default => JsonValue.Create(dt.ToString(Constants.DateTimeFormat, CultureInfo.InvariantCulture)),
                    DateTimeOffset dto when dto != default => JsonValue.Create(dto.ToString(Constants.DateTimeFormat, CultureInfo.InvariantCulture)),
                    _ => null,
                };

            case AdminValueKind.StringList:
                var array = new JsonArray();
                if (value is IEnumerable<string?> items)
                {
                    foreach (var item in items)
                        if (item is not null) array.Add(JsonValue.Create(item));
                }

                return array;

            case AdminValueKind.ContentKey:
                return value is Guid contentKey && contentKey != Guid.Empty ? JsonValue.Create(contentKey.ToString("D")) : null;

            case AdminValueKind.MediaKey:
                if (value is Guid mediaKey && mediaKey != Guid.Empty)
                {
                    // The entry key only identifies the picked item in the editor; derive it from the media key
                    // so it is stable between loads.
                    return new JsonArray(new JsonObject
                    {
                        ["key"] = mediaKey.ToString("D"),
                        ["mediaKey"] = mediaKey.ToString("D"),
                    });
                }

                return new JsonArray();

            case AdminValueKind.Raw:
                if (value is null) return null;
                if (value is string s)
                {
                    var trimmed = s.TrimStart();
                    if (trimmed.StartsWith('{') || trimmed.StartsWith('['))
                    {
                        try
                        {
                            return JsonNode.Parse(s);
                        }
                        catch (JsonException)
                        {
                            // Not JSON after all: return the string as is.
                        }
                    }

                    return JsonValue.Create(s);
                }

                return JsonSerializer.SerializeToNode(value, property.PropertyType, RawJsonOptions);

            default:
                throw new ArgumentOutOfRangeException(nameof(property), property.ValueKind, "Unknown value kind.");
        }
    }

    /// <summary>
    /// Converts an editor value to a CLR value for the property. Returns false when the value cannot be
    /// converted; <paramref name="value"/> then holds the property type's empty value.
    /// </summary>
    public static bool TryFromEditorValue(AdminPropertyDescriptor property, JsonNode? node, out object? value)
    {
        try
        {
            if (TryConvert(property, node, out value))
            {
                value ??= EmptyValue(property);
                return true;
            }
        }
        catch (Exception ex) when (ex is FormatException or OverflowException or InvalidCastException or JsonException or InvalidOperationException or ArgumentException or NotSupportedException)
        {
            // fall through
        }

        value = EmptyValue(property);
        return false;
    }

    /// <summary>
    /// Validates a CLR value (mandatory and regex). Returns the error messages, empty when valid.
    /// </summary>
    public static IReadOnlyList<string> Validate(AdminPropertyDescriptor property, object? value)
    {
        var errors = new List<string>();

        if (property.Mandatory && IsEmpty(property, value))
            errors.Add($"{property.Label} is required");

        if (property.ValidationRegex is not null)
        {
            var regex = new Regex(property.ValidationRegex, RegexOptions.None, TimeSpan.FromSeconds(1));
            IEnumerable<string> toCheck = value switch
            {
                string s when s.Length > 0 => [s],
                IEnumerable<string?> list => list.Where(x => !string.IsNullOrEmpty(x)).Select(x => x!),
                _ => [],
            };

            if (toCheck.Any(s => !regex.IsMatch(s)))
                errors.Add(RegexMessage(property));
        }

        return errors;
    }

    /// <summary>The message used when the regex fails (also sent to the client).</summary>
    internal static string RegexMessage(AdminPropertyDescriptor property) =>
        property.ValidationMessage ?? $"{property.Label} is not valid";

    private static bool IsEmpty(AdminPropertyDescriptor property, object? value) => value switch
    {
        null => true,
        string s => string.IsNullOrWhiteSpace(s),
        Guid g => g == Guid.Empty,
        DateTime dt => dt == default,
        DateTimeOffset dto => dto == default,
        IEnumerable<string?> list => !list.Any(x => !string.IsNullOrWhiteSpace(x)),
        _ when property.ValueKind == AdminValueKind.Raw && value is JsonNode n => n is JsonArray { Count: 0 },
        _ => false,
    };

    /// <summary>The value used when the editor value is empty.</summary>
    internal static object? EmptyValue(AdminPropertyDescriptor property)
    {
        if (property.AllowsNull) return null;
        var type = property.PropertyType;
        if (type == typeof(string)) return string.Empty;
        if (property.ValueKind == AdminValueKind.StringList) return CreateStringList(type, []);
        return type.IsValueType ? Activator.CreateInstance(type) : null;
    }

    private static bool TryConvert(AdminPropertyDescriptor property, JsonNode? node, out object? value)
    {
        value = null;
        var target = property.UnderlyingType;

        switch (property.ValueKind)
        {
            case AdminValueKind.String:
            {
                value = ScalarString(node, "value");
                return true;
            }

            case AdminValueKind.Boolean:
            {
                var s = ScalarString(node, "value");
                if (string.IsNullOrWhiteSpace(s)) return true;
                switch (s.Trim().ToLowerInvariant())
                {
                    case "true" or "1" or "on" or "yes": value = true; return true;
                    case "false" or "0" or "off" or "no": value = false; return true;
                    default: return false;
                }
            }

            case AdminValueKind.Integer:
            {
                var s = ScalarString(node, "value");
                if (string.IsNullOrWhiteSpace(s)) return true;
                if (!decimal.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var d) || d != decimal.Truncate(d))
                    return false;
                value = Convert.ChangeType(d, target, CultureInfo.InvariantCulture);
                return true;
            }

            case AdminValueKind.Decimal:
            {
                var s = ScalarString(node, "value");
                if (string.IsNullOrWhiteSpace(s)) return true;
                if (target == typeof(double) || target == typeof(float))
                {
                    if (!double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var dbl)) return false;
                    value = Convert.ChangeType(dbl, target, CultureInfo.InvariantCulture);
                    return true;
                }

                if (!decimal.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var dec)) return false;
                value = Convert.ChangeType(dec, target, CultureInfo.InvariantCulture);
                return true;
            }

            case AdminValueKind.Enum:
            {
                var s = ScalarString(node, "value");
                if (string.IsNullOrWhiteSpace(s)) return true;
                s = s.Trim();
                if (long.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out var number))
                {
                    var numeric = Enum.ToObject(target, number);
                    if (!Enum.IsDefined(target, numeric)) return false;
                    value = numeric;
                    return true;
                }

                if (!Enum.TryParse(target, s, ignoreCase: true, out var parsed) || !Enum.IsDefined(target, parsed!))
                    return false;
                value = parsed;
                return true;
            }

            case AdminValueKind.DateTime:
            {
                var s = ScalarString(node, "value");
                if (string.IsNullOrWhiteSpace(s)) return true;
                s = s.Trim();
                if (target == typeof(DateTimeOffset))
                {
                    if (!DateTimeOffset.TryParseExact(s, DateTimeFormats, CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out var dto)
                        && !DateTimeOffset.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out dto))
                        return false;
                    value = dto;
                    return true;
                }

                if (!DateTime.TryParseExact(s, DateTimeFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt)
                    && !DateTime.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.None, out dt))
                    return false;
                value = dt;
                return true;
            }

            case AdminValueKind.StringList:
            {
                var items = new List<string>();
                switch (node)
                {
                    case null:
                        break;
                    case JsonArray array:
                        foreach (var item in array)
                        {
                            var s = ScalarString(item, "value");
                            if (s is not null) items.Add(s);
                        }

                        break;
                    default:
                        var single = ScalarString(node, "value");
                        if (!string.IsNullOrEmpty(single))
                            items.AddRange(single.Split('\n').Select(x => x.TrimEnd('\r')).Where(x => x.Length > 0));
                        break;
                }

                value = CreateStringList(property.PropertyType, items);
                return true;
            }

            case AdminValueKind.ContentKey:
            {
                var s = ScalarString(node, "unique", "key", "id", "value");
                if (string.IsNullOrWhiteSpace(s)) return true;
                if (!TryParseKey(s, out var key)) return false;
                value = key == Guid.Empty && property.AllowsNull ? null : key;
                return true;
            }

            case AdminValueKind.MediaKey:
            {
                var s = ScalarString(node, "mediaKey", "unique", "value");
                if (string.IsNullOrWhiteSpace(s)) return true;
                if (!TryParseKey(s, out var key)) return false;
                value = key == Guid.Empty && property.AllowsNull ? null : key;
                return true;
            }

            case AdminValueKind.Raw:
            {
                if (node is null) return true;
                var type = property.PropertyType;
                if (type == typeof(string))
                {
                    value = node is JsonValue jv && jv.TryGetValue<string>(out var str) ? str : node.ToJsonString();
                    return true;
                }

                if (type == typeof(JsonNode) || type == typeof(object)) { value = node.DeepClone(); return true; }
                if (type == typeof(JsonObject)) { value = node as JsonObject; return node is JsonObject; }
                if (type == typeof(JsonArray)) { value = node as JsonArray; return node is JsonArray; }
                if (type == typeof(JsonElement)) { value = JsonSerializer.Deserialize<JsonElement>(node.ToJsonString()); return true; }

                // Primitive targets: accept strings and one-item arrays.
                if (target.IsPrimitive || target == typeof(decimal) || target.IsEnum || target == typeof(Guid))
                {
                    var s = ScalarString(node, "value");
                    if (string.IsNullOrWhiteSpace(s)) return true;
                    if (target.IsEnum)
                    {
                        if (!Enum.TryParse(target, s, true, out var e)) return false;
                        value = e;
                        return true;
                    }

                    value = target == typeof(Guid) ? Guid.Parse(s) : Convert.ChangeType(s, target, CultureInfo.InvariantCulture);
                    return true;
                }

                value = node.Deserialize(type, RawJsonOptions);
                return true;
            }

            default:
                return false;
        }
    }

    /// <summary>
    /// Reads a scalar from a value, a one-item array, or an object (first of the given keys).
    /// </summary>
    private static string? ScalarString(JsonNode? node, params string[] objectKeys)
    {
        switch (node)
        {
            case null:
                return null;
            case JsonArray array:
                return array.Count == 0 ? null : ScalarString(array[0], objectKeys);
            case JsonObject obj:
                foreach (var key in objectKeys)
                {
                    if (obj.TryGetPropertyValue(key, out var inner) && inner is not null)
                        return ScalarString(inner, objectKeys);
                }

                return null;
            case JsonValue value:
                var element = value.GetValueKind();
                return element switch
                {
                    JsonValueKind.String => value.GetValue<string>(),
                    JsonValueKind.True => "true",
                    JsonValueKind.False => "false",
                    JsonValueKind.Null or JsonValueKind.Undefined => null,
                    _ => value.ToJsonString(),
                };
            default:
                return null;
        }
    }

    private static bool TryParseKey(string s, out Guid key)
    {
        s = s.Trim();
        if (Guid.TryParse(s, out key)) return true;

        // Accept UDIs, e.g. umb://document/4fb8b7b1c4a14b5a9b5c6c3b7f9a0e21
        if (s.StartsWith("umb://", StringComparison.OrdinalIgnoreCase))
        {
            var last = s[(s.LastIndexOf('/') + 1)..];
            return Guid.TryParseExact(last, "N", out key) || Guid.TryParse(last, out key);
        }

        return false;
    }

    private static object CreateStringList(Type type, List<string> items)
    {
        if (type == typeof(string[])) return items.ToArray();
        return items;
    }

    private static decimal? ToDecimalOrNull(object value)
    {
        try
        {
            return Convert.ToDecimal(value, CultureInfo.InvariantCulture);
        }
        catch (OverflowException)
        {
            return null;
        }
    }
}
