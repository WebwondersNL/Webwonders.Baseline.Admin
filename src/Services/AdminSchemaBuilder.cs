using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Webwonders.Baseline.Admin.Attributes;
using Webwonders.Baseline.Admin.Models;

namespace Webwonders.Baseline.Admin.Services;

/// <summary>
/// Builds <see cref="AdminSettingsDescriptor"/>s from attributed settings classes.
/// </summary>
public static class AdminSchemaBuilder
{
    private sealed record EditorInfo(AdminValueKind Kind, string EditorAlias, string EditorUiAlias);

    private static readonly Dictionary<AdminEditor, (string EditorAlias, string EditorUiAlias)> Editors = new()
    {
        [AdminEditor.TextBox] = ("Umbraco.TextBox", "Umb.PropertyEditorUi.TextBox"),
        [AdminEditor.TextArea] = ("Umbraco.TextArea", "Umb.PropertyEditorUi.TextArea"),
        [AdminEditor.Toggle] = ("Umbraco.TrueFalse", "Umb.PropertyEditorUi.Toggle"),
        [AdminEditor.Integer] = ("Umbraco.Integer", "Umb.PropertyEditorUi.Integer"),
        [AdminEditor.Decimal] = ("Umbraco.Decimal", "Umb.PropertyEditorUi.Decimal"),
        [AdminEditor.Dropdown] = ("Umbraco.DropDown.Flexible", "Umb.PropertyEditorUi.Dropdown"),
        [AdminEditor.DateTime] = ("Umbraco.DateTime", "Umb.PropertyEditorUi.DatePicker"),
        [AdminEditor.MultipleTextString] = ("Umbraco.MultipleTextstring", "Umb.PropertyEditorUi.MultipleTextString"),
        [AdminEditor.ContentPicker] = ("Umbraco.ContentPicker", "Umb.PropertyEditorUi.DocumentPicker"),
        [AdminEditor.MediaPicker] = ("Umbraco.MediaPicker3", "Umb.PropertyEditorUi.MediaPicker"),
        [AdminEditor.ColorPicker] = ("Umbraco.ColorPicker.EyeDropper", "Umb.PropertyEditorUi.EyeDropper"),
    };

    /// <summary>
    /// Builds the descriptor for a settings class. Throws <see cref="InvalidOperationException"/>
    /// with a clear message when the class or one of its properties is not supported.
    /// </summary>
    public static AdminSettingsDescriptor Build(Type type)
    {
        ArgumentNullException.ThrowIfNull(type);

        var attr = type.GetCustomAttribute<AdminSettingsAttribute>(inherit: false)
            ?? throw new InvalidOperationException(
                $"Admin settings class '{type.FullName}' has no [AdminSettings] attribute.");

        if (string.IsNullOrWhiteSpace(attr.Alias))
            throw new InvalidOperationException($"Admin settings class '{type.FullName}' has an empty alias.");
        if (attr.Alias.Length > 255)
            throw new InvalidOperationException(
                $"Admin settings alias '{attr.Alias}' ({type.FullName}) is longer than 255 characters.");
        if (type.IsAbstract || type.IsGenericTypeDefinition || type.GetConstructor(Type.EmptyTypes) is null)
            throw new InvalidOperationException(
                $"Admin settings class '{type.FullName}' must be a non-abstract class with a public parameterless constructor.");

        var nullability = new NullabilityInfoContext();
        var built = new List<(AdminPropertyDescriptor Descriptor, int Order)>();
        var aliases = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        var index = 0;
        foreach (var property in GetPropertiesInDeclarationOrder(type))
        {
            var settingAttr = property.GetCustomAttribute<AdminSettingAttribute>(inherit: true);
            if (settingAttr is null)
                continue;

            if (!property.CanRead || !property.CanWrite || property.GetIndexParameters().Length > 0
                || property.GetSetMethod() is null || property.GetGetMethod() is null)
                throw new InvalidOperationException(
                    $"[AdminSetting] property '{type.FullName}.{property.Name}' must have a public getter and setter.");

            var descriptor = BuildProperty(type, property, settingAttr, nullability);
            if (!aliases.Add(descriptor.Alias))
                throw new InvalidOperationException(
                    $"Admin settings class '{type.FullName}' has more than one property with alias '{descriptor.Alias}'.");

            built.Add((descriptor, index++));
        }

        var properties = built
            .OrderBy(x => x.Descriptor.SortOrder)
            .ThenBy(x => x.Order)
            .Select(x => x.Descriptor)
            .ToList();

        return new AdminSettingsDescriptor(
            type,
            attr.Alias,
            string.IsNullOrWhiteSpace(attr.Name) ? attr.Alias : attr.Name,
            string.IsNullOrWhiteSpace(attr.Package) ? Constants.DefaultPackageName : attr.Package!,
            string.IsNullOrWhiteSpace(attr.PackageIcon) ? null : attr.PackageIcon,
            string.IsNullOrWhiteSpace(attr.Icon) ? Constants.DefaultPageIcon : attr.Icon!,
            attr.SortOrder,
            attr.Description,
            attr.Store,
            properties);
    }

