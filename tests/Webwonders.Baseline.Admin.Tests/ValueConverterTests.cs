using System.Text.Json.Nodes;
using Webwonders.Baseline.Admin.Services;

namespace Webwonders.Baseline.Admin.Tests;

public class ValueConverterTests
{
    private static readonly Guid Key = Guid.Parse("4fb8b7b1-c4a1-4b5a-9b5c-6c3b7f9a0e21");

    private static string? ToEditor(string alias, object? value) =>
        AdminValueConverter.ToEditorValue(TestHost.Property<AllSettings>(alias), value)?.ToJsonString();

    private static object? FromEditor(string alias, string? json)
    {
        var node = json is null ? null : JsonNode.Parse(json);
        Assert.True(AdminValueConverter.TryFromEditorValue(TestHost.Property<AllSettings>(alias), node, out var value),
            $"'{json}' should convert for {alias}");
        return value;
    }

    private static void Invalid(string alias, string json) =>
        Assert.False(AdminValueConverter.TryFromEditorValue(TestHost.Property<AllSettings>(alias), JsonNode.Parse(json), out _),
            $"'{json}' should not convert for {alias}");

    // ---- CLR -> editor ----

    [Fact]
    public void To_editor_value_shapes()
    {
        Assert.Equal("\"abc\"", ToEditor("siteName", "abc"));
        Assert.Equal("\"\"", ToEditor("siteName", null));            // non-nullable string
        Assert.Null(ToEditor("nickname", null));                     // nullable string
        Assert.Equal("\"line1\\nline2\"", ToEditor("robots", "line1\nline2"));
        Assert.Equal("true", ToEditor("enabled", true));
        Assert.Equal("42", ToEditor("maxItems", 42));
        Assert.Equal("9000000000", ToEditor("bigNumber", 9_000_000_000L));
        Assert.Equal("2.25", ToEditor("price", 2.25m));
        Assert.Equal("0.5", ToEditor("ratio", 0.5d));
        Assert.Equal("[\"Auto\"]", ToEditor("mode", Mode.Auto));
        Assert.Equal("\"2024-05-06 07:08:09\"", ToEditor("publishAt", new DateTime(2024, 5, 6, 7, 8, 9)));
        Assert.Null(ToEditor("publishAt", default(DateTime)));
        Assert.Equal("\"2024-05-06 07:08:09\"", ToEditor("expires", new DateTimeOffset(2024, 5, 6, 7, 8, 9, TimeSpan.Zero)));
        Assert.Null(ToEditor("expires", null));
        Assert.Equal("[\"a\",\"b\"]", ToEditor("blockedPaths", new List<string> { "a", "b" }));
        Assert.Equal("[\"x\"]", ToEditor("tags", new[] { "x" }));
        Assert.Equal("[]", ToEditor("tags", null));
        Assert.Equal($"\"{Key:D}\"", ToEditor("homePage", Key));
        Assert.Null(ToEditor("homePage", null));
        Assert.Null(ToEditor("homePage", Guid.Empty));
        Assert.Equal($"[{{\"key\":\"{Key:D}\",\"mediaKey\":\"{Key:D}\"}}]", ToEditor("logo", Key));
        Assert.Equal("[]", ToEditor("logo", Guid.Empty));
        Assert.Equal("\"#ff0000\"", ToEditor("color", "#ff0000"));
    }

    // ---- editor -> CLR ----

    [Fact]
    public void Strings()
    {
        Assert.Equal("abc", FromEditor("siteName", "\"abc\""));
        Assert.Equal("", FromEditor("siteName", null));
        Assert.Equal("", FromEditor("siteName", "null"));
        Assert.Equal("abc", FromEditor("siteName", "[\"abc\"]"));    // one-item array
        Assert.Equal("12", FromEditor("siteName", "12"));
        Assert.Null(FromEditor("nickname", null));                   // nullable string cleared
        Assert.Equal("#00ff00", FromEditor("color", "\"#00ff00\""));
        Assert.Equal("a\nb", FromEditor("robots", "\"a\\nb\""));
    }

