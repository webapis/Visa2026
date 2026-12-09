using System;
using DevExpress.ExpressApp;
using DevExpress.ExpressApp.Updating;

namespace Visa2026.Module.DatabaseUpdate;

/// <summary>
/// Adds <see cref="BusinessObjects.ApplicationProfileInstance.RecycleBinDeletedOnUtc"/> before EF schema sync.
/// </summary>
public sealed class ApplicationProfileInstanceRecycleBinSchemaUpdater : ModuleUpdater
{
    public ApplicationProfileInstanceRecycleBinSchemaUpdater(IObjectSpace objectSpace, Version currentDBVersion)
        : base(objectSpace, currentDBVersion)
    {
    }

    public override void UpdateDatabaseBeforeUpdateSchema()
    {
        base.UpdateDatabaseBeforeUpdateSchema();
        EnsureColumn();
    }

    public override void UpdateDatabaseAfterUpdateSchema()
    {
        base.UpdateDatabaseAfterUpdateSchema();
        EnsureColumn();
    }

    private void EnsureColumn()
    {
        if (DatabaseProviderDetector.IsPostgreSql(ObjectSpace))
            ExecuteNonQueryCommand(ApplicationProfileInstanceRecycleBinSchemaSql.EnsureColumnPostgres, false);
        else
            ExecuteNonQueryCommand(ApplicationProfileInstanceRecycleBinSchemaSql.EnsureColumnSqlServer, false);
    }
}