    /// <summary>Base class properties first, then each class in source declaration order.</summary>
    private static IEnumerable<PropertyInfo> GetPropertiesInDeclarationOrder(Type type)
    {
        var hierarchy = new List<Type>();
        for (var t = type; t is not null && t != typeof(object); t = t.BaseType)
            hierarchy.Insert(0, t);

        var seen = new HashSet<string>();
        var result = new List<PropertyInfo>();
        // Walk from most derived to base so overrides/`new` members win, then reverse the groups.
        var perType = new List<List<PropertyInfo>>();
        for (var i = hierarchy.Count - 1; i >= 0; i--)
        {
            var declared = hierarchy[i]
                .GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                .Where(p => seen.Add(p.Name))
                .OrderBy(p => p.MetadataToken)
                .ToList();
            perType.Insert(0, declared);
        }

        foreach (var list in perType)
            result.AddRange(list);
        return result;
    }

    private static AdminPropertyDescriptor BuildProperty(
        Type owner, PropertyInfo property, AdminSettingAttribute attr, NullabilityInfoContext nullability)
    {
        var where = $"'{owner.FullName}.{property.Name}'";
        var propertyType = property.PropertyType;
        var underlying = Nullable.GetUnderlyingType(propertyType) ?? propertyType;
        var allowsNull = Nullable.GetUnderlyingType(propertyType) is not null
            || (!propertyType.IsValueType && nullability.Create(property).WriteState == NullabilityState.Nullable);

        EditorInfo info;
        AdminEditor resolvedEditor;
        var hasRawOverride = !string.IsNullOrWhiteSpace(attr.EditorAlias) || !string.IsNullOrWhiteSpace(attr.EditorUiAlias);

        if (hasRawOverride && attr.Editor == AdminEditor.Auto)
        {
            var editorAlias = attr.EditorAlias;
            var uiAlias = attr.EditorUiAlias;
            if (string.IsNullOrWhiteSpace(uiAlias))
            {
                // Only a schema alias given: accept it when it is one of the known editors.
                var known = Editors.FirstOrDefault(e => string.Equals(e.Value.EditorAlias, editorAlias, StringComparison.OrdinalIgnoreCase));
                if (known.Key == AdminEditor.Auto)
                    throw new InvalidOperationException(
                        $"[AdminSetting] property {where} sets EditorAlias '{editorAlias}' without EditorUiAlias. Set EditorUiAlias as well.");
                uiAlias = known.Value.EditorUiAlias;
            }

            info = new EditorInfo(AdminValueKind.Raw, string.IsNullOrWhiteSpace(editorAlias) ? "Umbraco.Plain.Json" : editorAlias!, uiAlias!);
            resolvedEditor = AdminEditor.Auto;
        }
        else
        {
            resolvedEditor = attr.Editor == AdminEditor.Auto ? ResolveAutoEditor(underlying, where) : attr.Editor;
            var kind = ResolveValueKind(resolvedEditor, propertyType, underlying, where);
            var aliases = Editors[resolvedEditor];
            info = new EditorInfo(
                kind,
                string.IsNullOrWhiteSpace(attr.EditorAlias) ? aliases.EditorAlias : attr.EditorAlias!,
                string.IsNullOrWhiteSpace(attr.EditorUiAlias) ? aliases.EditorUiAlias : attr.EditorUiAlias!);
        }

        var config = DefaultConfig(resolvedEditor, info.Kind, underlying);
        if (!string.IsNullOrWhiteSpace(attr.Config))
        {
            JsonNode? parsed;
            try
            {
                parsed = JsonNode.Parse(attr.Config!);
            }
            catch (JsonException ex)
            {
                throw new InvalidOperationException($"[AdminSetting] property {where} has invalid Config JSON: {ex.Message}", ex);
            }

            if (parsed is not JsonObject configObject)
                throw new InvalidOperationException($"[AdminSetting] property {where} Config must be a JSON object.");

            foreach (var (key, value) in configObject.ToList())
            {
                configObject.Remove(key);
                config[key] = value;
            }
        }

        if (!string.IsNullOrWhiteSpace(attr.ValidationRegex))
        {
            try
            {
                _ = new Regex(attr.ValidationRegex!);
            }
            catch (ArgumentException ex)
            {
                throw new InvalidOperationException($"[AdminSetting] property {where} has an invalid ValidationRegex: {ex.Message}", ex);
            }
        }

        return new AdminPropertyDescriptor(
            property,
            JsonNamingPolicy.CamelCase.ConvertName(property.Name),
            string.IsNullOrWhiteSpace(attr.Label) ? property.Name : attr.Label!,
            attr.Description,
            string.IsNullOrWhiteSpace(attr.Group) ? Constants.DefaultGroupName : attr.Group!,
            attr.SortOrder,
            attr.Mandatory,
            string.IsNullOrWhiteSpace(attr.ValidationRegex) ? null : attr.ValidationRegex,
            attr.ValidationMessage,
            resolvedEditor,
            info.Kind,
            info.EditorAlias,
            info.EditorUiAlias,
            config,
            allowsNull);
    }

