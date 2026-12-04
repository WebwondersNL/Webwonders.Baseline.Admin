using NPoco;
using Umbraco.Cms.Infrastructure.Persistence;
using Umbraco.Cms.Infrastructure.Scoping;
using Umbraco.Extensions;

namespace Webwonders.Baseline.Admin.Persistence;

/// <summary>Data access for the <c>wwAdminSettings</c> table. Must be used inside a scope.</summary>
public interface IAdminSettingsRepository
{
    AdminSettingDto? Get(string alias);

    void Save(AdminSettingDto dto);

    void Delete(string alias);
}

internal sealed class AdminSettingsRepository : IAdminSettingsRepository
{
    private readonly IScopeAccessor _scopeAccessor;

    public AdminSettingsRepository(IScopeAccessor scopeAccessor) => _scopeAccessor = scopeAccessor;

    private IUmbracoDatabase Database =>
        _scopeAccessor.AmbientScope?.Database
        ?? throw new InvalidOperationException("No ambient scope. Create a scope with IScopeProvider before using the repository.");

    private Sql<ISqlContext> SelectByAlias(string alias) =>
        Database.SqlContext.Sql()
            .Select<AdminSettingDto>()
            .From<AdminSettingDto>()
            .Where<AdminSettingDto>(x => x.Alias == alias);

    public AdminSettingDto? Get(string alias) => Database.FirstOrDefault<AdminSettingDto>(SelectByAlias(alias));

    public void Save(AdminSettingDto dto)
    {
        var exists = Database.ExecuteScalar<int>(
            Database.SqlContext.Sql()
                .SelectCount()
                .From<AdminSettingDto>()
                .Where<AdminSettingDto>(x => x.Alias == dto.Alias)) > 0;

        if (exists)
            Database.Update(dto);
        else
            Database.Insert(dto);
    }

    public void Delete(string alias) =>
        Database.Execute(Database.SqlContext.Sql().Delete<AdminSettingDto>().Where<AdminSettingDto>(x => x.Alias == alias));
}
