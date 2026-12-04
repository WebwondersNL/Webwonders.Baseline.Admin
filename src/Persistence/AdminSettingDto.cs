using NPoco;
using Umbraco.Cms.Infrastructure.Persistence.DatabaseAnnotations;

namespace Webwonders.Baseline.Admin.Persistence;

[TableName(Constants.TableName)]
[PrimaryKey("Alias", AutoIncrement = false)]
[ExplicitColumns]
public sealed class AdminSettingDto
{
    [Column("Alias")]
    [PrimaryKeyColumn(AutoIncrement = false, Name = "PK_wwAdminSettings")]
    [Length(255)]
    public string Alias { get; set; } = string.Empty;

    [Column("Value")]
    [SpecialDbType(SpecialDbTypes.NVARCHARMAX)]
    [NullSetting(NullSetting = NullSettings.Null)]
    public string? Value { get; set; }

    [Column("UpdateDate")]
    public DateTime UpdateDate { get; set; }

    [Column("UpdatedBy")]
    [NullSetting(NullSetting = NullSettings.Null)]
    public Guid? UpdatedBy { get; set; }
}
