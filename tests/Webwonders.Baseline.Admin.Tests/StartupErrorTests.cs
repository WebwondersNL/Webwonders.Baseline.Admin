using Webwonders.Baseline.Admin.Attributes;
using Webwonders.Baseline.Admin.Services;

namespace Webwonders.Baseline.Admin.Tests;

public class StartupErrorTests
{
    [AdminSettings("test.all", "Clash")]
    public class DuplicateAliasSettings
    {
        [AdminSetting] public string Name { get; set; } = "";
    }

    [AdminSettings("TEST.ALL", "Clash upper")]
    public class DuplicateAliasOtherCaseSettings
    {
        [AdminSetting] public string Name { get; set; } = "";
    }

    [AdminSettings("err.unsupported", "x")]
    public class UnsupportedTypeSettings
    {
        [AdminSetting] public Uri? Link { get; set; }
    }

    [AdminSettings("err.guid", "x")]
    public class GuidWithoutPickerSettings
    {
        [AdminSetting] public Guid Page { get; set; }
    }

    [AdminSettings("err.regex", "x")]
    public class BadRegexSettings
    {
        [AdminSetting(ValidationRegex = "([a-z")] public string Code { get; set; } = "";
    }

    [AdminSettings("err.config", "x")]
    public class BadConfigJsonSettings
    {
        [AdminSetting(Config = "{maxChars: }")] public string Title { get; set; } = "";
    }

    [AdminSettings("err.configArray", "x")]
    public class ConfigNotObjectSettings
    {
        [AdminSetting(Config = "[1,2]")] public string Title { get; set; } = "";
    }

    [AdminSettings("err.editor", "x")]
    public class WrongEditorSettings
    {
        [AdminSetting(Editor = AdminEditor.Toggle)] public int Count { get; set; }
    }

    [AdminSettings("err.editorAlias", "x")]
    public class UnknownEditorAliasSettings
    {
        [AdminSetting(EditorAlias = "Some.Unknown")] public string Value { get; set; } = "";
    }

    [AdminSettings("err.readonly", "x")]
    public class ReadOnlyPropertySettings
    {
        [AdminSetting] public string Value { get; } = "";
    }

    [AdminSettings("err.attrStore", "x", Store = typeof(NotAStore))]
    public class InvalidAttributeStoreSettings
    {
        [AdminSetting] public string Value { get; set; } = "";
    }

    [AdminSettings("err.typedStoreOtherClass", "x")]
    public class OtherClassSettings
    {
        [AdminSetting] public string Value { get; set; } = "";
    }

    public class NoAttributeSettings
    {
        [AdminSetting] public string Value { get; set; } = "";
    }

    private static InvalidOperationException Fails(Type type, Type? store = null) =>
        Assert.Throws<InvalidOperationException>(() => new AdminSettingsRegistry().Register(type, store));

    [Fact]
    public void Duplicate_alias()
    {
        var registry = new AdminSettingsRegistry();
        registry.Register(typeof(AllSettings), null);

        var ex = Assert.Throws<InvalidOperationException>(() => registry.Register(typeof(DuplicateAliasSettings), null));
        Assert.Contains("Duplicate admin settings alias 'test.all'", ex.Message);
        Assert.Contains(typeof(AllSettings).FullName!, ex.Message);

        // Aliases are case-insensitive.
        Assert.Throws<InvalidOperationException>(() => registry.Register(typeof(DuplicateAliasOtherCaseSettings), null));
    }

    [Fact]
    public void Registering_the_same_class_twice_is_a_no_op()
    {
        var registry = new AdminSettingsRegistry();
        var first = registry.Register(typeof(AllSettings), null);
        Assert.Same(first, registry.Register(typeof(AllSettings), null));
    }

    [Fact]
    public void Unsupported_type() =>
        Assert.Contains("unsupported type 'Uri'", Fails(typeof(UnsupportedTypeSettings)).Message);

    [Fact]
    public void Guid_without_picker_editor() =>
        Assert.Contains("is a Guid: set Editor = AdminEditor.ContentPicker or AdminEditor.MediaPicker", Fails(typeof(GuidWithoutPickerSettings)).Message);

    [Fact]
    public void Bad_regex() =>
        Assert.Contains("invalid ValidationRegex", Fails(typeof(BadRegexSettings)).Message);

    [Fact]
    public void Bad_config_json() =>
        Assert.Contains("invalid Config JSON", Fails(typeof(BadConfigJsonSettings)).Message);

    [Fact]
    public void Config_must_be_an_object() =>
        Assert.Contains("Config must be a JSON object", Fails(typeof(ConfigNotObjectSettings)).Message);

    [Fact]
    public void Editor_that_does_not_fit_the_type() =>
        Assert.Contains("cannot use Editor = AdminEditor.Toggle", Fails(typeof(WrongEditorSettings)).Message);

    [Fact]
    public void Unknown_EditorAlias_without_EditorUiAlias() =>
        Assert.Contains("without EditorUiAlias", Fails(typeof(UnknownEditorAliasSettings)).Message);

    [Fact]
    public void Property_without_setter() =>
        Assert.Contains("must have a public getter and setter", Fails(typeof(ReadOnlyPropertySettings)).Message);

    [Fact]
    public void Class_without_attribute() =>
        Assert.Contains("has no [AdminSettings] attribute", Fails(typeof(NoAttributeSettings)).Message);

    [Fact]
    public void Invalid_store_type_on_attribute() =>
        Assert.Contains("must implement IAdminSettingsStore", Fails(typeof(InvalidAttributeStoreSettings)).Message);

    [Fact]
    public void Invalid_store_type_from_builder() =>
        Assert.Contains("must implement IAdminSettingsStore", Fails(typeof(AllSettings), typeof(NotAStore)).Message);

    [Fact]
    public void Abstract_store_type() =>
        Assert.Contains("must be a concrete class", Fails(typeof(AllSettings), typeof(AbstractStore)).Message);

    [Fact]
    public void Typed_store_for_another_class() =>
        Assert.Contains("must implement IAdminSettingsStore", Fails(typeof(OtherClassSettings), typeof(TypedStore)).Message);

    [Fact]
    public void Invalid_store_on_re_registration()
    {
        var registry = new AdminSettingsRegistry();
        registry.Register(typeof(AllSettings), null);
        Assert.Throws<InvalidOperationException>(() => registry.Register(typeof(AllSettings), typeof(NotAStore)));
    }
}
