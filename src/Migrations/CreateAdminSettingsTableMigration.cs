using Microsoft.Extensions.Logging;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Infrastructure.Migrations;
using Webwonders.Baseline.Admin.Persistence;
using UmbracoConstants = Umbraco.Cms.Core.Constants;

namespace Webwonders.Baseline.Admin.Migrations;

/// <summary>
/// Creates the <c>wwAdminSettings</c> table when it is missing and grants the
/// <c>Webwonders.Admin</c> section to the <c>admin</c> user group. Safe to run more than once.
/// </summary>
public sealed class CreateAdminSettingsTableMigration : AsyncMigrationBase
{
    private readonly IUserGroupService _userGroupService;

    public CreateAdminSettingsTableMigration(IMigrationContext context, IUserGroupService userGroupService)
        : base(context)
    {
        _userGroupService = userGroupService;
    }

    protected override async Task MigrateAsync()
    {
        if (TableExists(Constants.TableName))
        {
            Logger.LogDebug("Table {Table} already exists", Constants.TableName);
        }
        else
        {
            Logger.LogInformation("Creating table {Table}", Constants.TableName);
            Create.Table<AdminSettingDto>().Do();
        }

        await GrantSectionToAdminsAsync();
    }

    private async Task GrantSectionToAdminsAsync()
    {
        var adminGroup = await _userGroupService.GetAsync(UmbracoConstants.Security.AdminGroupAlias);
        if (adminGroup is null)
        {
            Logger.LogWarning("User group {Group} not found; section {Section} was not granted",
                UmbracoConstants.Security.AdminGroupAlias, Constants.SectionAlias);
            return;
        }

        if (adminGroup.AllowedSections.Contains(Constants.SectionAlias))
            return;

        adminGroup.AddAllowedSection(Constants.SectionAlias);
        var result = await _userGroupService.UpdateAsync(adminGroup, UmbracoConstants.Security.SuperUserKey);
        if (result.Success)
            Logger.LogInformation("Granted section {Section} to user group {Group}", Constants.SectionAlias, adminGroup.Alias);
        else
            Logger.LogWarning("Could not grant section {Section} to user group {Group}: {Status}",
                Constants.SectionAlias, adminGroup.Alias, result.Status);
    }
}
