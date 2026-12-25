using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.Data.SqlClient;
using Npgsql;
using Visa2026.Module.DatabaseUpdate;
using Bo = Visa2026.Module.BusinessObjects;

namespace Visa2026.DataImporter.Legacy.Visa2014;

internal sealed class Visa2014PersonPhotoReplaceResult
{
    public int InScope { get; init; }
    public int Mapped { get; init; }
    public int CropMatches { get; init; }
    public int WouldFillMissing { get; init; }
    public int WouldReplace { get; init; }
    public int Patched { get; init; }
    public int SkippedNoBlob { get; init; }
    public int SkippedOfficerPhoto { get; init; }
    public int SkippedNoMap { get; init; }
    public int SkippedOutOfScope { get; init; }
    public int Failed { get; init; }
    public IReadOnlyList<string> Errors { get; init; } = [];
    public IReadOnlyList<string> OfficerSkipLines { get; init; } = [];
    public IReadOnlyList<string> SampleReplaceLines { get; init; } = [];
}

/// <summary>
/// One-time production Photo replace for active employees and family members.
/// Daily catch-up stays fill-missing-only.
/// </summary>
internal static class Visa2014PersonPhotoReplace
{
    private const int MaxPhotoBytes = 16 * 1024 * 1024;

    public static async Task<Visa2014PersonPhotoReplaceResult> RunAsync(
        IVisa2014ImportTarget target,
        string legacyConnectionString,
        string idMapPath,
        string targetConnection,
        int? maxRows,
        bool dryRun,
        bool verbose)
    {
        if (!File.Exists(idMapPath))
            throw new FileNotFoundException("Person id-map not found. Run --rebuild-visa2014-id-maps first.", idMapPath);
        if (string.IsNullOrWhiteSpace(targetConnection))
            throw new InvalidOperationException("--replace-changed-photos requires --target-connection.");

        var idMap = LoadIdMap(idMapPath);
        var legacyInScope = LoadLegacyInScope(legacyConnectionString);
        var targetPeople = await LoadTargetPeopleAsync(targetConnection);
        var officerSkip = await LoadOfficerChangedPhotoIdsAsync(targetConnection);

        Console.WriteLine($"INF Legacy active employees/family in scope: {legacyInScope.Count}");
        Console.WriteLine($"INF Production officer Photo edits kept: {officerSkip.Count}");

        var officerLines = new List<string>();
        foreach (var row in officerSkip.Values.OrderBy(r => r.LastName).ThenBy(r => r.FirstName))
        {
            var line = $"{row.Id}  {row.FirstName} {row.LastName}  last Photo ObjectChanged {row.ModifiedOn:yyyy-MM-dd HH:mm}";
            officerLines.Add(line);
            Console.WriteLine($"INF Skip officer photo: {line}");
        }

        var errors = new List<string>();
        var samples = new List<string>();
        int inScope = 0, mapped = 0, cropMatches = 0, wouldFill = 0, wouldReplace = 0, patched = 0;
        int skippedNoBlob = 0, skippedOfficer = 0, skippedNoMap = 0, skippedOutOfScope = 0, failed = 0;

        foreach (var legacyOid in legacyInScope)
        {
            inScope++;
            if (!idMap.TryGetValue(legacyOid, out var targetId))
            {
                skippedNoMap++;
                continue;
            }

            if (!targetPeople.TryGetValue(targetId, out var person) || person.IsArchived || person.PersonRole > 1)
            {
                skippedOutOfScope++;
                continue;
            }

            mapped++;
            if (officerSkip.ContainsKey(targetId))
            {
                skippedOfficer++;
                continue;
            }

            if (maxRows is > 0 && (wouldFill + wouldReplace + patched) >= maxRows.Value)
                break;

            byte[]? legacyPhoto;
            try
            {
                legacyPhoto = ReadLegacyPhoto(legacyConnectionString, legacyOid);
            }
            catch (Exception ex)
            {
                failed++;
                errors.Add($"{legacyOid}: SQL read failed — {ex.Message}");
                continue;
            }

            if (legacyPhoto == null || legacyPhoto.Length == 0)
            {
                skippedNoBlob++;
                continue;
            }

            if (legacyPhoto.Length > MaxPhotoBytes)
            {
                failed++;
                errors.Add($"{legacyOid}: Photo {legacyPhoto.Length} bytes exceeds limit ({MaxPhotoBytes}).");
                continue;
            }

            byte[] crop;
            try
            {
                crop = Bo.Person.CreateMailMergePhoto(legacyPhoto);
            }
            catch (Exception ex)
            {
                failed++;
                errors.Add($"{legacyOid}: crop failed — {ex.Message}");
                continue;
            }

            var cropHash = Sha256Hex(crop);
            var missing = person.PhotoLength <= 0 || string.IsNullOrEmpty(person.PhotoSha256);
            var sameHash = !missing && string.Equals(person.PhotoSha256, cropHash, StringComparison.OrdinalIgnoreCase);
            var samePixels = sameHash;
            byte[]? storedPhoto = null;
            if (!missing && !sameHash)
            {
                storedPhoto = await ReadTargetPhotoAsync(targetConnection, targetId);
                samePixels = Bo.Person.MailMergePhotosMatch(storedPhoto, crop);
            }

            if (samePixels)
            {
                cropMatches++;
                continue;
            }

            var role = person.PersonRole == 0 ? "Employee" : "FamilyMember";
            var action = missing ? "FILL" : "REPLACE";
            if (missing)
                wouldFill++;
            else
                wouldReplace++;

            if (samples.Count < 15)
            {
                samples.Add(
                    $"{action} legacy {legacyOid} -> {targetId}  {role}  " +
                    $"legacyBytes={legacyPhoto.Length} storedBytes={person.PhotoLength} cropBytes={crop.Length}");
            }

            if (dryRun)
            {
                if (verbose)
                    Console.WriteLine($"DRY RUN: {action} Person {targetId} ← legacy {legacyOid}");
                continue;
            }

            try
            {
                await target.UpdateAsync(typeof(Bo.Person), targetId, new Dictionary<string, object?>
                {
                    ["Photo"] = legacyPhoto,
                });
                patched++;
                if (verbose)
                    Console.WriteLine($"  PATCH Person {targetId} ← legacy {legacyOid} ({legacyPhoto.Length} bytes)");
            }
            catch (Exception ex)
            {
                failed++;
                errors.Add($"{legacyOid}: {ex.Message}");
            }
        }

        if (!dryRun)
            await target.FlushAsync();

        return new Visa2014PersonPhotoReplaceResult
        {
            InScope = inScope,
            Mapped = mapped,
            CropMatches = cropMatches,
            WouldFillMissing = wouldFill,
            WouldReplace = wouldReplace,
            Patched = dryRun ? wouldFill + wouldReplace : patched,
            SkippedNoBlob = skippedNoBlob,
            SkippedOfficerPhoto = skippedOfficer,
            SkippedNoMap = skippedNoMap,
            SkippedOutOfScope = skippedOutOfScope,
            Failed = failed,
            Errors = errors,
            OfficerSkipLines = officerLines,
            SampleReplaceLines = samples,
        };
    }

