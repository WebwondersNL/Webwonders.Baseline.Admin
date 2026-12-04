using System.Diagnostics.CodeAnalysis;
using Webwonders.Baseline.Admin.Models;

namespace Webwonders.Baseline.Admin.Services;

/// <summary>All registered settings pages.</summary>
public interface IAdminSettingsRegistry
{
    IReadOnlyCollection<AdminSettingsDescriptor> Descriptors { get; }

    bool TryGet(string alias, [NotNullWhen(true)] out AdminSettingsDescriptor? descriptor);

    bool TryGet(Type type, [NotNullWhen(true)] out AdminSettingsDescriptor? descriptor);
}
