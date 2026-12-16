using Npgsql;

namespace Visa2026.Module.DatabaseUpdate;

/// <summary>
/// Idempotent PostgreSQL for <see cref="BusinessObjects.PositionPurpose"/>.
/// Host-start heal when ModuleUpdater is skipped (ModuleInfo already current).
/// </summary>
public static class PositionPurposeSchemaSql
{
    internal const string EnsureTablePostgres = """
        DO $$
        BEGIN
          IF to_regclass('public."Positions"') IS NULL THEN
            RETURN;
          END IF;

          IF to_regclass('public."PositionPurposes"') IS NULL THEN
            CREATE TABLE "PositionPurposes" (
              "ID" uuid NOT NULL,
              "GCRecord" integer NOT NULL DEFAULT 0,
              "OptimisticLockField" integer NOT NULL DEFAULT 0,
              "PositionId" uuid NOT NULL,
              "TextKey" character varying(450) NOT NULL DEFAULT '',
              "Description" text NULL,
              "UseCount" integer NOT NULL DEFAULT 1,
              "UsedAtUtc" timestamp without time zone NOT NULL DEFAULT TIMESTAMP '0001-01-01 00:00:00',
              CONSTRAINT "PK_PositionPurposes" PRIMARY KEY ("ID"),
              CONSTRAINT "FK_PositionPurposes_Positions_PositionId"
                  FOREIGN KEY ("PositionId") REFERENCES "Positions" ("ID") ON DELETE CASCADE
            );
          END IF;

          IF to_regclass('public."PositionPurposes"') IS NULL THEN
            RETURN;
          END IF;

          UPDATE "PositionPurposes" SET "GCRecord" = 0 WHERE "GCRecord" IS NULL;
          UPDATE "PositionPurposes" SET "OptimisticLockField" = 0 WHERE "OptimisticLockField" IS NULL;

          ALTER TABLE "PositionPurposes"
            ALTER COLUMN "GCRecord" SET DEFAULT 0,
            ALTER COLUMN "GCRecord" SET NOT NULL,
            ALTER COLUMN "OptimisticLockField" SET DEFAULT 0,
            ALTER COLUMN "OptimisticLockField" SET NOT NULL;

          DROP INDEX IF EXISTS "IX_PositionPurposes_Position_Text";
          CREATE UNIQUE INDEX "IX_PositionPurposes_Position_Text"
            ON "PositionPurposes" ("PositionId", "TextKey")
            WHERE "GCRecord" = 0;
        END $$;
        """;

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
        command.CommandText = EnsureTablePostgres;
        command.ExecuteNonQuery();
    }
}