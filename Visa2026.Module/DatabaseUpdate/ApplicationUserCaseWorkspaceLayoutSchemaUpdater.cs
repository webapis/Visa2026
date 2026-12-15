using System;
using DevExpress.ExpressApp;
using DevExpress.ExpressApp.Updating;

namespace Visa2026.Module.DatabaseUpdate;

/// <summary>
/// Ensures <see cref="BusinessObjects.ApplicationUser.PreferredCaseWorkspaceLayout"/> exists (PostgreSQL)
/// and default-role self-write permission.
/// </summary>
public sealed class ApplicationUserCaseWorkspaceLayoutSchemaUpdater : ModuleUpdater
{
    public ApplicationUserCaseWorkspaceLayoutSchemaUpdater(IObjectSpace objectSpace, Version currentDBVersion)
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
        ApplicationUserCaseWorkspaceLayoutPermissions.EnsureDefaultRoleSelfWrite(ObjectSpace);
    }

    void ApplySchemaSql()
    {
        if (DatabaseProviderDetector.IsPostgreSql(ObjectSpace))
            ExecuteNonQueryCommand(ApplicationUserCaseWorkspaceLayoutSchemaSql.EnsureColumnPostgres, false);
    }
}