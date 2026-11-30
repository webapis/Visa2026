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
    public static (ApplicationWordReportPackageReadinessLevel Level, string? MessageKey) ApplyDryRunHints(
        ApplicationWordReportPackageReadinessLevel level,
        string? messageKey,
        IReadOnlyList<ApplicationWordReportPackageReadinessHint> dryRunHints)
    {
        if (level == ApplicationWordReportPackageReadinessLevel.Warning || dryRunHints.Count == 0)
            return (level, messageKey);

        return (ApplicationWordReportPackageReadinessLevel.Warning,
            "ApplicationReportPackage.Readiness.DataGaps");
    }

    public static (ApplicationWordReportPackageReadinessLevel Level, string? MessageKey) EvaluateUserTemplate(
        IObjectSpace objectSpace,
        ApplicationProfileInstance application,
        UserReportTemplate template,
        IList<ApplicationRosterMergeLine>? selectedItems = null,
        bool requireLoadedTemplateFile = true)
    {
        if (requireLoadedTemplateFile
            && (template.TemplateFile == null || template.TemplateFile.Size <= 0))
        {
            return (ApplicationWordReportPackageReadinessLevel.Warning,
                "ApplicationReportPackage.Readiness.NoTemplateFile");
        }

        var placeholders = template.Placeholders;
        if (placeholders == null || placeholders.Count == 0)
        {
            return (ApplicationWordReportPackageReadinessLevel.Warning,
                "ApplicationReportPackage.Readiness.NotValidated");
        }

        if (placeholders.Any(p => !p.IsValid))
        {
            return (ApplicationWordReportPackageReadinessLevel.Warning,
                "ApplicationReportPackage.Readiness.InvalidPlaceholders");
        }

        if (TemplateNeedsApplicationItems(template))
        {
            var items = selectedItems
                        ?? UserReportMergeDataHelper.GetActiveApplicationItems(objectSpace, application);
            if (items.Count == 0)
            {
                return (ApplicationWordReportPackageReadinessLevel.Warning,
                    "ApplicationReportPackage.Readiness.NoApplicationItems");
            }
        }

        return (ApplicationWordReportPackageReadinessLevel.Ready, null);
    }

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

    private static bool TemplateNeedsApplicationItems(UserReportTemplate template)
    {
        if (template.GetEffectiveOutputFormat() == TemplateOutputFormat.Excel
            && template.ExcelMergeMode == ExcelMergeMode.ItemList)
        {
            return true;
        }

        if (template.RootBoType == UserReportBoType.ApplicationItem)
            return true;

        return template.Placeholders?
            .Any(p => PlaceholderKeyImpliesRows(p.PlaceholderKey)) == true;
    }

    private static bool PlaceholderKeyImpliesRows(string? placeholderKey)
    {
        if (string.IsNullOrWhiteSpace(placeholderKey))
            return false;

        return placeholderKey.Contains(".rows.", StringComparison.OrdinalIgnoreCase)
               || placeholderKey.Contains("{{#ds.rows", StringComparison.OrdinalIgnoreCase)
               || placeholderKey.StartsWith("rows.", StringComparison.OrdinalIgnoreCase);
    }
}
