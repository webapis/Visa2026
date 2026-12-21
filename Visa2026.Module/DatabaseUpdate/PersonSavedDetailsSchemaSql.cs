using Npgsql;

namespace Visa2026.Module.DatabaseUpdate;

/// <summary>
/// Idempotent PostgreSQL for the reusable person details saved from Linked Records:
/// <see cref="BusinessObjects.Person.Address1Text"/>, <see cref="BusinessObjects.Person.WorkPermitLocationText"/>,
/// <see cref="BusinessObjects.Person.BorderZoneLocationText"/>, and <see cref="BusinessObjects.Person.PreviousSurname"/>.
/// Host-start heal when ModuleUpdater is skipped (ModuleInfo already current).
/// </summary>
public static class PersonSavedDetailsSchemaSql
{
    internal const string EnsureColumnsPostgres = """
        DO $$
        BEGIN
          IF to_regclass('public."People"') IS NULL THEN
            RETURN;
          END IF;

          IF NOT EXISTS (
            SELECT 1 FROM information_schema.columns
            WHERE table_schema = 'public' AND table_name = 'People' AND column_name = 'Address1Text')
          THEN
            ALTER TABLE "People" ADD COLUMN "Address1Text" character varying(500) NULL;
          END IF;

          IF NOT EXISTS (
            SELECT 1 FROM information_schema.columns
            WHERE table_schema = 'public' AND table_name = 'People' AND column_name = 'WorkPermitLocationText')
          THEN
            ALTER TABLE "People" ADD COLUMN "WorkPermitLocationText" character varying(500) NULL;
          END IF;

          IF NOT EXISTS (
            SELECT 1 FROM information_schema.columns
            WHERE table_schema = 'public' AND table_name = 'People' AND column_name = 'BorderZoneLocationText')
          THEN
            ALTER TABLE "People" ADD COLUMN "BorderZoneLocationText" character varying(500) NULL;
          END IF;

          IF NOT EXISTS (
            SELECT 1 FROM information_schema.columns
            WHERE table_schema = 'public' AND table_name = 'People' AND column_name = 'PreviousSurname')
          THEN
            ALTER TABLE "People" ADD COLUMN "PreviousSurname" character varying(100) NULL;
          END IF;

          IF NOT EXISTS (
            SELECT 1 FROM information_schema.columns
            WHERE table_schema = 'public' AND table_name = 'People' AND column_name = 'UnderageParentInformation')
          THEN
            ALTER TABLE "People" ADD COLUMN "UnderageParentInformation" character varying(500) NULL;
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
