using Npgsql;

namespace Visa2026.Module.DatabaseUpdate;

/// <summary>
/// Idempotent PostgreSQL columns for the Document copies photo count and size
/// (<see cref="BusinessObjects.PdfGenerationBatch.PhotoCopiesPerPerson"/>, <see cref="BusinessObjects.PdfGenerationBatch.PhotoSizeCode"/>).
/// Host-start heal when ModuleUpdater is skipped (ModuleInfo already current).
/// </summary>
public static class PdfGenerationBatchPhotoCopiesSchemaSql
{
    internal const string EnsureColumnsPostgres = """
        DO $$
        BEGIN
          IF to_regclass('public."PdfGenerationBatches"') IS NULL THEN
            RETURN;
          END IF;

          IF NOT EXISTS (
            SELECT 1 FROM information_schema.columns
            WHERE table_schema = 'public' AND table_name = 'PdfGenerationBatches' AND column_name = 'PhotoCopiesPerPerson')
          THEN
            ALTER TABLE "PdfGenerationBatches" ADD COLUMN "PhotoCopiesPerPerson" integer NOT NULL DEFAULT 1;
          END IF;

          IF NOT EXISTS (
            SELECT 1 FROM information_schema.columns
            WHERE table_schema = 'public' AND table_name = 'PdfGenerationBatches' AND column_name = 'PhotoSizeCode')
          THEN
            ALTER TABLE "PdfGenerationBatches" ADD COLUMN "PhotoSizeCode" integer NOT NULL DEFAULT 0;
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