using Umbraco.Cms.Infrastructure.Scoping;
using Webwonders.Baseline.Admin.Models;
using Webwonders.Baseline.Admin.Persistence;

namespace Webwonders.Baseline.Admin.Stores;

/// <summary>The default store: the <c>wwAdminSettings</c> database table.</summary>
public sealed class DatabaseAdminSettingsStore : IAdminSettingsStore
{
    private readonly IScopeProvider _scopeProvider;
    private readonly IAdminSettingsRepository _repository;

    public DatabaseAdminSettingsStore(IScopeProvider scopeProvider, IAdminSettingsRepository repository)
    {
        _scopeProvider = scopeProvider;
        _repository = repository;
    }

    public Task<string?> LoadAsync(AdminSettingsDescriptor descriptor, CancellationToken cancellationToken)
    {
        using var scope = _scopeProvider.CreateScope(autoComplete: true);
        return Task.FromResult(_repository.Get(descriptor.Alias)?.Value);
    }

    public Task SaveAsync(AdminSettingsDescriptor descriptor, string json, Guid? userKey, CancellationToken cancellationToken)
    {
        using var scope = _scopeProvider.CreateScope();
        _repository.Save(new AdminSettingDto
        {
            Alias = descriptor.Alias,
            Value = json,
            UpdateDate = DateTime.UtcNow,
            UpdatedBy = userKey,
        });
        scope.Complete();
        return Task.CompletedTask;
    }
}