    [Theory]
    [InlineData("true", true)]
    [InlineData("false", false)]
    [InlineData("\"on\"", true)]
    [InlineData("\"yes\"", true)]
    [InlineData("\"1\"", true)]
    [InlineData("\"0\"", false)]
    [InlineData("\"off\"", false)]
    [InlineData("null", false)]
    public void Booleans(string json, bool expected) => Assert.Equal(expected, FromEditor("enabled", json));

    [Fact]
    public void Boolean_invalid() => Invalid("enabled", "\"maybe\"");

    [Fact]
    public void Integers()
    {
        Assert.Equal(42, FromEditor("maxItems", "42"));
        Assert.Equal(42, FromEditor("maxItems", "\"42\""));          // numeric string
        Assert.Equal(42, FromEditor("maxItems", "42.0"));
        Assert.Equal(0, FromEditor("maxItems", "null"));             // cleared non-nullable -> 0
        Assert.Equal(0, FromEditor("maxItems", "\"\""));
        Assert.Equal(9_000_000_000L, FromEditor("bigNumber", "9000000000"));
        Invalid("maxItems", "4.5");
        Invalid("maxItems", "\"abc\"");
        Invalid("maxItems", "99999999999");                          // overflows int
    }

    [Fact]
    public void Decimals()
    {
        Assert.Equal(2.25m, FromEditor("price", "2.25"));
        Assert.Equal(2.25m, FromEditor("price", "\"2.25\""));        // numeric string, invariant culture
        Assert.Equal(0m, FromEditor("price", "null"));
        Assert.Equal(0.125d, FromEditor("ratio", "0.125"));
        Assert.Equal(1e-3d, FromEditor("ratio", "\"1e-3\""));
        Invalid("price", "\"1,5x\"");
    }

    [Fact]
    public void Dropdown_enum()
    {
        Assert.Equal(Mode.Auto, FromEditor("mode", "[\"Auto\"]"));   // one-item array (editor shape)
        Assert.Equal(Mode.Auto, FromEditor("mode", "\"Auto\""));     // plain string
        Assert.Equal(Mode.Auto, FromEditor("mode", "\"auto\""));     // case-insensitive
        Assert.Equal(Mode.On, FromEditor("mode", "1"));              // numeric
        Assert.Equal(Mode.Off, FromEditor("mode", "[]"));            // cleared -> default
        Invalid("mode", "\"Bogus\"");
        Invalid("mode", "7");
    }

    [Fact]
    public void DateTimes()
    {
        Assert.Equal(new DateTime(2024, 5, 6, 7, 8, 9), FromEditor("publishAt", "\"2024-05-06 07:08:09\""));
        Assert.Equal(new DateTime(2024, 5, 6, 7, 8, 0), FromEditor("publishAt", "\"2024-05-06T07:08\""));
        Assert.Equal(new DateTime(2024, 5, 6), FromEditor("publishAt", "\"2024-05-06\""));
        Assert.Equal(default(DateTime), FromEditor("publishAt", "null"));
        var dto = Assert.IsType<DateTimeOffset>(FromEditor("expires", "\"2024-05-06 07:08:09\""));
        Assert.Equal(new DateTime(2024, 5, 6, 7, 8, 9), dto.DateTime);
        Assert.Null(FromEditor("expires", "null"));                  // nullable cleared
        Assert.Null(FromEditor("expires", "\"\""));
        Invalid("publishAt", "\"not a date\"");
    }

    [Fact]
    public void String_lists()
    {
        Assert.Equal(new List<string> { "a", "b" }, FromEditor("blockedPaths", "[\"a\",\"b\"]"));
        Assert.Equal(new List<string> { "a", "b" }, FromEditor("blockedPaths", "[{\"value\":\"a\"},{\"value\":\"b\"}]"));
        Assert.Equal(new List<string> { "a", "b" }, FromEditor("blockedPaths", "\"a\\r\\nb\""));   // newline separated
        Assert.Equal(new List<string>(), FromEditor("blockedPaths", "null"));
        Assert.Equal(new[] { "x", "y" }, FromEditor("tags", "[\"x\",\"y\"]"));
        Assert.IsType<string[]>(FromEditor("tags", "null"));
    }

