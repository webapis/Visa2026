using Npgsql;

namespace Visa2026.Module.DatabaseUpdate;

/// <summary>
/// Idempotent index for Bulk Address and Travel list population:
/// live visas with an expiration date, filtered by ExpirationDate.
/// </summary>
public static class VisaListQueryIndexesSchemaSql
{
    internal const string EnsureIndexesPostgres = """
        DO $$
        BEGIN
          IF to_regclass('public."Visas"') IS NULL THEN
            RETURN;
          END IF;

          IF NOT EXISTS (
            SELECT 1 FROM pg_indexes
            WHERE schemaname = 'public'
              AND indexname = 'IX_Visas_ExpirationDate_Live') THEN
            CREATE INDEX "IX_Visas_ExpirationDate_Live"
                ON "Visas" ("ExpirationDate")
                WHERE "ExpirationDate" IS NOT NULL AND "GCRecord" = 0;
          END IF;
        END $$;
        """;

    /// <summary>Host-start heal when ModuleUpdater is skipped (ModuleInfo already current).</summary>
    public static void ApplyIfMissing(string connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
            return;

        var cleaned = DatabaseProviderDetector.StripEfCoreProvider(connectionString);
        if (!DatabaseProviderDetector.IsPostgreSql(connectionString))
            return;

        using var connection = new NpgsqlConnection(cleaned);
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = EnsureIndexesPostgres;
        command.ExecuteNonQuery();
    }
}