using Npgsql;

namespace Visa2026.Module.DatabaseUpdate;

/// <summary>
/// Idempotent PostgreSQL column for <see cref="BusinessObjects.Person.EmploymentCertificate"/>.
/// Host-start heal when ModuleUpdater is skipped (ModuleInfo already current).
/// </summary>
public static class PersonEmploymentCertificateSchemaSql
{
    internal const string EnsureColumnsPostgres = """
        DO $$
        BEGIN
          IF to_regclass('public."People"') IS NULL THEN
            RETURN;
          END IF;

          IF NOT EXISTS (
            SELECT 1 FROM information_schema.columns
            WHERE table_schema = 'public' AND table_name = 'People' AND column_name = 'EmploymentCertificateID')
          THEN
            ALTER TABLE "People" ADD COLUMN "EmploymentCertificateID" uuid NULL;
          END IF;

          IF NOT EXISTS (
            SELECT 1 FROM pg_indexes
            WHERE schemaname = 'public' AND tablename = 'People' AND indexname = 'IX_People_EmploymentCertificateID')
          THEN
            CREATE INDEX "IX_People_EmploymentCertificateID" ON "People" ("EmploymentCertificateID");
          END IF;

          IF to_regclass('public."FileData"') IS NOT NULL
             AND NOT EXISTS (
               SELECT 1 FROM pg_constraint
               WHERE conname = 'FK_People_FileData_EmploymentCertificateID')
          THEN
            ALTER TABLE "People"
              ADD CONSTRAINT "FK_People_FileData_EmploymentCertificateID"
              FOREIGN KEY ("EmploymentCertificateID") REFERENCES "FileData"("ID");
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