    private static AdminEditor ResolveAutoEditor(Type underlying, string where)
    {
        if (underlying == typeof(string)) return AdminEditor.TextBox;
        if (underlying == typeof(bool)) return AdminEditor.Toggle;
        if (IsIntegerType(underlying)) return AdminEditor.Integer;
        if (IsDecimalType(underlying)) return AdminEditor.Decimal;
        if (underlying.IsEnum) return AdminEditor.Dropdown;
        if (underlying == typeof(DateTime) || underlying == typeof(DateTimeOffset)) return AdminEditor.DateTime;
        if (IsStringList(underlying)) return AdminEditor.MultipleTextString;
        if (underlying == typeof(Guid))
            throw new InvalidOperationException(
                $"[AdminSetting] property {where} is a Guid: set Editor = AdminEditor.ContentPicker or AdminEditor.MediaPicker.");

        throw new InvalidOperationException(
            $"[AdminSetting] property {where} has unsupported type '{underlying.Name}'. Supported: string, bool, int, long, decimal, double, float, enum, DateTime, DateTimeOffset, List<string>/string[] and Guid (with a picker editor), or use EditorUiAlias for a raw editor.");
    }

    private static AdminValueKind ResolveValueKind(AdminEditor editor, Type propertyType, Type underlying, string where)
    {
        var (kind, allowed) = editor switch
        {
            AdminEditor.TextBox or AdminEditor.TextArea or AdminEditor.ColorPicker => (AdminValueKind.String, underlying == typeof(string)),
            AdminEditor.Toggle => (AdminValueKind.Boolean, underlying == typeof(bool)),
            AdminEditor.Integer => (AdminValueKind.Integer, IsIntegerType(underlying)),
            AdminEditor.Decimal => (AdminValueKind.Decimal, IsDecimalType(underlying) || IsIntegerType(underlying)),
            AdminEditor.Dropdown => (AdminValueKind.Enum, underlying.IsEnum),
            AdminEditor.DateTime => (AdminValueKind.DateTime, underlying == typeof(DateTime) || underlying == typeof(DateTimeOffset)),
            AdminEditor.MultipleTextString => (AdminValueKind.StringList, IsStringList(underlying)),
            AdminEditor.ContentPicker => (AdminValueKind.ContentKey, underlying == typeof(Guid)),
            AdminEditor.MediaPicker => (AdminValueKind.MediaKey, underlying == typeof(Guid)),
            _ => throw new InvalidOperationException($"[AdminSetting] property {where} has an unknown editor '{editor}'."),
        };

        if (!allowed)
            throw new InvalidOperationException(
                $"[AdminSetting] property {where} of type '{propertyType.Name}' cannot use Editor = AdminEditor.{editor}.");

        return kind;
    }

    private static JsonObject DefaultConfig(AdminEditor editor, AdminValueKind kind, Type underlying)
    {
        var config = new JsonObject();
        switch (editor)
        {
            case AdminEditor.Dropdown when underlying.IsEnum:
                config["multiple"] = false;
                config["items"] = new JsonArray(Enum.GetNames(underlying).Select(n => (JsonNode)JsonValue.Create(n)!).ToArray());
                break;
            case AdminEditor.DateTime:
                config["format"] = "YYYY-MM-DD HH:mm:ss";
                break;
            case AdminEditor.MediaPicker:
                config["multiple"] = false;
                config["validationLimit"] = new JsonObject { ["min"] = 0, ["max"] = 1 };
                break;
            case AdminEditor.ColorPicker:
                config["showAlpha"] = false;
                config["showPalette"] = false;
                break;
            case AdminEditor.Integer when kind == AdminValueKind.Integer:
                config["step"] = 1;
                break;
            case AdminEditor.Decimal:
                // Without a step the number input falls back to step 1 and the browser rejects
                // fractions ("The two nearest valid values are 0 and 1"). Same default as Umbraco.Decimal.
                config["step"] = "0.000001";
                break;
        }

        return config;
    }

    internal static bool IsIntegerType(Type t) =>
        t == typeof(int) || t == typeof(long) || t == typeof(short) || t == typeof(byte)
        || t == typeof(uint) || t == typeof(ulong) || t == typeof(ushort) || t == typeof(sbyte);

    internal static bool IsDecimalType(Type t) => t == typeof(decimal) || t == typeof(double) || t == typeof(float);

    internal static bool IsStringList(Type t)
    {
        if (t == typeof(string[])) return true;
        if (!t.IsGenericType) return false;
        var def = t.GetGenericTypeDefinition();
        return t.GetGenericArguments()[0] == typeof(string)
               && (def == typeof(List<>) || def == typeof(IList<>) || def == typeof(ICollection<>)
                   || def == typeof(IEnumerable<>) || def == typeof(IReadOnlyList<>) || def == typeof(IReadOnlyCollection<>));
    }
}
