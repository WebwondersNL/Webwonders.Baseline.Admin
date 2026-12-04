using System.Text.Json.Nodes;

namespace Webwonders.Baseline.Admin.Models;

/// <summary>A package folder node in <c>GET /tree</c>.</summary>
public sealed class AdminTreePackageModel
{
    public required string Name { get; init; }
    public required string Icon { get; init; }
    public required string Key { get; init; }
    public required IReadOnlyList<AdminTreePageModel> Pages { get; init; }
}

/// <summary>A settings page node in <c>GET /tree</c>.</summary>
public sealed class AdminTreePageModel
{
    public required string Alias { get; init; }
    public required string Name { get; init; }
    public required string Icon { get; init; }
    public string? Description { get; init; }
}

/// <summary>Response of <c>GET /settings/{alias}</c> and a successful <c>PUT</c>.</summary>
public sealed class AdminSettingsResponseModel
{
    public required string Alias { get; init; }
    public required string Name { get; init; }
    public required string Package { get; init; }
    public string? Description { get; init; }
    public required IReadOnlyList<AdminGroupModel> Groups { get; init; }
    public required IDictionary<string, JsonNode?> Values { get; init; }
}

public sealed class AdminGroupModel
{
    public required string Name { get; init; }
    public required IReadOnlyList<AdminPropertyModel> Properties { get; init; }
}

public sealed class AdminPropertyModel
{
    public required string Alias { get; init; }
    public required string Label { get; init; }
    public string? Description { get; init; }
    public required string EditorAlias { get; init; }
    public required string EditorUiAlias { get; init; }
    public required IReadOnlyList<AdminConfigItemModel> Config { get; init; }
    public bool Mandatory { get; init; }
    public string? ValidationRegex { get; init; }

    /// <summary>Message shown when <see cref="ValidationRegex"/> fails (null when there is no regex).</summary>
    public string? ValidationMessage { get; init; }
}

public sealed class AdminConfigItemModel
{
    public required string Alias { get; init; }
    public JsonNode? Value { get; init; }
}

/// <summary>Body of <c>PUT /settings/{alias}</c>.</summary>
public sealed class AdminSettingsSaveRequestModel
{
    public IDictionary<string, JsonNode?> Values { get; set; } = new Dictionary<string, JsonNode?>();
}

/// <summary>400 response of <c>PUT /settings/{alias}</c>.</summary>
public sealed class AdminValidationErrorResponseModel
{
    public required IDictionary<string, string[]> Errors { get; init; }
}
