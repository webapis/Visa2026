using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Visa2026.Module.Services.ApplicationWorkspace;

/// <summary>
/// Restores or permanently removes the rows that belong to one application profile instance.
/// People, passports, and other shared records stay. Only the case and the rows it owns are removed.
/// </summary>
internal static class ApplicationProfileInstanceRecycleBinGraph
{
    private static readonly Regex Identifier = new("^[A-Za-z_][A-Za-z0-9_]*$", RegexOptions.CultureInvariant);

    private static readonly HashSet<string> LinkTables = new(StringComparer.OrdinalIgnoreCase)
    {
        "ApplicationProfileInstancePeople",
        "ApplicationProfileInstancePassports",
        "ApplicationProfileInstanceVisas",
        "ApplicationProfileInstanceEducations",
        "ApplicationProfileInstanceAddressesOfResidence",
        "ApplicationProfileInstanceEmployeePositionHistories",
        "ApplicationProfileInstanceEmployeeSalaries",
        "ApplicationProfileInstanceMedicalRecords",
        "ApplicationProfileInstanceWorkDuties",
        "ApplicationProfileInstanceInvitationItems",
        "ApplicationProfileInstanceWorkPermitItems",
        "ApplicationProfileInstanceBorderZoneItems",
        "ApplicationProfileInstanceTravelHistories",
    };

    public static void Restore(DbContext db, Guid instanceId)
    {
        using var transaction = db.Database.BeginTransaction();
        RestoreTable(db, "ApplicationProfileInstances", "ID", new[] { instanceId }, depth: 0);
        db.Database.ExecuteSqlRaw(
            """
            UPDATE "ApplicationProfileInstances"
            SET "RecycleBinDeletedOnUtc" = NULL
            WHERE "ID" = {0}
            """,
            instanceId);
        transaction.Commit();
    }

    public static void Purge(DbContext db, Guid instanceId)
    {
        using var transaction = db.Database.BeginTransaction();
        PurgeTable(db, "ApplicationProfileInstances", "ID", new[] { instanceId }, depth: 0);
        transaction.Commit();
    }

    private static void RestoreTable(DbContext db, string table, string keyColumn, IReadOnlyList<Guid> keys, int depth)
    {
        if (keys.Count == 0 || depth > 6)
            return;

        if (!string.Equals(table, "ApplicationProfileInstances", StringComparison.OrdinalIgnoreCase)
            && HasColumn(db, table, "GCRecord"))
        {
            ExecuteIn(
                db,
                "UPDATE \"" + Quote(table) + "\" SET \"GCRecord\" = 0 WHERE \"" + Quote(keyColumn) + "\" IN ({0}) AND COALESCE(\"GCRecord\", 0) <> 0",
                keys);
        }

        if (!HasColumn(db, table, "ID"))
            return;

        foreach (var child in ForeignKeysReferencing(db, table, "ID"))
        {
            if (!HasColumn(db, child.Table, "GCRecord") || !HasColumn(db, child.Table, "ID"))
                continue;

            var childIds = SelectIds(db, child.Table, child.Column, keys);
            RestoreTable(db, child.Table, "ID", childIds, depth + 1);
        }

        if (string.Equals(table, "ApplicationProfileInstances", StringComparison.OrdinalIgnoreCase))
        {
            ExecuteIn(db, """
                UPDATE "ApplicationProfileInstances"
                SET "GCRecord" = 0
                WHERE "ID" IN ({0})
                """, keys);
        }
    }

    private static void PurgeTable(DbContext db, string table, string keyColumn, IReadOnlyList<Guid> keys, int depth)
    {
        if (keys.Count == 0 || depth > 6)
            return;

        foreach (var child in ForeignKeysReferencing(db, table, keyColumn))
        {
            if (IsLinkTable(child.Table))
            {
                ExecuteIn(
                    db,
                    "DELETE FROM \"" + Quote(child.Table) + "\" WHERE \"" + Quote(child.Column) + "\" IN ({0})",
                    keys);
                continue;
            }

            if (string.Equals(child.Column, "OwningApplicationProfileInstanceId", StringComparison.OrdinalIgnoreCase)
                || string.Equals(child.Table, "ApplicationProfileInstances", StringComparison.OrdinalIgnoreCase))
            {
                ExecuteIn(
                    db,
                    "UPDATE \"" + Quote(child.Table) + "\" SET \"" + Quote(child.Column) + "\" = NULL WHERE \"" + Quote(child.Column) + "\" IN ({0})",
                    keys);
                continue;
            }

            if (!HasColumn(db, child.Table, "ID"))
            {
                ExecuteIn(
                    db,
                    "DELETE FROM \"" + Quote(child.Table) + "\" WHERE \"" + Quote(child.Column) + "\" IN ({0})",
                    keys);
                continue;
            }

            var childIds = SelectIds(db, child.Table, child.Column, keys);
            PurgeTable(db, child.Table, "ID", childIds, depth + 1);
        }

        if (string.Equals(table, "ApplicationProfileInstances", StringComparison.OrdinalIgnoreCase))
        {
            ExecuteIn(db, """
                DELETE FROM "ApplicationProfileInstances"
                WHERE "ID" IN ({0}) AND COALESCE("GCRecord", 0) <> 0
                """, keys);
            return;
        }

        ExecuteIn(
            db,
            "DELETE FROM \"" + Quote(table) + "\" WHERE \"" + Quote(keyColumn) + "\" IN ({0})",
            keys);
    }

