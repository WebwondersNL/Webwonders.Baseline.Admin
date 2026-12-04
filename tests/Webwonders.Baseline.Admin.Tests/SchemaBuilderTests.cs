using System.Text.Json.Nodes;
using Webwonders.Baseline.Admin.Attributes;
using Webwonders.Baseline.Admin.Models;
using Webwonders.Baseline.Admin.Services;

namespace Webwonders.Baseline.Admin.Tests;

public class SchemaBuilderTests
{
    [Fact]
    public void Page_metadata_and_defaults()
    {
        var d = AdminSchemaBuilder.Build(typeof(AllSettings));
        Assert.Equal("test.all", d.Alias);
        Assert.Equal("All", d.Name);
        Assert.Equal("Tests", d.Package);
        Assert.Equal(Constants.DefaultPageIcon, d.Icon);
        Assert.Null(d.StoreType);

        var o = AdminSchemaBuilder.Build(typeof(OrderSettings));
        Assert.Equal(Constants.DefaultPackageName, o.Package);
    }

    [Fact]
    public void Aliases_are_camelCase_and_only_attributed_properties_are_included()
    {
        var d = AdminSchemaBuilder.Build(typeof(AllSettings));
        Assert.Equal(
            ["siteName", "enabled", "robots", "maxItems", "bigNumber", "price", "ratio", "mode", "publishAt", "expires",
             "blockedPaths", "tags", "homePage", "logo", "color", "nickname"],
            d.Properties.Select(p => p.Alias));
        Assert.DoesNotContain(d.Properties, p => p.Property.Name == nameof(AllSettings.NotStored));
    }

    [Fact]
    public void Label_defaults_to_property_name()
    {
        Assert.Equal("Site name", TestHost.Property<AllSettings>("siteName").Label);
        Assert.Equal("MaxItems", TestHost.Property<AllSettings>("maxItems").Label);
    }

    [Fact]
    public void SortOrder_then_declaration_order()
    {
        var d = AdminSchemaBuilder.Build(typeof(OrderSettings));
        Assert.Equal(["first", "second", "third", "fourth", "last"], d.Properties.Select(p => p.Alias));
    }

    [Fact]
    public void Groups_default_to_General_and_keep_first_seen_order()
    {
        var d = AdminSchemaBuilder.Build(typeof(OrderSettings));
        Assert.Equal(Constants.DefaultGroupName, d.Properties.Single(p => p.Alias == "fourth").Group);

        var response = AdminSettingsEditorMapper.BuildResponse(d, new OrderSettings());
        Assert.Equal(["A", "B", "General"], response.Groups.Select(g => g.Name));
        Assert.Equal(["second", "third"], response.Groups[1].Properties.Select(p => p.Alias));
        Assert.Equal(["fourth", "last"], response.Groups[2].Properties.Select(p => p.Alias));
    }

    [Theory]
    [InlineData("siteName", AdminEditor.TextBox, AdminValueKind.String, "Umbraco.TextBox", "Umb.PropertyEditorUi.TextBox")]
    [InlineData("robots", AdminEditor.TextArea, AdminValueKind.String, "Umbraco.TextArea", "Umb.PropertyEditorUi.TextArea")]
    [InlineData("enabled", AdminEditor.Toggle, AdminValueKind.Boolean, "Umbraco.TrueFalse", "Umb.PropertyEditorUi.Toggle")]
    [InlineData("maxItems", AdminEditor.Integer, AdminValueKind.Integer, "Umbraco.Integer", "Umb.PropertyEditorUi.Integer")]
    [InlineData("bigNumber", AdminEditor.Integer, AdminValueKind.Integer, "Umbraco.Integer", "Umb.PropertyEditorUi.Integer")]
    [InlineData("price", AdminEditor.Decimal, AdminValueKind.Decimal, "Umbraco.Decimal", "Umb.PropertyEditorUi.Decimal")]
    [InlineData("ratio", AdminEditor.Decimal, AdminValueKind.Decimal, "Umbraco.Decimal", "Umb.PropertyEditorUi.Decimal")]
    [InlineData("mode", AdminEditor.Dropdown, AdminValueKind.Enum, "Umbraco.DropDown.Flexible", "Umb.PropertyEditorUi.Dropdown")]
    [InlineData("publishAt", AdminEditor.DateTime, AdminValueKind.DateTime, "Umbraco.DateTime", "Umb.PropertyEditorUi.DatePicker")]
    [InlineData("expires", AdminEditor.DateTime, AdminValueKind.DateTime, "Umbraco.DateTime", "Umb.PropertyEditorUi.DatePicker")]
    [InlineData("blockedPaths", AdminEditor.MultipleTextString, AdminValueKind.StringList, "Umbraco.MultipleTextstring", "Umb.PropertyEditorUi.MultipleTextString")]
    [InlineData("tags", AdminEditor.MultipleTextString, AdminValueKind.StringList, "Umbraco.MultipleTextstring", "Umb.PropertyEditorUi.MultipleTextString")]
    [InlineData("homePage", AdminEditor.ContentPicker, AdminValueKind.ContentKey, "Umbraco.ContentPicker", "Umb.PropertyEditorUi.DocumentPicker")]
    [InlineData("logo", AdminEditor.MediaPicker, AdminValueKind.MediaKey, "Umbraco.MediaPicker3", "Umb.PropertyEditorUi.MediaPicker")]
    [InlineData("color", AdminEditor.ColorPicker, AdminValueKind.String, "Umbraco.ColorPicker.EyeDropper", "Umb.PropertyEditorUi.EyeDropper")]
    public void Editor_per_clr_type(string alias, AdminEditor editor, AdminValueKind kind, string editorAlias, string uiAlias)
    {
        var p = TestHost.Property<AllSettings>(alias);
        Assert.Equal(editor, p.Editor);
        Assert.Equal(kind, p.ValueKind);
        Assert.Equal(editorAlias, p.EditorAlias);
        Assert.Equal(uiAlias, p.EditorUiAlias);
    }

