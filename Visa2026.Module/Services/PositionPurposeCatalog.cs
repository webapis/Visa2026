using System;
using System.Collections.Generic;
using System.Linq;
using DevExpress.ExpressApp;
using Visa2026.Module.BusinessObjects;

namespace Visa2026.Module.Services;

/// <summary>
/// Shared Gelmeginiň maksady texts on visa-report <see cref="Position"/> for Linked Records.
/// </summary>
public static class PositionPurposeCatalog
{
    public const int MaxLength = 4000;

    public static string Normalize(string? text)
    {
        var display = CaseAddressAutocomplete.NormalizeDisplay(text, MaxLength);
        return string.Equals(display, "—", StringComparison.Ordinal) ? string.Empty : display;
    }

    public static string FoldKey(string? text) => CaseAddressAutocomplete.FoldKey(Normalize(text));

    public static IReadOnlyList<CaseAddressAutocomplete.SavedEntry> List(
        IObjectSpace objectSpace,
        Position? position)
    {
        if (objectSpace == null || position == null || position.ID == Guid.Empty)
            return Array.Empty<CaseAddressAutocomplete.SavedEntry>();

        return objectSpace.GetObjectsQuery<PositionPurpose>()
            .Where(row => row.PositionId == position.ID)
            .AsEnumerable()
            .Where(row => !string.IsNullOrWhiteSpace(row.Description))
            .OrderByDescending(row => row.UseCount)
            .ThenByDescending(row => row.UsedAtUtc)
            .ThenBy(row => row.Description)
            .Select(row => new CaseAddressAutocomplete.SavedEntry(
                Normalize(row.Description),
                row.UseCount,
                row.UsedAtUtc))
            .Where(row => !string.IsNullOrEmpty(row.Text))
            .GroupBy(row => FoldKey(row.Text), StringComparer.Ordinal)
            .Select(group => group.First())
            .ToList();
    }

    /// <summary>Add or bump a purpose on the position. Blank input is ignored (never clears the list).</summary>
    public static void Remember(IObjectSpace objectSpace, Position? position, string? description)
    {
        if (objectSpace == null || position == null || position.ID == Guid.Empty)
            return;

        var text = Normalize(description);
        if (string.IsNullOrEmpty(text))
            return;

        var key = FoldKey(text);
        if (string.IsNullOrEmpty(key))
            return;

        var existing = objectSpace.GetObjectsQuery<PositionPurpose>()
            .FirstOrDefault(row => row.PositionId == position.ID && row.TextKey == key);
        if (existing != null)
        {
            existing.Description = text;
            existing.UseCount = existing.UseCount <= 0 ? 1 : existing.UseCount + 1;
            existing.UsedAtUtc = DateTime.UtcNow;
            return;
        }

        var created = objectSpace.CreateObject<PositionPurpose>();
        created.Position = position;
        created.PositionId = position.ID;
        created.TextKey = key;
        created.Description = text;
        created.UseCount = 1;
        created.UsedAtUtc = DateTime.UtcNow;
    }
}