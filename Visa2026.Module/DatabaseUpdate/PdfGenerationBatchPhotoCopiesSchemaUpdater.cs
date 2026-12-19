using System;
using DevExpress.ExpressApp;
using DevExpress.ExpressApp.Updating;

namespace Visa2026.Module.DatabaseUpdate;

/// <summary>
/// Ensures <see cref="BusinessObjects.PdfGenerationBatch.PhotoCopiesPerPerson"/> exists before EF queries the batch.
/// </summary>
public sealed class PdfGenerationBatchPhotoCopiesSchemaUpdater : ModuleUpdater
{
    public PdfGenerationBatchPhotoCopiesSchemaUpdater(IObjectSpace objectSpace, Version currentDBVersion)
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
            ExecuteNonQueryCommand(PdfGenerationBatchPhotoCopiesSchemaSql.EnsureColumnsPostgres, false);
    }
}