    [Fact]
    public void Content_picker()
    {
        Assert.Equal(Key, FromEditor("homePage", $"\"{Key:D}\""));
        Assert.Equal(Key, FromEditor("homePage", $"\"umb://document/{Key:N}\""));               // UDI
        Assert.Equal(Key, FromEditor("homePage", $"[{{\"unique\":\"{Key:D}\"}}]"));            // picker object
        Assert.Equal(Key, FromEditor("homePage", $"{{\"key\":\"{Key:D}\"}}"));
        Assert.Null(FromEditor("homePage", "null"));                                             // cleared
        Assert.Null(FromEditor("homePage", "\"\""));
        Assert.Null(FromEditor("homePage", $"\"{Guid.Empty:D}\""));
        Invalid("homePage", "\"not-a-guid\"");
    }

    [Fact]
    public void Media_picker()
    {
        var entryKey = Guid.NewGuid();
        Assert.Equal(Key, FromEditor("logo", $"[{{\"key\":\"{entryKey:D}\",\"mediaKey\":\"{Key:D}\"}}]"));
        Assert.Equal(Key, FromEditor("logo", $"\"{Key:D}\""));
        Assert.Equal(Guid.Empty, FromEditor("logo", "[]"));                                      // cleared non-nullable
        Invalid("logo", "[{\"mediaKey\":\"nope\"}]");
    }

    [Fact]
    public void Round_trip_for_every_editor()
    {
        var d = AdminSchemaBuilder.Build(typeof(AllSettings));
        var source = new AllSettings
        {
            SiteName = "s", Enabled = false, Robots = "r", MaxItems = 3, BigNumber = 5, Price = 9.75m, Ratio = 0.25,
            Mode = Mode.Auto, PublishAt = new DateTime(2025, 1, 2, 3, 4, 5), Expires = new DateTimeOffset(2025, 1, 2, 3, 4, 5, TimeSpan.Zero),
            BlockedPaths = ["/x", "/y"], Tags = ["t"], HomePage = Key, Logo = Key, Color = "#123456", Nickname = "n",
        };

        var target = new AllSettings();
        foreach (var p in d.Properties)
        {
            Assert.True(AdminValueConverter.TryFromEditorValue(p, AdminValueConverter.ToEditorValue(p, p.Property.GetValue(source)), out var v), p.Alias);
            p.Property.SetValue(target, v);
        }

        // The editor shape has no offset, so a DateTimeOffset comes back with the local offset.
        Assert.Equal(source.Expires!.Value.DateTime, target.Expires!.Value.DateTime);
        target.Expires = source.Expires;
        Assert.Equal(AdminSettingsSerializer.Serialize(d, source), AdminSettingsSerializer.Serialize(d, target));
    }

    [Fact]
    public void Raw_editor_values()
    {
        var p = TestHost.Property<ConfigSettings>("raw");
        Assert.True(AdminValueConverter.TryFromEditorValue(p, JsonNode.Parse("{\"a\":1}"), out var v));
        Assert.Equal("{\"a\":1}", v);
        Assert.Equal("{\"a\":1}", AdminValueConverter.ToEditorValue(p, v)!.ToJsonString());
        Assert.Equal("\"plain\"", AdminValueConverter.ToEditorValue(p, "plain")!.ToJsonString());
    }

    [Fact]
    public void Apply_editor_values_reports_conversion_errors_and_keeps_missing_properties()
    {
        var d = AdminSchemaBuilder.Build(typeof(AllSettings));
        var target = new AllSettings { Robots = "keep" };
        var errors = AdminSettingsEditorMapper.ApplyEditorValues(d, target, new Dictionary<string, JsonNode?>
        {
            ["SITENAME"] = "new name",                // keys are case-insensitive
            ["maxItems"] = "abc",
        });

        Assert.Equal("new name", target.SiteName);
        Assert.Equal("keep", target.Robots);
        Assert.Equal(["MaxItems has an invalid value"], errors["maxItems"]);
        Assert.Single(errors);
    }
}
