using Umbraco.Cms.Core.Packaging;

namespace Webwonders.Baseline.Admin.Migrations;

/// <summary>Package migration plan: creates the settings table and grants the Admin section to administrators.</summary>
public sealed class AdminSettingsMigrationPlan : PackageMigrationPlan
{
    public AdminSettingsMigrationPlan()
        : base(Constants.PackageName)
    {
    }

    protected override void DefinePlan()
    {
        To<CreateAdminSettingsTableMigration>(new Guid("2F6B8C14-5A3E-4D7B-9E21-6C8F0A4B3D57"));
    }
}
