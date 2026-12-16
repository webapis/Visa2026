using Npgsql;

namespace Visa2026.Module.DatabaseUpdate;

/// <summary>
/// Idempotent PostgreSQL DDL for <see cref="BusinessObjects.EmployeeSearchFavoriteSettings"/>.
/// </summary>
public static class EmployeeSearchFavoriteSettingsSchemaSql
{
    internal const string EnsureTablePostgres = """
        DO $$
        BEGIN
          IF to_regclass('public."EmployeeSearchFavoriteSettings"') IS NULL THEN
            CREATE TABLE "EmployeeSearchFavoriteSettings" (
              "ID" uuid NOT NULL CONSTRAINT "PK_EmployeeSearchFavoriteSettings" PRIMARY KEY,
              "FavoritesJson" text NOT NULL DEFAULT '[]',
              "GCRecord" integer NOT NULL DEFAULT 0,
              "OptimisticLockField" integer NOT NULL DEFAULT 0
            );
          END IF;

          UPDATE "EmployeeSearchFavoriteSettings" SET "GCRecord" = 0 WHERE "GCRecord" IS NULL;
          UPDATE "EmployeeSearchFavoriteSettings" SET "OptimisticLockField" = 0 WHERE "OptimisticLockField" IS NULL;
          UPDATE "EmployeeSearchFavoriteSettings" SET "FavoritesJson" = '[]' WHERE "FavoritesJson" IS NULL;

          ALTER TABLE "EmployeeSearchFavoriteSettings"
            ALTER COLUMN "GCRecord" SET DEFAULT 0,
            ALTER COLUMN "GCRecord" SET NOT NULL,
            ALTER COLUMN "OptimisticLockField" SET DEFAULT 0,
            ALTER COLUMN "OptimisticLockField" SET NOT NULL,
            ALTER COLUMN "FavoritesJson" SET DEFAULT '[]',
            ALTER COLUMN "FavoritesJson" SET NOT NULL;
        END $$;
        """;

    public static void ApplyIfMissing(string connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString)
            || !DatabaseProviderDetector.IsPostgreSql(connectionString))
            return;

        if (!PostgresRelationExists.All(connectionString, "People"))
            return;

        var cleaned = DatabaseProviderDetector.StripEfCoreProvider(connectionString);
        using var connection = new NpgsqlConnection(cleaned);
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = EnsureTablePostgres;
        command.ExecuteNonQuery();
    }
}
