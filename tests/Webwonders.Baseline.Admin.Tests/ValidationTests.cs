using Webwonders.Baseline.Admin.Services;

namespace Webwonders.Baseline.Admin.Tests;

public class ValidationTests
{
    private static Dictionary<string, string[]> Validate(object value) =>
        AdminSettingsService.Validate(AdminSchemaBuilder.Build(value.GetType()), value);

    [Fact]
    public void Valid_defaults()
    {
        Assert.Empty(Validate(new ValidationSettings()));
        Assert.Empty(Validate(new AllSettings()));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Mandatory_string(string? value)
    {
        var errors = Validate(new AllSettings { SiteName = value! });
        Assert.Equal(["Site name is required"], errors["siteName"]);
    }

    [Fact]
    public void Mandatory_guid_and_list()
    {
        var errors = Validate(new ValidationSettings { Page = Guid.Empty, Items = ["", " "] });
        Assert.Equal(["Page is required"], errors["page"]);
        Assert.Equal(["Items is required"], errors["items"]);
    }

    [Fact]
    public void Regex_with_ValidationMessage()
    {
        var errors = Validate(new ValidationSettings { Code = "abc" });
        Assert.Equal(["Use three capitals"], errors["code"]);
    }

    [Fact]
    public void Regex_default_message()
    {
        var errors = Validate(new ValidationSettings { Slug = "Not Valid" });
        Assert.Equal(["Slug is not valid"], errors["slug"]);
    }

    [Fact]
    public void Regex_is_not_applied_to_empty_values()
    {
        Assert.Empty(Validate(new ValidationSettings { Slug = "" }));
    }

    [Fact]
    public void Regex_applies_to_each_list_item()
    {
        Assert.Empty(Validate(new ValidationSettings { Paths = ["/a", "/b"] }));
        Assert.Equal(["Paths is not valid"], Validate(new ValidationSettings { Paths = ["/a", "b"] })["paths"]);
    }

    [Fact]
    public void Validation_message_is_sent_only_with_a_regex()
    {
        var d = AdminSchemaBuilder.Build(typeof(ValidationSettings));
        var props = AdminSettingsEditorMapper.BuildResponse(d, new ValidationSettings()).Groups.SelectMany(g => g.Properties).ToList();
        Assert.Equal("Use three capitals", props.Single(p => p.Alias == "code").ValidationMessage);
        Assert.Equal("Slug is not valid", props.Single(p => p.Alias == "slug").ValidationMessage);
        Assert.Null(props.Single(p => p.Alias == "page").ValidationMessage);
        Assert.True(props.Single(p => p.Alias == "page").Mandatory);
    }
}
