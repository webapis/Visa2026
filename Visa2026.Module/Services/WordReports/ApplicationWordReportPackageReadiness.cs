using System;
using System.Collections.Generic;
using System.Linq;
using DevExpress.ExpressApp;
using Visa2026.Module.BusinessObjects;
using Visa2026.Module.Services.UserReports;

namespace Visa2026.Module.Services.WordReports;

public enum ApplicationWordReportPackageReadinessLevel
{
    Ready = 0,
    Warning = 1
}

public sealed class ApplicationWordReportPackageReadinessSummary
{
    public int ReadyCount { get; init; }

    public int WarningCount { get; init; }

    public bool HasWarnings => WarningCount > 0;

    public static ApplicationWordReportPackageReadinessSummary Compute(
        IReadOnlyList<ApplicationWordReportPackageCatalogEntry> entries,
        IReadOnlySet<string>? selectedEntryKeys = null)
    {
        if (entries == null || entries.Count == 0)
        {
            return new ApplicationWordReportPackageReadinessSummary();
        }

        int ready = 0;
        int warning = 0;
        foreach (var entry in entries)
        {
            if (selectedEntryKeys != null
                && selectedEntryKeys.Count > 0
                && !selectedEntryKeys.Contains(entry.EntryKey))
            {
                continue;
            }

            if (entry.Readiness == ApplicationWordReportPackageReadinessLevel.Warning)
                warning++;
            else
                ready++;
        }

        return new ApplicationWordReportPackageReadinessSummary
        {
            ReadyCount = ready,
            WarningCount = warning
        };
    }
}

public static class ApplicationWordReportPackageReadinessEvaluator
{
    public const string InvalidPlaceholderHintKey = "ApplicationReportPackage.Hint.InvalidPlaceholder";

    public static IReadOnlyList<ApplicationWordReportPackageReadinessHint> WithInvalidPlaceholderHints(
        UserReportTemplate? template,
        IReadOnlyList<ApplicationWordReportPackageReadinessHint> dryRunHints)
    {
        var invalid = new List<ApplicationWordReportPackageReadinessHint>();
        if (template?.Placeholders != null)
        {
            foreach (var placeholder in template.Placeholders
                         .Where(p => !p.IsValid)
                         .OrderBy(p => p.PlaceholderKey, StringComparer.OrdinalIgnoreCase))
            {
                var detail = string.IsNullOrWhiteSpace(placeholder.ValidationError)
                    ? placeholder.PlaceholderKey
                    : placeholder.PlaceholderKey + " — " + placeholder.ValidationError.Trim();
                invalid.Add(new ApplicationWordReportPackageReadinessHint
                {
                    MessageKey = InvalidPlaceholderHintKey,
                    FormatArgs = [detail],
                });
            }
        }

        if (invalid.Count == 0)
            return dryRunHints ?? Array.Empty<ApplicationWordReportPackageReadinessHint>();
        if (dryRunHints == null || dryRunHints.Count == 0)
            return invalid;

        var merged = new List<ApplicationWordReportPackageReadinessHint>(invalid.Count + dryRunHints.Count);
        merged.AddRange(invalid);
        merged.AddRange(dryRunHints);
        return merged;
    }
}
