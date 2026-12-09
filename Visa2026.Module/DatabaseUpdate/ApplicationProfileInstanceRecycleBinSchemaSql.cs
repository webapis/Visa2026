using System.Data.Common;
using Microsoft.Data.SqlClient;
using Npgsql;

namespace Visa2026.Module.DatabaseUpdate;

/// <summary>Idempotent SQL for <see cref="BusinessObjects.ApplicationProfileInstance.RecycleBinDeletedOnUtc"/>.</summary>
public static class ApplicationProfileInstanceRecycleBinSchemaSql
{
    internal const string EnsureColumnPostgres = """
        DO $$
        BEGIN
          IF to_regclass('public."ApplicationProfileInstances"') IS NULL THEN
            RETURN;
          END IF;

          ALTER TABLE "ApplicationProfileInstances" ADD COLUMN IF NOT EXISTS "RecycleBinDeletedOnUtc" timestamp with time zone NULL;
        END $$;
        """;

    internal const string EnsureColumnSqlServer = """
        IF OBJECT_ID(N'dbo.ApplicationProfileInstances', N'U') IS NOT NULL
           AND COL_LENGTH(N'dbo.ApplicationProfileInstances', N'RecycleBinDeletedOnUtc') IS NULL
            ALTER TABLE dbo.ApplicationProfileInstances ADD RecycleBinDeletedOnUtc datetime2 NULL;
        """;

    public static void ApplyIfMissing(string connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
            return;

        if (DatabaseProviderDetector.IsPostgreSql(connectionString))
        {
            var cleaned = DatabaseProviderDetector.StripEfCoreProvider(connectionString);
            using var connection = new NpgsqlConnection(cleaned);
            connection.Open();
            Execute(connection, EnsureColumnPostgres);
            return;
        }

        using var sqlConnection = new SqlConnection(DatabaseProviderDetector.StripEfCoreProvider(connectionString));
        sqlConnection.Open();
        Execute(sqlConnection, EnsureColumnSqlServer);
    }

    private static void Execute(DbConnection connection, string sql)
    {
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }
}
