using Npgsql;

namespace Visa2026.Module.DatabaseUpdate;

/// <summary>
/// Idempotent PostgreSQL columns for the Document copies photo count and size
/// (<see cref="BusinessObjects.PdfGenerationBatch.PhotoCopiesPerPerson"/>, <see cref="BusinessObjects.PdfGenerationBatch.PhotoWidthMm"/>, <see cref="BusinessObjects.PdfGenerationBatch.PhotoHeightMm"/>).
/// Host-start heal when ModuleUpdater is skipped (ModuleInfo already current).
/// </summary>
public static class PdfGenerationBatchPhotoCopiesSchemaSql
{
    internal const string EnsureColumnsPostgres = """
        DO $$
        DECLARE
          added_size boolean := false;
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

          IF NOT EXISTS (
            SELECT 1 FROM information_schema.columns
            WHERE table_schema = 'public' AND table_name = 'PdfGenerationBatches' AND column_name = 'PhotoWidthMm')
          THEN
            ALTER TABLE "PdfGenerationBatches" ADD COLUMN "PhotoWidthMm" integer NOT NULL DEFAULT 30;
            added_size := true;
          END IF;

          IF NOT EXISTS (
            SELECT 1 FROM information_schema.columns
            WHERE table_schema = 'public' AND table_name = 'PdfGenerationBatches' AND column_name = 'PhotoHeightMm')
          THEN
            ALTER TABLE "PdfGenerationBatches" ADD COLUMN "PhotoHeightMm" integer NOT NULL DEFAULT 40;
            added_size := true;
          END IF;

          IF added_size THEN
            UPDATE "PdfGenerationBatches" SET
              "PhotoWidthMm" = CASE "PhotoSizeCode"
                WHEN 1 THEN 35 WHEN 2 THEN 40 WHEN 3 THEN 20 WHEN 4 THEN 50
                WHEN 5 THEN 50 WHEN 6 THEN 60 WHEN 7 THEN 90 WHEN 8 THEN 100
                ELSE 30 END,
              "PhotoHeightMm" = CASE "PhotoSizeCode"
                WHEN 1 THEN 45 WHEN 2 THEN 60 WHEN 3 THEN 30 WHEN 4 THEN 50
                WHEN 5 THEN 70 WHEN 6 THEN 80 WHEN 7 THEN 130 WHEN 8 THEN 150
                ELSE 40 END;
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