namespace Visa2026.Module.DatabaseUpdate;

using Npgsql;

/// <summary>
/// Idempotent PostgreSQL SQL for <see cref="BusinessObjects.ApplicationUser.PreferredCaseWorkspaceLayout"/>.
/// </summary>
public static class ApplicationUserCaseWorkspaceLayoutSchemaSql
{
    public const string EnsureColumnPostgres = """
        DO $$
        BEGIN
          IF to_regclass('public."PermissionPolicyUser"') IS NOT NULL THEN
            ALTER TABLE "PermissionPolicyUser" ADD COLUMN IF NOT EXISTS "PreferredCaseWorkspaceLayout" character varying(16) NULL;
          END IF;
        END $$;
        """;

    public static void ApplyIfMissing(string connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString) || !DatabaseProviderDetector.IsPostgreSql(connectionString))
            return;

        if (!PostgresRelationExists.All(connectionString, "People"))
            return;

        using var connection = new NpgsqlConnection(DatabaseProviderDetector.StripEfCoreProvider(connectionString));
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = EnsureColumnPostgres;
        command.ExecuteNonQuery();
    }
}