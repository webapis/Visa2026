using System;
using Microsoft.Data.SqlClient;
using Npgsql;

namespace Visa2026.Module.DatabaseUpdate;

/// <summary>
/// Idempotent SQL for <see cref="BusinessObjects.Passport.IsCancelled"/> and <see cref="BusinessObjects.Passport.Notes"/>.
/// Host-start heal when ModuleUpdater is skipped (ModuleInfo already current).
/// </summary>
public static class PassportCancellationSchemaSql
{
    internal const string EnsureColumnsSqlServer = """
        IF OBJECT_ID(N'dbo.Passports', N'U') IS NULL
            RETURN;

        IF COL_LENGTH(N'dbo.Passports', N'IsCancelled') IS NULL
            ALTER TABLE dbo.Passports ADD IsCancelled bit NOT NULL
                CONSTRAINT DF_Passports_IsCancelled DEFAULT (0);

        IF COL_LENGTH(N'dbo.Passports', N'Notes') IS NULL
            ALTER TABLE dbo.Passports ADD Notes nvarchar(max) NULL;
        """;

    internal const string EnsureColumnsPostgres = """
        DO $$
        BEGIN
          IF to_regclass('public."Passports"') IS NULL THEN
            RETURN;
          END IF;

          IF NOT EXISTS (
            SELECT 1 FROM information_schema.columns
            WHERE table_schema = 'public' AND table_name = 'Passports' AND column_name = 'IsCancelled')
          THEN
            ALTER TABLE "Passports" ADD COLUMN "IsCancelled" boolean NOT NULL DEFAULT false;
          END IF;

          IF NOT EXISTS (
            SELECT 1 FROM information_schema.columns
            WHERE table_schema = 'public' AND table_name = 'Passports' AND column_name = 'Notes')
          THEN
            ALTER TABLE "Passports" ADD COLUMN "Notes" text NULL;
          END IF;
        END $$;
        """;

    /// <summary>Host-start heal when ModuleUpdater is skipped (ModuleInfo already current).</summary>
    public static void ApplyIfMissing(string connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
            return;

        var cleaned = DatabaseProviderDetector.StripEfCoreProvider(connectionString);
        if (DatabaseProviderDetector.IsPostgreSql(connectionString))
        {
            using var connection = new NpgsqlConnection(cleaned);
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = EnsureColumnsPostgres;
            command.ExecuteNonQuery();
            return;
        }

        using var sqlConnection = new SqlConnection(cleaned);
        sqlConnection.Open();
        using var sqlCommand = sqlConnection.CreateCommand();
        sqlCommand.CommandText = EnsureColumnsSqlServer;
        sqlCommand.ExecuteNonQuery();
    }
}
