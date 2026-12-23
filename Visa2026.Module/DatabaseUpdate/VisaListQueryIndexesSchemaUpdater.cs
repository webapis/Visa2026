using System;
using DevExpress.ExpressApp;
using DevExpress.ExpressApp.Updating;

namespace Visa2026.Module.DatabaseUpdate;

/// <summary>
/// Ensures the live Visa ExpirationDate index used by Bulk Address and Travel lists.
/// </summary>
public sealed class VisaListQueryIndexesSchemaUpdater : ModuleUpdater
{
    public VisaListQueryIndexesSchemaUpdater(IObjectSpace objectSpace, Version currentDBVersion)
        : base(objectSpace, currentDBVersion)
    {
    }

    public override void UpdateDatabaseAfterUpdateSchema()
    {
        base.UpdateDatabaseAfterUpdateSchema();
        if (DatabaseProviderDetector.IsPostgreSql(ObjectSpace))
            ExecuteNonQueryCommand(VisaListQueryIndexesSchemaSql.EnsureIndexesPostgres, false);
    }
}