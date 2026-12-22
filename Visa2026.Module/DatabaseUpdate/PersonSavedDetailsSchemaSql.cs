using Npgsql;

namespace Visa2026.Module.DatabaseUpdate;

/// <summary>
/// Idempotent PostgreSQL for the reusable person details saved from Linked Records:
/// <see cref="BusinessObjects.Person.Address1Text"/>, <see cref="BusinessObjects.Person.WorkPermitLocationText"/>,
/// <see cref="BusinessObjects.Person.BorderZoneLocationText"/>, <see cref="BusinessObjects.Person.PreviousSurname"/>,
/// and last country travel snapshot fields.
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

          IF NOT EXISTS (
            SELECT 1 FROM information_schema.columns
            WHERE table_schema = 'public' AND table_name = 'People' AND column_name = 'LastTravelDate')
          THEN
            ALTER TABLE "People" ADD COLUMN "LastTravelDate" timestamp without time zone NULL;
          END IF;

          IF NOT EXISTS (
            SELECT 1 FROM information_schema.columns
            WHERE table_schema = 'public' AND table_name = 'People' AND column_name = 'LastTravelMovement')
          THEN
            ALTER TABLE "People" ADD COLUMN "LastTravelMovement" integer NULL;
          END IF;

          IF NOT EXISTS (
            SELECT 1 FROM information_schema.columns
            WHERE table_schema = 'public' AND table_name = 'People' AND column_name = 'LastTravelCustomsText')
          THEN
            ALTER TABLE "People" ADD COLUMN "LastTravelCustomsText" character varying(200) NULL;
          END IF;

          IF NOT EXISTS (
            SELECT 1 FROM information_schema.columns
            WHERE table_schema = 'public' AND table_name = 'People' AND column_name = 'LastTravelReason')
          THEN
            ALTER TABLE "People" ADD COLUMN "LastTravelReason" character varying(500) NULL;
          END IF;
        END $$;
        """;

    internal const string BackfillLastTravelPostgres = """
        DO $$
        BEGIN
          IF to_regclass('public."People"') IS NULL
             OR to_regclass('public."TravelHistories"') IS NULL
             OR to_regclass('public."CheckPoints"') IS NULL THEN
            RETURN;
          END IF;

          UPDATE "People" AS p
          SET
            "LastTravelDate" = src."TravelDate",
            "LastTravelMovement" = src."MovementType",
            "LastTravelCustomsText" = NULLIF(BTRIM(COALESCE(cp."NameTm", cp."Name", '')), ''),
            "LastTravelReason" = NULLIF(BTRIM(COALESCE(src."Notes", '')), '')
          FROM (
            SELECT DISTINCT ON (th."PersonID")
              th."PersonID",
              th."TravelDate",
              th."MovementType",
              th."CheckPointID",
              th."Notes"
            FROM "TravelHistories" AS th
            WHERE th."GCRecord" IS NULL
              AND th."PersonID" IS NOT NULL
              AND th."TravelType" = 1
              AND th."MovementType" IN (0, 1)
            ORDER BY th."PersonID", th."TravelDate" DESC, th."ID" DESC
          ) AS src
          LEFT JOIN "CheckPoints" AS cp ON cp."ID" = src."CheckPointID"
          WHERE p."ID" = src."PersonID"
            AND p."LastTravelDate" IS NULL;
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
        command.CommandText = BackfillLastTravelPostgres;
        command.ExecuteNonQuery();
    }
}
