using System;
using DevExpress.ExpressApp;
using DevExpress.ExpressApp.Updating;

namespace Visa2026.Module.DatabaseUpdate;

/// <summary>
/// Ensures <see cref="BusinessObjects.Passport.IsCancelled"/> and <see cref="BusinessObjects.Passport.Notes"/> exist
/// before workspace queries load passports.
/// </summary>
public sealed class PassportCancellationSchemaUpdater : ModuleUpdater
{
    public PassportCancellationSchemaUpdater(IObjectSpace objectSpace, Version currentDBVersion)
        : base(objectSpace, currentDBVersion)
    {
    }

    public override void UpdateDatabaseBeforeUpdateSchema()
    {
        base.UpdateDatabaseBeforeUpdateSchema();
        ApplySchemaSql();
    }

    public override void UpdateDatabaseAfterUpdateSchema()
    {
        base.UpdateDatabaseAfterUpdateSchema();
        ApplySchemaSql();
    }

    private void ApplySchemaSql()
    {
        if (DatabaseProviderDetector.IsPostgreSql(ObjectSpace))
            ExecuteNonQueryCommand(PassportCancellationSchemaSql.EnsureColumnsPostgres, false);
        else
            ExecuteNonQueryCommand(PassportCancellationSchemaSql.EnsureColumnsSqlServer, false);
    }
}
