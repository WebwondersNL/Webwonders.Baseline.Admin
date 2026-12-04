namespace Webwonders.Baseline.Admin.Attributes;

/// <summary>
/// The property editor used for a setting. <see cref="Auto"/> picks the editor from the CLR type.
/// </summary>
public enum AdminEditor
{
    Auto = 0,
    TextBox,
    TextArea,
    Toggle,
    Integer,
    Decimal,
    Dropdown,
    DateTime,
    MultipleTextString,
    ContentPicker,
    MediaPicker,
    ColorPicker,
}