    private static Dictionary<Guid, Guid> LoadIdMap(string path)
    {
        var raw = JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(path))
            ?? throw new InvalidOperationException($"Id-map is empty or invalid: {path}");
        var map = new Dictionary<Guid, Guid>();
        foreach (var (legacyText, targetText) in raw)
        {
            if (Guid.TryParse(legacyText, out var legacyOid) && Guid.TryParse(targetText, out var targetId))
                map[legacyOid] = targetId;
        }

        return map;
    }

    private static HashSet<Guid> LoadLegacyInScope(string connectionString)
    {
        var ids = new HashSet<Guid>();
        using var connection = new SqlConnection(connectionString);
        connection.Open();
        using var command = new SqlCommand(
            """
            SELECT Oid
            FROM dbo.Person
            WHERE GCRecord IS NULL
              AND ActivePerson = 1
              AND (IsEmployee = 1 OR IsFamilyMember = 1)
            """,
            connection);
        using var reader = command.ExecuteReader();
        while (reader.Read())
            ids.Add(reader.GetGuid(0));
        return ids;
    }

    private static async Task<Dictionary<Guid, TargetPersonPhoto>> LoadTargetPeopleAsync(string targetConnection)
    {
        var people = new Dictionary<Guid, TargetPersonPhoto>();
        await using var connection = new NpgsqlConnection(DatabaseProviderDetector.StripEfCoreProvider(targetConnection));
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(
            """
            SELECT "ID",
                   "PersonRole",
                   "IsArchived",
                   CASE WHEN "Photo" IS NULL THEN 0 ELSE octet_length("Photo") END,
                   CASE WHEN "Photo" IS NULL OR octet_length("Photo") = 0 THEN NULL
                        ELSE encode(sha256("Photo"), 'hex') END
            FROM "People"
            WHERE "GCRecord" = 0
            """,
            connection);
        command.CommandTimeout = 180;
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            people[reader.GetGuid(0)] = new TargetPersonPhoto(
                reader.GetInt32(1),
                reader.GetBoolean(2),
                reader.GetInt32(3),
                reader.IsDBNull(4) ? null : reader.GetString(4));
        }

        return people;
    }

    private static async Task<Dictionary<Guid, OfficerPhotoEdit>> LoadOfficerChangedPhotoIdsAsync(string targetConnection)
    {
        var rows = new Dictionary<Guid, OfficerPhotoEdit>();
        await using var connection = new NpgsqlConnection(DatabaseProviderDetector.StripEfCoreProvider(targetConnection));
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(
            """
            SELECT p."ID", p."FirstName", p."LastName", MAX(a."ModifiedOn")
            FROM "AuditData" a
            INNER JOIN "AuditEFCoreWeakReferences" w ON w."ID" = a."AuditedObjectID"
            INNER JOIN "People" p ON p."ID"::text = w."Key"
            WHERE a."PropertyName" = 'Photo'
              AND a."OperationType" = 'ObjectChanged'
              AND p."GCRecord" = 0
            GROUP BY p."ID", p."FirstName", p."LastName"
            """,
            connection);
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            var id = reader.GetGuid(0);
            rows[id] = new OfficerPhotoEdit(
                id,
                reader.IsDBNull(1) ? "" : reader.GetString(1),
                reader.IsDBNull(2) ? "" : reader.GetString(2),
                reader.GetDateTime(3));
        }

        return rows;
    }

    private static byte[]? ReadLegacyPhoto(string connectionString, Guid legacyOid)
    {
        using var connection = new SqlConnection(connectionString);
        connection.Open();
        using var command = new SqlCommand(
            "SELECT Photo FROM dbo.Person WHERE Oid = @oid AND GCRecord IS NULL",
            connection);
        command.Parameters.AddWithValue("@oid", legacyOid);
        var value = command.ExecuteScalar();
        return value is DBNull or null ? null : (byte[])value;
    }

    private static async Task<byte[]?> ReadTargetPhotoAsync(string targetConnection, Guid targetId)
    {
        await using var connection = new NpgsqlConnection(DatabaseProviderDetector.StripEfCoreProvider(targetConnection));
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(
            """
            SELECT "Photo" FROM "People" WHERE "ID" = @id AND "GCRecord" = 0
            """,
            connection);
        command.Parameters.AddWithValue("id", targetId);
        var value = await command.ExecuteScalarAsync();
        return value is DBNull or null ? null : (byte[])value;
    }

    private static string Sha256Hex(byte[] bytes) =>
        Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();

    private sealed record TargetPersonPhoto(int PersonRole, bool IsArchived, int PhotoLength, string? PhotoSha256);

    private sealed record OfficerPhotoEdit(Guid Id, string FirstName, string LastName, DateTime ModifiedOn);
}