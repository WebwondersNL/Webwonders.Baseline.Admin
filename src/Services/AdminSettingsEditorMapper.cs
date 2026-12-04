using System.Text.Json.Nodes;
using Webwonders.Baseline.Admin.Models;

namespace Webwonders.Baseline.Admin.Services;

/// <summary>Maps descriptors and settings objects to and from the Management API models.</summary>
public static class AdminSettingsEditorMapper
{
    public static IReadOnlyList<AdminTreePackageModel> BuildTree(IEnumerable<AdminSettingsDescriptor> descriptors) =>
        descriptors
            .GroupBy(d => d.Package, StringComparer.OrdinalIgnoreCase)
            .OrderBy(g => g.Key, StringComparer.OrdinalIgnoreCase)
            .Select(g =>
            {
                var pages = g.OrderBy(d => d.SortOrder).ThenBy(d => d.Name, StringComparer.OrdinalIgnoreCase).ToList();
                return new AdminTreePackageModel
                {
                    Name = pages[0].Package,
                    Icon = pages.Select(p => p.PackageIcon).FirstOrDefault(i => i is not null) ?? Constants.DefaultPackageIcon,
                    Key = "pkg:" + pages[0].Package,
                    Pages = pages.Select(d => new AdminTreePageModel
                    {
                        Alias = d.Alias,
                        Name = d.Name,
                        Icon = d.Icon,
                        Description = d.Description,
                    }).ToList(),
                };
            })
            .ToList();

    public static AdminSettingsResponseModel BuildResponse(AdminSettingsDescriptor descriptor, object value)
    {
        var groups = new List<AdminGroupModel>();
        foreach (var group in descriptor.Properties.GroupBy(p => p.Group, StringComparer.Ordinal))
        {
            groups.Add(new AdminGroupModel
            {
                Name = group.Key,
                Properties = group.Select(p => new AdminPropertyModel
                {
                    Alias = p.Alias,
                    Label = p.Label,
                    Description = p.Description,
                    EditorAlias = p.EditorAlias,
                    EditorUiAlias = p.EditorUiAlias,
                    Config = p.Config.Select(c => new AdminConfigItemModel { Alias = c.Key, Value = c.Value?.DeepClone() }).ToList(),
                    Mandatory = p.Mandatory,
                    ValidationRegex = p.ValidationRegex,
                    ValidationMessage = p.ValidationRegex is null ? null : AdminValueConverter.RegexMessage(p),
                }).ToList(),
            });
        }

        var values = new Dictionary<string, JsonNode?>();
        foreach (var property in descriptor.Properties)
            values[property.Alias] = AdminValueConverter.ToEditorValue(property, property.Property.GetValue(value));

        return new AdminSettingsResponseModel
        {
            Alias = descriptor.Alias,
            Name = descriptor.Name,
            Package = descriptor.Package,
            Description = descriptor.Description,
            Groups = groups,
            Values = values,
        };
    }

    /// <summary>
    /// Applies editor values to <paramref name="target"/> (properties missing from <paramref name="values"/>
    /// are left as they are), then validates. Returns the errors keyed by property alias.
    /// </summary>
    public static Dictionary<string, string[]> ApplyEditorValues(
        AdminSettingsDescriptor descriptor, object target, IDictionary<string, JsonNode?> values)
    {
        var lookup = new Dictionary<string, JsonNode?>(values, StringComparer.OrdinalIgnoreCase);
        var conversionErrors = new Dictionary<string, string[]>();

        foreach (var property in descriptor.Properties)
        {
            if (!lookup.TryGetValue(property.Alias, out var node))
                continue;

            if (AdminValueConverter.TryFromEditorValue(property, node, out var clrValue))
                property.Property.SetValue(target, clrValue);
            else
                conversionErrors[property.Alias] = [$"{property.Label} has an invalid value"];
        }

        var errors = AdminSettingsService.Validate(descriptor, target);
        foreach (var (alias, messages) in conversionErrors)
            errors[alias] = messages; // a conversion error replaces e.g. "is required" for the same property

        return errors;
    }
}