    [Fact]
    public void Nullability_is_detected()
    {
        Assert.True(TestHost.Property<AllSettings>("homePage").AllowsNull);
        Assert.True(TestHost.Property<AllSettings>("expires").AllowsNull);
        Assert.True(TestHost.Property<AllSettings>("nickname").AllowsNull);
        Assert.False(TestHost.Property<AllSettings>("siteName").AllowsNull);
        Assert.False(TestHost.Property<AllSettings>("logo").AllowsNull);
    }

    [Fact]
    public void Default_configs()
    {
        Assert.Equal("""{"step":1}""", TestHost.Property<AllSettings>("maxItems").Config.ToJsonString());
        Assert.Equal("""{"step":"0.000001"}""", TestHost.Property<AllSettings>("price").Config.ToJsonString());
        Assert.Equal("""{"step":"0.000001"}""", TestHost.Property<AllSettings>("ratio").Config.ToJsonString());
        Assert.Equal("""{"multiple":false,"items":["Off","On","Auto"]}""", TestHost.Property<AllSettings>("mode").Config.ToJsonString());
        Assert.Equal("""{"format":"YYYY-MM-DD HH:mm:ss"}""", TestHost.Property<AllSettings>("publishAt").Config.ToJsonString());
        Assert.Equal("""{"multiple":false,"validationLimit":{"min":0,"max":1}}""", TestHost.Property<AllSettings>("logo").Config.ToJsonString());
        Assert.Equal("""{"showAlpha":false,"showPalette":false}""", TestHost.Property<AllSettings>("color").Config.ToJsonString());
        Assert.Empty(TestHost.Property<AllSettings>("siteName").Config);
    }

    [Fact]
    public void Config_attribute_is_merged_per_key()
    {
        Assert.Equal("""{"maxChars":60}""", TestHost.Property<ConfigSettings>("title").Config.ToJsonString());
        Assert.Equal("""{"step":"0.01","min":0}""", TestHost.Property<ConfigSettings>("amount").Config.ToJsonString());
    }

    [Fact]
    public void Raw_editor_override()
    {
        var p = TestHost.Property<ConfigSettings>("raw");
        Assert.Equal(AdminValueKind.Raw, p.ValueKind);
        Assert.Equal("My.Custom.Editor", p.EditorUiAlias);
        Assert.Equal("Umbraco.Plain.Json", p.EditorAlias);
    }

    [Fact]
    public void Response_config_is_a_copy_of_the_descriptor_config()
    {
        var d = AdminSchemaBuilder.Build(typeof(AllSettings));
        var response = AdminSettingsEditorMapper.BuildResponse(d, new AllSettings());
        var modeConfig = response.Groups.SelectMany(g => g.Properties).Single(p => p.Alias == "mode").Config;
        ((JsonArray)modeConfig.Single(c => c.Alias == "items").Value!).Add("Changed");

        Assert.Equal(3, ((JsonArray)d.Properties.Single(p => p.Alias == "mode").Config["items"]!).Count);
    }
}
