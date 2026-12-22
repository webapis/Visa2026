using System;
using DevExpress.ExpressApp;
using DevExpress.ExpressApp.Updating;

namespace Visa2026.Module.DatabaseUpdate;

/// <summary>
/// Ensures Person saved-detail and last-travel columns exist before EF queries Person (PostgreSQL).
/// </summary>
public sealed class PersonSavedDetailsSchemaUpdater : ModuleUpdater
{
    public PersonSavedDetailsSchemaUpdater(IObjectSpace objectSpace, Version currentDBVersion)
        : base(objectSpace, currentDBVersion)
    {
    }

    public override void UpdateDatabaseBeforeUpdateSchema()
    {
        base.UpdateDatabaseBeforeUpdateSchema();
        ApplySchemaSql(backfill: false);
    }

    public override void UpdateDatabaseAfterUpdateSchema()
    {
        base.UpdateDatabaseAfterUpdateSchema();
        ApplySchemaSql(backfill: true);
    }

    private void ApplySchemaSql(bool backfill)
    {
        if (!DatabaseProviderDetector.IsPostgreSql(ObjectSpace))
            return;
        ExecuteNonQueryCommand(PersonSavedDetailsSchemaSql.EnsureColumnsPostgres, false);
        if (backfill)
            ExecuteNonQueryCommand(PersonSavedDetailsSchemaSql.BackfillLastTravelPostgres, false);
    }
}
