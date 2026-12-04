using System.Reflection;
using System.Text.Json.Nodes;
using Webwonders.Baseline.Admin.Attributes;

namespace Webwonders.Baseline.Admin.Models;

/// <summary>
/// The kind of value conversion used for a property.
/// </summary>
public enum AdminValueKind
{
    String,
    Boolean,
    Integer,
    Decimal,
    Enum,
    DateTime,
    StringList,
    ContentKey,
    MediaKey,
    /// <summary>Raw override editor: the value is passed as raw JSON.</summary>
    Raw,
}

/// <summary>
/// The schema of one setting property.
/// </summary>
public sealed class AdminPropertyDescriptor
{
    internal AdminPropertyDescriptor(
        PropertyInfo property,
        string alias,
        string label,
        string? description,
        string group,
        int sortOrder,
        bool mandatory,
        string? validationRegex,
        string? validationMessage,
        AdminEditor editor,
        AdminValueKind valueKind,
        string editorAlias,
        string editorUiAlias,
        JsonObject config,
        bool allowsNull)
    {
        Property = property;
        Alias = alias;
        Label = label;
        Description = description;
        Group = group;
        SortOrder = sortOrder;
        Mandatory = mandatory;
        ValidationRegex = validationRegex;
        ValidationMessage = validationMessage;
        Editor = editor;
        ValueKind = valueKind;
        EditorAlias = editorAlias;
        EditorUiAlias = editorUiAlias;
        Config = config;
        AllowsNull = allowsNull;
        UnderlyingType = Nullable.GetUnderlyingType(property.PropertyType) ?? property.PropertyType;
    }

    public PropertyInfo Property { get; }

    /// <summary>camelCase alias, also the key in the stored JSON and the API values.</summary>
    public string Alias { get; }
    public string Label { get; }
    public string? Description { get; }
    public string Group { get; }
    public int SortOrder { get; }
    public bool Mandatory { get; }
    public string? ValidationRegex { get; }
    public string? ValidationMessage { get; }

    /// <summary>The resolved editor (<see cref="AdminEditor.Auto"/> only for raw overrides).</summary>
    public AdminEditor Editor { get; }
    public AdminValueKind ValueKind { get; }
    public string EditorAlias { get; }
    public string EditorUiAlias { get; }

    /// <summary>The data type configuration (defaults merged with the attribute's Config).</summary>
    public JsonObject Config { get; }

    /// <summary>True when the property can hold null (nullable value type or nullable reference).</summary>
    public bool AllowsNull { get; }

    /// <summary>The property type with <see cref="Nullable{T}"/> unwrapped.</summary>
    public Type UnderlyingType { get; }

    public Type PropertyType => Property.PropertyType;
}
