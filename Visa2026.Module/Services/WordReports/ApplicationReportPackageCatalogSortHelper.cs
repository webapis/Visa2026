#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;

namespace Visa2026.Module.Services.WordReports;

public enum ApplicationReportPackageCatalogSort
{
    NewestFirst = 0,
    OldestFirst = 1,
    NameAsc = 2,
    NameDesc = 3,
}

/// <summary>Officer Resminamalar catalog card order (This profile / Shared).</summary>
public static class ApplicationReportPackageCatalogSortHelper
{
    /// <summary>Kept on a This-profile clone until the officer renames it away.</summary>
    public const string FreshCloneMarker = "_Cloned";

    public static bool IsFreshCloneName(string? name) =>
        !string.IsNullOrWhiteSpace(name)
        && name.Contains(FreshCloneMarker, StringComparison.OrdinalIgnoreCase);

    public static string WithFreshCloneName(string? name)
    {
        var trimmed = name?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(trimmed) || IsFreshCloneName(trimmed))
            return trimmed;

        return trimmed + FreshCloneMarker;
    }

    /// <summary>
    /// This profile only. Fresh clones stay at the top; the chosen sort still orders each group.
    /// </summary>
    public static IReadOnlyList<ApplicationWordReportPackageCatalogEntry> PinFreshClones(
        IReadOnlyList<ApplicationWordReportPackageCatalogEntry> sorted)
    {
        if (sorted == null || sorted.Count <= 1)
            return sorted ?? Array.Empty<ApplicationWordReportPackageCatalogEntry>();

        return sorted
            .OrderByDescending(static entry => IsFreshCloneName(entry.DisplayName))
            .ToList();
    }

    public static IReadOnlyList<ApplicationWordReportPackageCatalogEntry> Sort(
        IEnumerable<ApplicationWordReportPackageCatalogEntry>? entries,
        ApplicationReportPackageCatalogSort mode)
    {
        var list = entries?.Where(static e => e != null).ToList()
            ?? new List<ApplicationWordReportPackageCatalogEntry>();
        if (list.Count <= 1)
            return list;

        return mode switch
        {
            ApplicationReportPackageCatalogSort.OldestFirst => list
                .OrderBy(static e => e.CreatedOnUtc ?? DateTime.MaxValue)
                .ThenBy(static e => e.DisplayName, StringComparer.CurrentCultureIgnoreCase)
                .ToList(),
            ApplicationReportPackageCatalogSort.NameAsc => list
                .OrderBy(static e => e.DisplayName, StringComparer.CurrentCultureIgnoreCase)
                .ThenByDescending(static e => e.CreatedOnUtc ?? DateTime.MinValue)
                .ToList(),
            ApplicationReportPackageCatalogSort.NameDesc => list
                .OrderByDescending(static e => e.DisplayName, StringComparer.CurrentCultureIgnoreCase)
                .ThenByDescending(static e => e.CreatedOnUtc ?? DateTime.MinValue)
                .ToList(),
            _ => list
                .OrderByDescending(static e => e.CreatedOnUtc ?? DateTime.MinValue)
                .ThenBy(static e => e.DisplayName, StringComparer.CurrentCultureIgnoreCase)
                .ToList(),
        };
    }
}