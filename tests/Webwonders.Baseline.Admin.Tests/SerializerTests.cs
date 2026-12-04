using System.Text.Json.Nodes;
using Webwonders.Baseline.Admin.Services;

namespace Webwonders.Baseline.Admin.Tests;

public class SerializerTests
{
    private static readonly Models.AdminSettingsDescriptor D = AdminSchemaBuilder.Build(typeof(AllSettings));

    private static AllSettings Read(string? json) => (AllSettings)AdminSettingsSerializer.Deserialize(D, json);

    [Fact]
    public void Only_AdminSetting_properties_are_stored_with_camelCase_names()
    {
        var json = (JsonObject)JsonNode.Parse(AdminSettingsSerializer.Serialize(D, new AllSettings { NotStored = "secret" }))!;
        Assert.Equal(D.Properties.Select(p => p.Alias), json.Select(kv => kv.Key));
        Assert.DoesNotContain("secret", json.ToJsonString());
        Assert.Equal("On", json["mode"]!.GetValue<string>());       // enums as names
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("not json")]
    [InlineData("[1,2]")]
    [InlineData("null")]
    public void Missing_or_unreadable_json_gives_class_defaults(string? json)
    {
        var value = Read(json);
        Assert.Equal("default site", value.SiteName);
        Assert.Equal(10, value.MaxItems);
        Assert.Equal(["/a"], value.BlockedPaths);
    }

    [Fact]
    public void Missing_properties_keep_their_defaults()
    {
        var value = Read("""{"siteName":"Stored"}""");
        Assert.Equal("Stored", value.SiteName);
        Assert.Equal(10, value.MaxItems);
        Assert.True(value.Enabled);
        Assert.Equal(Mode.On, value.Mode);
    }

    [Fact]
    public void Bad_values_keep_their_defaults_and_others_are_read()
    {
        var value = Read("""{"siteName":"Stored","maxItems":"abc","mode":"Bogus","logo":"nope","blockedPaths":5}""");
        Assert.Equal("Stored", value.SiteName);
        Assert.Equal(10, value.MaxItems);
        Assert.Equal(Mode.On, value.Mode);
        Assert.Equal(Guid.Empty, value.Logo);
        Assert.Equal(["/a"], value.BlockedPaths);
    }

    [Fact]
    public void Null_for_non_nullable_gives_empty_value_and_nullable_gives_null()
    {
        var value = Read("""{"siteName":null,"blockedPaths":null,"tags":null,"nickname":null,"homePage":null}""");
        Assert.Equal("", value.SiteName);
        Assert.Empty(value.BlockedPaths);
        Assert.Empty(value.Tags);
        Assert.Null(value.Nickname);
        Assert.Null(value.HomePage);
    }

    [Fact]
    public void Keys_are_read_case_insensitively()
    {
        Assert.Equal("Stored", Read("""{"SiteName":"Stored"}""").SiteName);
    }

    [Fact]
    public void Non_AdminSetting_properties_get_class_defaults()
    {
        Assert.Equal("class default", Read("""{"notStored":"from json"}""").NotStored);
    }

    [Fact]
    public void Round_trip_and_clone_are_deep()
    {
        var source = new AllSettings { SiteName = "x", BlockedPaths = ["/p"], HomePage = Guid.NewGuid(), Expires = DateTimeOffset.UtcNow, NotStored = "changed" };
        var clone = (AllSettings)AdminSettingsSerializer.Clone(D, source);

        Assert.NotSame(source, clone);
        Assert.NotSame(source.BlockedPaths, clone.BlockedPaths);
        Assert.Equal(AdminSettingsSerializer.Serialize(D, source), AdminSettingsSerializer.Serialize(D, clone));
        Assert.Equal("class default", clone.NotStored);
    }
}
