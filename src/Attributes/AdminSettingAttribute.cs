namespace Webwonders.Baseline.Admin.Attributes;

/// <summary>
/// Marks a property of an <see cref="AdminSettingsAttribute"/> class as an editable, stored setting.
/// Properties without this attribute are not shown and not stored.
/// </summary>
[AttributeUsage(AttributeTargets.Property, AllowMultiple = false, Inherited = true)]
public sealed class AdminSettingAttribute : Attribute
{
    /// <summary>Label shown in the backoffice. Defaults to the property name.</summary>
    public string? Label { get; set; }

    public string? Description { get; set; }

    /// <summary>Box the property is shown in. Properties without a group go in "General".</summary>
    public string? Group { get; set; }

    /// <summary>Sort order of the property. Declaration order is used for equal values.</summary>
    public int SortOrder { get; set; }

    public bool Mandatory { get; set; }

    /// <summary>Regular expression the value must match (string values only).</summary>
    public string? ValidationRegex { get; set; }

    /// <summary>Message shown when <see cref="ValidationRegex"/> does not match.</summary>
    public string? ValidationMessage { get; set; }

    /// <summary>The editor. <see cref="AdminEditor.Auto"/> picks it from the CLR type.</summary>
    public AdminEditor Editor { get; set; } = AdminEditor.Auto;

    /// <summary>
    /// Raw override of the property editor UI alias (e.g. a third-party editor). The value is
    /// then passed as raw JSON and bound to the property when its type allows it.
    /// </summary>
    public string? EditorUiAlias { get; set; }

    /// <summary>Raw override of the property editor schema alias.</summary>
    public string? EditorAlias { get; set; }

    /// <summary>JSON object with the editor's data type configuration, e.g. <c>{"maxChars":60}</c>.</summary>
    public string? Config { get; set; }
}