    private static List<Guid> SelectIds(DbContext db, string table, string column, IReadOnlyList<Guid> keys)
    {
        var sql = $"""
            SELECT "ID" FROM "{Quote(table)}"
            WHERE "{Quote(column)}" IN ({InList(keys.Count)})
            """;
        return ReadGuids(db, sql, keys);
    }

    private static void ExecuteIn(DbContext db, string sqlWithIn, IReadOnlyList<Guid> keys)
    {
        if (keys.Count == 0)
            return;

        var sql = sqlWithIn.Replace("{0}", InList(keys.Count), StringComparison.Ordinal);
        var connection = db.Database.GetDbConnection();
        var opened = connection.State != ConnectionState.Open;
        if (opened)
            connection.Open();
        try
        {
            using var command = connection.CreateCommand();
            command.CommandText = sql;
            command.Transaction = db.Database.CurrentTransaction?.GetDbTransaction();
            for (var i = 0; i < keys.Count; i++)
            {
                var parameter = command.CreateParameter();
                parameter.ParameterName = "p" + i.ToString(CultureInfo.InvariantCulture);
                parameter.Value = keys[i];
                command.Parameters.Add(parameter);
            }

            command.ExecuteNonQuery();
        }
        finally
        {
            if (opened)
                connection.Close();
        }
    }

    private static List<Guid> ReadGuids(DbContext db, string sql, IReadOnlyList<Guid> keys)
    {
        var found = new List<Guid>();
        var connection = db.Database.GetDbConnection();
        var opened = connection.State != ConnectionState.Open;
        if (opened)
            connection.Open();
        try
        {
            using var command = connection.CreateCommand();
            command.CommandText = sql;
            command.Transaction = db.Database.CurrentTransaction?.GetDbTransaction();
            for (var i = 0; i < keys.Count; i++)
            {
                var parameter = command.CreateParameter();
                parameter.ParameterName = "p" + i.ToString(CultureInfo.InvariantCulture);
                parameter.Value = keys[i];
                command.Parameters.Add(parameter);
            }

            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                if (!reader.IsDBNull(0))
                    found.Add(reader.GetGuid(0));
            }
        }
        finally
        {
            if (opened)
                connection.Close();
        }

        return found;
    }

    private readonly record struct Fk(string Table, string Column);

    private static List<Fk> ForeignKeysReferencing(DbContext db, string table, string column)
    {
        const string sql = """
            SELECT DISTINCT kcu.table_name, kcu.column_name
            FROM information_schema.table_constraints tc
            JOIN information_schema.key_column_usage kcu
              ON tc.constraint_name = kcu.constraint_name
             AND tc.table_schema = kcu.table_schema
            JOIN information_schema.constraint_column_usage ccu
              ON ccu.constraint_name = tc.constraint_name
             AND ccu.table_schema = tc.table_schema
            WHERE tc.constraint_type = 'FOREIGN KEY'
              AND tc.table_schema = 'public'
              AND ccu.table_name = @p0
              AND ccu.column_name = @p1
            """;

        var found = new List<Fk>();
        var connection = db.Database.GetDbConnection();
        var opened = connection.State != ConnectionState.Open;
        if (opened)
            connection.Open();
        try
        {
            using var command = connection.CreateCommand();
            command.CommandText = sql;
            command.Transaction = db.Database.CurrentTransaction?.GetDbTransaction();
            var parent = command.CreateParameter();
            parent.ParameterName = "p0";
            parent.Value = table;
            command.Parameters.Add(parent);
            var parentColumn = command.CreateParameter();
            parentColumn.ParameterName = "p1";
            parentColumn.Value = column;
            command.Parameters.Add(parentColumn);
            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                var childTable = reader.GetString(0);
                var childColumn = reader.GetString(1);
                if (Identifier.IsMatch(childTable) && Identifier.IsMatch(childColumn))
                    found.Add(new Fk(childTable, childColumn));
            }
        }
        finally
        {
            if (opened)
                connection.Close();
        }

        return found;
    }

    private static bool HasColumn(DbContext db, string table, string column)
    {
        const string sql = """
            SELECT 1
            FROM information_schema.columns
            WHERE table_schema = 'public'
              AND table_name = @p0
              AND column_name = @p1
            LIMIT 1
            """;
        var connection = db.Database.GetDbConnection();
        var opened = connection.State != ConnectionState.Open;
        if (opened)
            connection.Open();
        try
        {
            using var command = connection.CreateCommand();
            command.CommandText = sql;
            command.Transaction = db.Database.CurrentTransaction?.GetDbTransaction();
            var tableParameter = command.CreateParameter();
            tableParameter.ParameterName = "p0";
            tableParameter.Value = table;
            command.Parameters.Add(tableParameter);
            var columnParameter = command.CreateParameter();
            columnParameter.ParameterName = "p1";
            columnParameter.Value = column;
            command.Parameters.Add(columnParameter);
            var result = command.ExecuteScalar();
            return result != null && result != DBNull.Value;
        }
        finally
        {
            if (opened)
                connection.Close();
        }
    }

    private static bool IsLinkTable(string table) => LinkTables.Contains(table);

    private static string Quote(string identifier)
    {
        if (!Identifier.IsMatch(identifier))
            throw new InvalidOperationException("Unexpected database identifier.");
        return identifier;
    }

    private static string InList(int count)
    {
        var parts = new string[count];
        for (var i = 0; i < count; i++)
            parts[i] = "@p" + i.ToString(CultureInfo.InvariantCulture);
        return string.Join(", ", parts);
    }
}
