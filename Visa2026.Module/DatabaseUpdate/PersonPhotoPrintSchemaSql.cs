using Npgsql;

namespace Visa2026.Module.DatabaseUpdate;

/// <summary>
/// Idempotent PostgreSQL column for the print-quality 3×4 crop
/// <see cref="BusinessObjects.Person.PhotoPrint"/>.
/// Host-start heal when ModuleUpdater is skipped (ModuleInfo already current).
/// </summary>
public static class PersonPhotoPrintSchemaSql
{
    internal const string EnsureColumnsPostgres = """
        DO $$
        BEGIN
          IF to_regclass('public."People"') IS NULL THEN
            RETURN;
          END IF;

          IF NOT EXISTS (
            SELECT 1 FROM information_schema.columns
            WHERE table_schema = 'public' AND table_name = 'People' AND column_name = 'PhotoPrint')
          THEN
            ALTER TABLE "People" ADD COLUMN "PhotoPrint" bytea NULL;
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
        command.CommandText = EnsureColumnsPostgres;
        command.ExecuteNonQuery();
    }
}
