using System;
using System.Collections.Generic;
using System.Linq;
using DevExpress.ExpressApp;
using Visa2026.Module.BusinessObjects;
using Visa2026.Module.Localization;

namespace Visa2026.Module.Services.ReportDashboard;

public static class ReportDashboardCatalog
{
    /// <summary>
    /// When <c>false</c>, the PROJECT chip row and the All / Employees / Family / Temporary
    /// person-type tab strip are hidden. Filters stay locked to All / All. Deprecated for now
    /// to simplify the officer UI — flip back to <c>true</c> to restore. See
    /// <c>docs/DEPRECATED.md</c> and <c>docs/REPORT_DASHBOARD.md</c>.
    /// </summary>
    public const bool ShowProjectAndPersonTypeFilters = false;

    public static readonly ReportDashboardCategory[] Categories =
    [
        ReportDashboardCategory.ApplicationViaMinistry,
        ReportDashboardCategory.ApplicationDirectMigration,
        ReportDashboardCategory.VisaExtension,
        ReportDashboardCategory.Invitation,
        ReportDashboardCategory.Registration,
        ReportDashboardCategory.WorkPermit,
        ReportDashboardCategory.Travel,
        ReportDashboardCategory.AddressOfResidence,
        ReportDashboardCategory.BorderZone,
        ReportDashboardCategory.Passport,
        ReportDashboardCategory.Education,
        ReportDashboardCategory.PositionHistory,
        ReportDashboardCategory.Subcontractor,
        ReportDashboardCategory.MedicalRecord,
        ReportDashboardCategory.IncompletePersons,
        ReportDashboardCategory.PersonSearch
    ];

    /// <summary>
    /// Categories driven by a free-text term typed by the officer rather than by aggregation.
    /// An empty term lists every person under the current person-type tab and project chip.
    /// </summary>
    public static bool SupportsPersonSearch(ReportDashboardCategory category) =>
        category is ReportDashboardCategory.PersonSearch;

    /// <summary>Person search sub-report key.</summary>
    public const string PersonSearchByNameKey = "by-name";

    /// <summary>Chart bucket for persons with no visa on record.</summary>
    public const string PersonSearchNoVisaLabel = "No visa";

    /// <summary>
    /// Whitespace-separated terms, lowercased and diacritic-folded. Every token must match
    /// (AND). Folding keeps Preview and ListView in sync with <c>SearchText</c> on the view.
    /// </summary>
    public static string[] PersonSearchTokens(string? searchTerm) =>
        string.IsNullOrWhiteSpace(searchTerm)
            ? []
            : PersonSearchTextNormalizer.Fold(searchTerm)
                .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);

    /// <summary>
    /// Criteria over the view's SearchText haystack (name + personal number + passport numbers).
    /// </summary>
    private static string BuildPersonSearchCriteria(string? searchTerm)
    {
        var tokens = PersonSearchTokens(searchTerm);
        if (tokens.Length == 0)
            return string.Empty;

        return string.Join(" And ", tokens.Select(t => $"Contains([SearchText], '{Escape(t)}')"));
    }

    /// <summary>
    /// Categories that expose an Include archived toggle (Person.IsArchived on the SQL view / loader).
    /// </summary>
    public static bool SupportsIncludeArchivedPersons(ReportDashboardCategory category) =>
        category is ReportDashboardCategory.Education
            or ReportDashboardCategory.AddressOfResidence
            or ReportDashboardCategory.Subcontractor
            or ReportDashboardCategory.MedicalRecord;

    /// <summary>
    /// When checked (default), include only persons with at least one valid visa
    /// (not cancelled, ExpirationDate on or after today).
    /// Work Permit lists a person who has a valid work permit even when that person has no visa.
    /// Personel sayi and Oturum sayısı keep their own visa split.
    /// Incomplete persons: no visa filter (soft flag inventory includes people without visas).
    /// </summary>
    public static bool SupportsValidVisaPersonsOnly(ReportDashboardCategory category) =>
        category is ReportDashboardCategory.Travel
            or ReportDashboardCategory.BorderZone
            or ReportDashboardCategory.Passport
            or ReportDashboardCategory.Education
            or ReportDashboardCategory.PositionHistory
            or ReportDashboardCategory.AddressOfResidence
            or ReportDashboardCategory.Subcontractor
            or ReportDashboardCategory.MedicalRecord;

    /// <summary>
    /// Visa category: toggle to count one last valid visa per person (latest expiry) vs all valid visas.
    /// Applies to active-by-project / by-period-category-type / by-days-remaining.
    /// </summary>
    public static bool SupportsOneLastValidVisaPerPerson(ReportDashboardCategory category) =>
        category is ReportDashboardCategory.VisaExtension;

    /// <summary>
    /// Work Permit lists are already one current permit per person. The checkbox is not shown.
    /// </summary>
    public static bool SupportsOneLastValidWorkPermitPerPerson(ReportDashboardCategory category)
    {
        _ = category;
        return false;
    }

    /// <summary>
    /// Include completed/cancelled toggles removed — On Process / Completed tabs fix population.
    /// </summary>
    public static bool SupportsIncludeCompletedApplicationProcesses(ReportDashboardCategory category) =>
        false;

    public static bool SupportsIncludeCancelledApplicationProcesses(ReportDashboardCategory category) =>
        false;

    /// <summary>
    /// Excel-time roster change log (added/removed people vs previous Excel) for person-row
    /// Employees / Family Members bundle sheets. Aggregates (kota, Personel sayi, Oturum) stay out.
    /// </summary>
    public static bool SupportsRosterChangeLog(ReportDashboardCategory category, string? subReport)
    {
        if (string.IsNullOrWhiteSpace(subReport))
            return false;

        return category switch
        {
            ReportDashboardCategory.VisaExtension =>
                IsVisaAktivPersonellerSubReport(subReport)
                || IsVisaUzatilanlarSubReport(subReport),
            ReportDashboardCategory.WorkPermit =>
                string.Equals(subReport, WorkPermitCalismaIzniListesiKey, StringComparison.OrdinalIgnoreCase)
                || IsWorkPermitMaglumatSubReport(subReport)
                || string.Equals(subReport, WorkPermitSanawKey, StringComparison.OrdinalIgnoreCase),
            ReportDashboardCategory.Invitation =>
                IsInvitationReadySubReport(subReport)
                || IsInvitationExpiredSubReport(subReport)
                || IsInvitationCancelledSubReport(subReport)
                || IsInvitationProcessSubReport(subReport)
                || IsInvitationUsedSubReport(subReport),
            _ => false
        };
    }

    /// <summary>
    /// Sub-reports that expose a days-remaining count and can hide non-positive values
    /// (blank / 0 / negative). Invitation ready/expired are excluded (NOT / geçerli gün).
    /// </summary>
    public static bool SupportsExcludeNonPositiveDaysRemaining(
        ReportDashboardCategory category,
        string? subReport)
    {
        if (string.IsNullOrWhiteSpace(subReport) || subReport == "default")
            return false;

        return category switch
        {
            ReportDashboardCategory.VisaExtension =>
                IsVisaAktivPersonellerSubReport(subReport)
                || subReport is "active-by-project"
                    or "by-period-category-type"
                    or "extension-required"
                    or "extension-required-by-period-category-type"
                    or "on-extension"
                    or "on-extension-by-period-category-type"
                    or "by-days-remaining",
            ReportDashboardCategory.WorkPermit =>
                string.Equals(subReport, WorkPermitCalismaIzniListesiKey, StringComparison.OrdinalIgnoreCase)
                || subReport is "by-days-remaining" or "by-validity",
            ReportDashboardCategory.Registration =>
                IsRegistrationExpiringStateSubReport(subReport)
                || IsRegistrationToBeCheckedOutSubReport(subReport),
            _ => false
        };
    }

    /// <summary>
    /// When checked, drop preview/Excel rows whose <see cref="ReportDashboardPreviewRow.DaysRemainingValue"/>
    /// is null or ≤ 0. No-op when the sub-report does not support the filter or no row carries a value.
    /// For çalışma izni listesi that value is work-permit days remaining (not visa).
    /// </summary>
    public static ReportDashboardPanelData ApplyExcludeNonPositiveDaysRemaining(
        ReportDashboardPanelData panel,
        bool excludeNonPositiveDaysRemaining)
    {
        if (!excludeNonPositiveDaysRemaining
            || !SupportsExcludeNonPositiveDaysRemaining(panel.Category, panel.SubReport)
            || panel.PreviewRows.Count == 0
            || !panel.PreviewRows.Any(r => r.DaysRemainingValue.HasValue))
        {
            return panel;
        }

        var kept = panel.PreviewRows.Where(r => r.DaysRemainingValue is > 0).ToList();
        if (kept.Count == panel.PreviewRows.Count)
            return panel;

        var removed = panel.PreviewRows.Count - kept.Count;
        var counts = kept
            .GroupBy(r => r.Status ?? string.Empty, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => g.Count(), StringComparer.Ordinal);

        IReadOnlyList<ReportDashboardStatusBucket> buckets;
        if (panel.StatusBuckets.Count == 0)
        {
            buckets = counts
                .OrderByDescending(kv => kv.Value)
                .Select((kv, i) => new ReportDashboardStatusBucket
                {
                    Label = kv.Key,
                    CssClass = $"st-cat-{(i % 5) + 1}",
                    Count = kv.Value
                })
                .ToList();
        }
        else
        {
            buckets = panel.StatusBuckets
                .Select(b => new ReportDashboardStatusBucket
                {
                    Label = b.Label,
                    CssClass = b.CssClass,
                    Count = counts.TryGetValue(b.Label, out var c) ? c : 0
                })
                .ToList();
        }

        return new ReportDashboardPanelData
        {
            PersonType = panel.PersonType,
            Category = panel.Category,
            SubReport = panel.SubReport,
            Title = panel.Title,
            Subtitle = panel.Subtitle,
            TableHeaders = panel.TableHeaders,
            StatusBuckets = buckets,
            PreviewRows = kept,
            TotalCount = Math.Max(kept.Count, panel.TotalCount - removed),
            ExcelTemplateNameHint = panel.ExcelTemplateNameHint,
            ExcelConfigured = panel.ExcelConfigured,
            ListViewId = panel.ListViewId
        };
    }

    // ApplicationProfileInstance (via ministry) sub-report keys
    public const string AppViaMinistryInvitationOnProcessKey = "invitation-on-process";
    public const string AppViaMinistryInvitationOnProcessVKey = "invitation-on-process-by-period-category-type";
    public const string AppViaMinistryVisaExtOnProcessKey = "visa-extension-on-process";
    public const string AppViaMinistryVisaExtOnProcessVKey = "visa-extension-on-process-by-period-category-type";
    public const string AppViaMinistryOtherOnProcessKey = "other-on-process";
    public const string AppViaMinistryInvitationCompletedKey = "invitation-completed";
    public const string AppViaMinistryInvitationCompletedVKey = "invitation-completed-by-period-category-type";
    public const string AppViaMinistryVisaExtCompletedKey = "visa-extension-completed";
    public const string AppViaMinistryVisaExtCompletedVKey = "visa-extension-completed-by-period-category-type";
    public const string AppViaMinistryOtherCompletedKey = "other-completed";

    /// <summary>
    /// Report Dashboard categories that mirror the ApplicationProfileInstance nav split
    /// (<see cref="ApplicationProfileInstanceProgressRouteKind"/>).
    /// </summary>
    public static bool IsApplicationCategory(ReportDashboardCategory category) =>
        category is ReportDashboardCategory.ApplicationViaMinistry
            or ReportDashboardCategory.ApplicationDirectMigration;

    /// <summary>
    /// Route filter matching XAF nav ListViews
    /// (<see cref="ApplicationProfileInstanceProgressRouteNavigation"/>).
    /// </summary>
    public static ApplicationProfileInstanceProgressRouteKind? ApplicationProfileInstanceProgressRouteFor(
        ReportDashboardCategory category) =>
        category switch
        {
            ReportDashboardCategory.ApplicationViaMinistry =>
                ApplicationProfileInstanceProgressRouteKind.ViaMinistries,
            ReportDashboardCategory.ApplicationDirectMigration =>
                ApplicationProfileInstanceProgressRouteKind.DirectToMigrationService,
            _ => null
        };

    /// <summary>
    /// Legacy ApplicationProfileInstance Status key (replaced by On Process (A) / Process Complete).
    /// </summary>
    public const string ApplicationStatusSubReportKey = "app-status";

    /// <summary>ApplicationProfileInstance (direct migration) — On Process (A); chart = ApplicationProfileInstance Type · StatusListLabel.</summary>
    public const string AppDirectOnProcessAKey = "on-process-a";

    /// <summary>ApplicationProfileInstance (direct migration) — Process Complete; chart = ApplicationProfileInstance Type · StatusListLabel (terminal).</summary>
    public const string AppDirectProcessCompleteKey = "process-complete";

    public static bool UsesApplicationDirectMigrationRdListView(string? subReport) =>
        subReport is AppDirectOnProcessAKey or AppDirectProcessCompleteKey;

    public static bool UsesApplicationDirectMigrationRdCompletedListView(string? subReport) =>
        subReport is AppDirectProcessCompleteKey;

    /// <summary>
    /// Categories that show a local "Last N months" filter (not a global top-bar control).
    /// Education / Passport: ApplicationRosterMergeLine usage filtered by Application.ApplicationDate.
    /// </summary>
    public static bool SupportsCategoryDateRange(ReportDashboardCategory category) =>
        category is ReportDashboardCategory.Education
            or ReportDashboardCategory.Passport
            or ReportDashboardCategory.PositionHistory
            or ReportDashboardCategory.AddressOfResidence
            or ReportDashboardCategory.MedicalRecord;

    /// <summary>Default Last-N months for category-local date filters.</summary>
    public const int DefaultCategoryDateRangeMonths = 9;

    /// <summary>
    /// Sub-reports that emit one row per valid visa (persons may appear more than once).
    /// </summary>
    public static bool SubReportCountsValidVisas(string subReport) =>
        subReport is "active-by-project"
            or "by-period-category-type"
            or "by-category" or "by-type" or "by-period" // legacy keys remapped
            or "by-days-remaining";

    public const string WorkPermitMaglumat2Key = "a-maglumat-2";

    public const string WorkPermitMaglumat3Key = "a-maglumat-3";

    public const string WorkPermitSanawKey = "sanaw";

    public const string WorkPermitCalismaIzniListesiKey = "calisma-izni-listesi";

    public const string WorkPermitKotaOranimizKey = "kota-oranimiz";

    public const string WorkPermitPersonelSayiKey = "personel-sayi";

    public const string VisaAktivPersonellerKey = "aktiv-personeller";

    public const string VisaUzatilanlarKey = "uzatilanlar";

    /// <summary>Family Member (FM) dashboard / Excel-bundle keys — separate tabs from employees.</summary>
    public const string InvitationReadyFmKey = "ready-by-project-fm";
    public const string InvitationExpiredFmKey = "expired-invitation-fm";
    public const string InvitationCancelledFmKey = "cancelled-invitation-fm";
    public const string InvitationInProcessFmKey = "in-process-fm";
    public const string InvitationInProcessLongFmKey = "in-process-long-fm";
    public const string InvitationUsedFmKey = "used-fm";
    public const string RegistrationOturumSayisiFmKey = "oturum-sayisi-fm";
    public const string VisaUzatilanlarFmKey = "uzatilanlar-fm";
    public const string VisaAktivPersonellerFmKey = "aktiv-personeller-fm";

    public static bool IsWorkPermitMaglumatSubReport(string? subReport) =>
        subReport is "active-by-project" or WorkPermitMaglumat2Key or WorkPermitMaglumat3Key;

    /// <summary>
    /// Sub-reports that emit one row per valid work permit (persons may appear more than once).
    /// </summary>
    public static bool SubReportCountsValidWorkPermits(string subReport) =>
        subReport is "active-by-project"
            or WorkPermitMaglumat2Key
            or WorkPermitMaglumat3Key
            or WorkPermitSanawKey
            or WorkPermitCalismaIzniListesiKey
            or "by-days-remaining"
            or "by-validity"; // legacy alias for WorkPermit Validity

    /// <summary>
    /// WorkPermit Extension (P) / Extension Result (P): instances whose profile Code is in this list
    /// (legacy ApplicationType.Name fallback uses the same App_* codes).
    /// Extension excludes terminal + review rejects; Result includes only those outcome codes.
    /// </summary>
    public static readonly string[] WorkPermitExtensionProfileCodes =
    [
        "App_WP_Ext",
        "App_Visa_and_WP_Ext",
    ];

    /// <summary>
    /// Progress codes for WorkPermit Extension Result (P)
    /// (Issued / Cancelled / Rejected + 1st/2nd Review Rejected).
    /// </summary>
    public static readonly string[] WorkPermitExtensionResultStateCodes =
    [
        ApplicationProfileInstanceProgressStateCodes.ProcessIssued,
        ApplicationProfileInstanceProgressStateCodes.ProcessCancelled,
        ApplicationProfileInstanceProgressStateCodes.ProcessRejected,
        ApplicationProfileInstanceProgressStateCodes.Review1Rejected,
        ApplicationProfileInstanceProgressStateCodes.Review2Rejected,
    ];

    // ---- Sub-reports per category ----------------------------------------

    public const string RegistrationExpiringStateSubReportKey = "expiring-state";
    public const string RegistrationCheckInByProjectSubReportKey = "check-in-by-project";
    public const string RegistrationCheckInByPeriodCategoryTypeSubReportKey = "check-in-by-period-category-type";
    public const string RegistrationCheckInByCitySubReportKey = "check-in-by-city";
    public const string RegistrationToBeCheckedInSubReportKey = "to-be-checked-in";
    public const string RegistrationToBeCheckedOutSubReportKey = "to-be-checked-out";
    public const string RegistrationOnProcessSubReportKey = "on-process";
    public const string RegistrationOturumSayisiKey = "oturum-sayisi";

    /// <summary>
    /// Last registration profile Codes that count for Expiring State / Active Registered (not Check-Out).
    /// Matches <c>vw_rd_registration.ApplicationTypeName</c> (= <c>ApplicationProfiles.Code</c>).
    /// </summary>
    public static readonly string[] RegistrationExpiringStateProfileCodes =
    [
        "App_Reg_Check_In",
        "App_Reg_Check_In_Internal",
        "App_Reg_ext",
        "App_Reg_Info_Change_Address",
        "App_Reg_Info_Change_Passport",
        "App_Reg_Info_Change_Visa",
    ];

    /// <summary>
    /// All registration profile Codes for On process (unfinished apps).
    /// EF on-process population prefers <c>ApplicationProfile.ActionFamily = Registration</c>;
    /// this list is the dual-read ApplicationType.Name fallback only.
    /// </summary>
    public static readonly string[] RegistrationOnProcessProfileCodes =
    [
        "App_Reg_Check_In",
        "App_Reg_Check_In_Internal",
        "App_Reg_ext",
        "App_Reg_Info_Change_Address",
        "App_Reg_Info_Change_Passport",
        "App_Reg_Info_Change_Visa",
        "App_Reg_Check_Out",
        "App_Reg_Check_Out_Internal",
    ];

    public static bool IsRegistrationExpiringStateSubReport(string? subReport) =>
        string.Equals(subReport, RegistrationExpiringStateSubReportKey, StringComparison.OrdinalIgnoreCase);

    public static bool IsRegistrationCheckInByProjectSubReport(string? subReport) =>
        string.Equals(subReport, RegistrationCheckInByProjectSubReportKey, StringComparison.OrdinalIgnoreCase);

    public static bool IsRegistrationCheckInByPeriodCategoryTypeSubReport(string? subReport) =>
        string.Equals(subReport, RegistrationCheckInByPeriodCategoryTypeSubReportKey, StringComparison.OrdinalIgnoreCase);

    public static bool IsRegistrationCheckInByCitySubReport(string? subReport) =>
        string.Equals(subReport, RegistrationCheckInByCitySubReportKey, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Check-in population tabs (active reg types, one last visa/person): Project (P)/(V) and City.
    /// </summary>
    public static bool IsRegistrationCheckInPopulationSubReport(string? subReport) =>
        IsRegistrationCheckInByProjectSubReport(subReport)
        || IsRegistrationCheckInByPeriodCategoryTypeSubReport(subReport)
        || IsRegistrationCheckInByCitySubReport(subReport);

    public static bool IsRegistrationToBeCheckedInSubReport(string? subReport) =>
        string.Equals(subReport, RegistrationToBeCheckedInSubReportKey, StringComparison.OrdinalIgnoreCase);

    public static bool IsRegistrationToBeCheckedOutSubReport(string? subReport) =>
        string.Equals(subReport, RegistrationToBeCheckedOutSubReportKey, StringComparison.OrdinalIgnoreCase);

    public static bool IsRegistrationOnProcessSubReport(string? subReport) =>
        string.Equals(subReport, RegistrationOnProcessSubReportKey, StringComparison.OrdinalIgnoreCase);

    private static bool IsRegistrationPinnedSubReport(string? subReport) =>
        IsRegistrationCheckInByCitySubReport(subReport)
        || IsRegistrationCheckInByProjectSubReport(subReport)
        || IsRegistrationCheckInByPeriodCategoryTypeSubReport(subReport)
        || IsRegistrationExpiringStateSubReport(subReport)
        || IsRegistrationToBeCheckedInSubReport(subReport)
        || IsRegistrationToBeCheckedOutSubReport(subReport)
        || IsRegistrationOnProcessSubReport(subReport);

    /// <summary>
    /// Fixed Expiring State chart buckets (days + weeks + months). Always shown, including zero counts.
    /// </summary>
    public static readonly IReadOnlyList<(string Label, string CssClass)> RegistrationExpiringStateBuckets =
    [
        ("Expired", "st-expiring"),
        ("< 7 days", "st-expiring"),
        ("< 14 days", "st-expiring"),
        ("< 1 month", "st-pending"),
        ("< 3 months", "st-pending"),
        ("< 6 months", "st-approved"),
        ("≥ 6 months", "st-approved"),
    ];

    public static int RegistrationExpiringStateBucketSortKey(string? label) => label switch
    {
        "Expired" => 0,
        "< 7 days" => 1,
        "< 14 days" => 2,
        "< 1 month" => 3,
        "< 3 months" => 4,
        "< 6 months" => 5,
        "≥ 6 months" => 6,
        _ => 99
    };

    /// <summary>
    /// Fixed To Be Checked In buckets (days since latest ExternalArrival). Always shown, including zeros.
    /// </summary>
    public static readonly IReadOnlyList<(string Label, string CssClass)> RegistrationToBeCheckedInBuckets =
    [
        ("< 1 week", "st-expiring"),
        ("< 2 weeks", "st-expiring"),
        ("< 3 weeks", "st-pending"),
        ("< 4 weeks", "st-pending"),
        ("< 1 month", "st-pending"),
        ("≥ 1 month", "st-approved"),
    ];

    public static int RegistrationToBeCheckedInBucketSortKey(string? label) => label switch
    {
        "< 1 week" => 1,
        "< 2 weeks" => 2,
        "< 3 weeks" => 3,
        "< 4 weeks" => 4,
        "< 1 month" => 5,
        "≥ 1 month" => 6,
        _ => 99
    };

    /// <summary>
    /// Fixed To Be Checked Out buckets (days until visa expiry within 1 week, plus Expired). Always shown, including zeros.
    /// </summary>
    public static readonly IReadOnlyList<(string Label, string CssClass)> RegistrationToBeCheckedOutBuckets =
    [
        ("Expired", "st-expiring"),
        ("< 1 day", "st-expiring"),
        ("< 2 days", "st-expiring"),
        ("< 3 days", "st-expiring"),
        ("< 4 days", "st-pending"),
        ("< 5 days", "st-pending"),
        ("< 6 days", "st-pending"),
        ("< 7 days", "st-approved"),
    ];

    public static int RegistrationToBeCheckedOutBucketSortKey(string? label) => label switch
    {
        "Expired" => 0,
        "< 1 day" => 1,
        "< 2 days" => 2,
        "< 3 days" => 3,
        "< 4 days" => 4,
        "< 5 days" => 5,
        "< 6 days" => 6,
        "< 7 days" => 7,
        _ => 99
    };

    /// <summary>
    /// Sub-report tabs for UI. Period/category/type duplicates labeled (V) are omitted.
    /// Registration pins Active Registered (C)/(P), Expiring State, To Be Checked In/Out, On process.
    /// </summary>
    public static IReadOnlyList<ReportDashboardSubReport> OrderedSubReports(
        ReportDashboardCategory category,
        IReadOnlyDictionary<string, int>? counts = null)
    {
        var list = SubReports(category);
        if (category != ReportDashboardCategory.Registration || counts == null || counts.Count == 0)
            return list;

        var pinned = list.Where(s => IsRegistrationPinnedSubReport(s.Key)).ToList();
        var rest = list
            .Where(s => !IsRegistrationPinnedSubReport(s.Key))
            .OrderByDescending(s => counts.TryGetValue(s.Key, out var n) ? n : 0)
            .ThenBy(s => s.Label, StringComparer.OrdinalIgnoreCase);

        return pinned.Concat(rest).ToList();
    }

    public static IReadOnlyList<ReportDashboardSubReport> SubReports(ReportDashboardCategory category) =>
        LocalizeSubReportList(category, RawSubReports(category));

    private static IReadOnlyList<ReportDashboardSubReport> LocalizeSubReportList(
        ReportDashboardCategory category,
        IReadOnlyList<ReportDashboardSubReport> source)
    {
        if (source.Count == 0) return source;
        var list = new List<ReportDashboardSubReport>(source.Count);
        foreach (var s in source)
        {
            list.Add(new ReportDashboardSubReport
            {
                Key = s.Key,
                Label = ReportDashboardLocalization.SubReport(category, s.Key, s.Label)
            });
        }
        return list;
    }

    private static IReadOnlyList<ReportDashboardSubReport> RawSubReports(ReportDashboardCategory category) => category switch
    {
        ReportDashboardCategory.ApplicationViaMinistry => [
            // Short labels (card is already "ApplicationProfileInstance (via ministry)") — match Invitation/Visa chip length
            new() { Key = AppViaMinistryInvitationOnProcessKey, Label = "Invitation on Process (P)" },
            new() { Key = AppViaMinistryVisaExtOnProcessKey, Label = "Visa Extension on Process (P)" },
            new() { Key = AppViaMinistryOtherOnProcessKey, Label = "Other on Process (P)" },
            new() { Key = AppViaMinistryInvitationCompletedKey, Label = "Invitation Completed (P)" },
            new() { Key = AppViaMinistryVisaExtCompletedKey, Label = "Visa Extension Completed (P)" },
            new() { Key = AppViaMinistryOtherCompletedKey, Label = "Other Process Completed (P)" },
        ],
        ReportDashboardCategory.ApplicationDirectMigration => [
            new() { Key = AppDirectOnProcessAKey, Label = "On Process (A)" },
            new() { Key = AppDirectProcessCompleteKey, Label = "Process Complete" },
        ],
        ReportDashboardCategory.VisaExtension => [
            new() { Key = VisaUzatilanlarKey, Label = "uzatımlar" },
            new() { Key = VisaAktivPersonellerKey, Label = "aktiv personeller" },
            new() { Key = VisaUzatilanlarFmKey, Label = "uzatımlar (FM)" },
            new() { Key = VisaAktivPersonellerFmKey, Label = "aktiv aile üyeleri" },
            // Active Visa, Extension Required, Visa On Extension, Visa Validity, and Extension Result
            // stay loadable by key. Officers do not see them.
        ],
        ReportDashboardCategory.Invitation => [
            new() { Key = "ready-by-project", Label = "hazır kullanılabilecek davetiye" },
            new() { Key = "expired-invitation", Label = "Expired Invitation" },
            new() { Key = "cancelled-invitation", Label = "Cancelled Invitation" },
            new() { Key = "in-process", Label = "işlemde olanlar kısa dönem" },
            new() { Key = InvitationInProcessLongKey, Label = "işlemde olanlar uzun dönem" },
            new() { Key = "used", Label = "Used Invitations" },
            new() { Key = InvitationReadyFmKey, Label = "hazır kullanılabilecek davetiye (FM)" },
            new() { Key = InvitationExpiredFmKey, Label = "Expired Invitation (FM)" },
            new() { Key = InvitationCancelledFmKey, Label = "Cancelled Invitation (FM)" },
            new() { Key = InvitationInProcessFmKey, Label = "işlemde olanlar kısa dönem (FM)" },
            new() { Key = InvitationInProcessLongFmKey, Label = "işlemde olanlar uzun dönem (FM)" },
            new() { Key = InvitationUsedFmKey, Label = "Used Invitations (FM)" },
            // Process Result and Invitation Validity stay loadable by key. Officers do not see them.
        ],
        ReportDashboardCategory.Registration =>
        [
            new() { Key = RegistrationCheckInByCitySubReportKey, Label = "Active Registered (C)" },
            new() { Key = RegistrationCheckInByProjectSubReportKey, Label = "Active Registered (P)" },
            new() { Key = RegistrationExpiringStateSubReportKey, Label = "Expiring State" },
            new() { Key = RegistrationToBeCheckedInSubReportKey, Label = "To Be Checked In" },
            new() { Key = RegistrationToBeCheckedOutSubReportKey, Label = "To Be Checked Out" },
            new() { Key = RegistrationOnProcessSubReportKey, Label = "On Process" },
            new() { Key = RegistrationOturumSayisiKey, Label = "Oturum sayısı" },
            new() { Key = RegistrationOturumSayisiFmKey, Label = "Oturum sayısı (FM)" },
        ],
        ReportDashboardCategory.WorkPermit => [
            new() { Key = "active-by-project", Label = "A. Maglumat" },
            new() { Key = WorkPermitMaglumat2Key, Label = "A. Maglumat 2" },
            new() { Key = WorkPermitMaglumat3Key, Label = "Goşmaça barjak ýerleri" },
            new() { Key = WorkPermitSanawKey, Label = "Sanaw" },
            new() { Key = WorkPermitCalismaIzniListesiKey, Label = "çalışma izni listesi" },
            new() { Key = WorkPermitKotaOranimizKey, Label = "kota oranımız" },
            new() { Key = WorkPermitPersonelSayiKey, Label = "Personel sayi" },
        ],
        ReportDashboardCategory.Travel => [
            new() { Key = "by-month",  Label = "By Month"  },
            new() { Key = "by-status", Label = "By Status" },
        ],
        ReportDashboardCategory.AddressOfResidence => [
            new() { Key = "by-validity",      Label = "By Private House Validity" },
            new() { Key = "by-region",        Label = "By Region"     },
            new() { Key = "by-city",          Label = "By City"       },
            new() { Key = "by-address-type",  Label = "Address Type"  },
            new() { Key = "by-address",       Label = "By Address"    },
        ],
        ReportDashboardCategory.BorderZone => [
            new() { Key = "by-validity", Label = "By Validity" },
            new() { Key = "by-zone",     Label = "By Zone"     },
        ],
        ReportDashboardCategory.Passport => [
            new() { Key = "by-validity",    Label = "By Validity"    },
            new() { Key = "by-type",        Label = "By Type"        },
            new() { Key = "by-citizenship", Label = "By Citizenship" },
        ],
        ReportDashboardCategory.Education => [
            new() { Key = "by-level",     Label = "By Level"     },
            new() { Key = "by-country",   Label = "By Country"   },
            new() { Key = "by-specialty", Label = "By Speciality" },
        ],
        ReportDashboardCategory.PositionHistory => [
            new() { Key = "by-position",          Label = "Position (visa reports)" },
            new() { Key = "by-actual-position",   Label = "Position (actual / company)" },
        ],
        ReportDashboardCategory.Subcontractor => [
            new() { Key = "by-company", Label = "By Company" },
        ],
        ReportDashboardCategory.MedicalRecord => [
            new() { Key = "by-validity", Label = "By Validity" },
        ],
        ReportDashboardCategory.IncompletePersons => [
            new() { Key = "by-missing-area", Label = "By Missing Area" },
        ],
        ReportDashboardCategory.PersonSearch => [
            new() { Key = PersonSearchByNameKey, Label = "Person search" },
        ],
        _ => [new() { Key = "default", Label = "Overview" }]
    };

    public static string DefaultSubReport(ReportDashboardCategory category) =>
        SubReports(category).Count > 0 ? SubReports(category)[0].Key : "default";

    /// <summary>
    /// Reports an officer can place together in one Excel file. One sheet per report.
    /// Hidden tabs stay out of this list.
    /// </summary>
    public static IReadOnlyList<(ReportDashboardCategory Category, string Key)> ExcelBundleReports() =>
    [
        (ReportDashboardCategory.Invitation, "ready-by-project"),
        (ReportDashboardCategory.Invitation, "expired-invitation"),
        (ReportDashboardCategory.Invitation, "cancelled-invitation"),
        (ReportDashboardCategory.Invitation, "in-process"),
        (ReportDashboardCategory.Invitation, InvitationInProcessLongKey),
        (ReportDashboardCategory.Invitation, "used"),
        (ReportDashboardCategory.WorkPermit, "active-by-project"),
        (ReportDashboardCategory.WorkPermit, WorkPermitMaglumat2Key),
        (ReportDashboardCategory.WorkPermit, WorkPermitMaglumat3Key),
        (ReportDashboardCategory.WorkPermit, WorkPermitSanawKey),
        (ReportDashboardCategory.WorkPermit, WorkPermitCalismaIzniListesiKey),
        (ReportDashboardCategory.WorkPermit, WorkPermitKotaOranimizKey),
        (ReportDashboardCategory.WorkPermit, WorkPermitPersonelSayiKey),
        (ReportDashboardCategory.Registration, RegistrationOturumSayisiKey),
        (ReportDashboardCategory.VisaExtension, VisaUzatilanlarKey),
        (ReportDashboardCategory.VisaExtension, VisaAktivPersonellerKey),
    ];

    /// <summary>
    /// Family Member Excel bundle — Invitation / Registration Oturum / Visa only (no Work Permit).
    /// </summary>
    public static IReadOnlyList<(ReportDashboardCategory Category, string Key)> ExcelFamilyBundleReports() =>
    [
        (ReportDashboardCategory.Invitation, InvitationReadyFmKey),
        (ReportDashboardCategory.Invitation, InvitationExpiredFmKey),
        (ReportDashboardCategory.Invitation, InvitationCancelledFmKey),
        (ReportDashboardCategory.Invitation, InvitationInProcessFmKey),
        (ReportDashboardCategory.Invitation, InvitationInProcessLongFmKey),
        (ReportDashboardCategory.Invitation, InvitationUsedFmKey),
        (ReportDashboardCategory.Registration, RegistrationOturumSayisiFmKey),
        (ReportDashboardCategory.VisaExtension, VisaUzatilanlarFmKey),
        (ReportDashboardCategory.VisaExtension, VisaAktivPersonellerFmKey),
    ];

    public static string ExcelBundleLabel(ReportDashboardCategory category, string key) =>
        SubReports(category).FirstOrDefault(s => string.Equals(s.Key, key, StringComparison.OrdinalIgnoreCase))?.Label
        ?? key;

    public static bool IsFamilySubReport(string? subReport) =>
        subReport is InvitationReadyFmKey
            or InvitationExpiredFmKey
            or InvitationCancelledFmKey
            or InvitationInProcessFmKey
            or InvitationInProcessLongFmKey
            or InvitationUsedFmKey
            or RegistrationOturumSayisiFmKey
            or VisaUzatilanlarFmKey
            or VisaAktivPersonellerFmKey;

    /// <summary>
    /// Parent Employees / Family Members strip on every category report view.
    /// Work Permit stays Employees-only (no Family parent).
    /// </summary>
    public static bool SupportsFamilyAudienceParent(ReportDashboardCategory category) =>
        category != ReportDashboardCategory.WorkPermit;

    /// <summary>
    /// Invitation / Registration / Visa Extension keep dedicated FM catalog keys.
    /// Other categories reuse the same keys and filter by person role.
    /// </summary>
    public static bool UsesDedicatedFamilySubReports(ReportDashboardCategory category) =>
        category is ReportDashboardCategory.Invitation
            or ReportDashboardCategory.Registration
            or ReportDashboardCategory.VisaExtension;

    /// <summary>Maps UI person-type chrome to the Employees / Family Members parent.</summary>
    public static ReportDashboardPersonType ResolveAudiencePersonType(
        ReportDashboardPersonType personType) =>
        personType == ReportDashboardPersonType.FamilyMembers
            ? ReportDashboardPersonType.FamilyMembers
            : ReportDashboardPersonType.Employees;

    /// <summary>Sub-report chips visible under the Employees or Family Members parent.</summary>
    public static IReadOnlyList<ReportDashboardSubReport> SubReportsForAudience(
        ReportDashboardCategory category,
        ReportDashboardPersonType audience,
        IReadOnlyDictionary<string, int>? counts = null)
    {
        var list = OrderedSubReports(category, counts);
        if (!UsesDedicatedFamilySubReports(category))
            return list;

        var family = ResolveAudiencePersonType(audience) == ReportDashboardPersonType.FamilyMembers;
        return list.Where(s => IsFamilySubReport(s.Key) == family).ToList();
    }

    public static string DefaultSubReportForAudience(
        ReportDashboardCategory category,
        ReportDashboardPersonType audience)
    {
        var list = SubReportsForAudience(category, audience);
        return list.Count > 0 ? list[0].Key : DefaultSubReport(category);
    }

    /// <summary>Under Family Members, drop the trailing " (FM)" from dedicated FM labels.</summary>
    public static string AudienceSubReportLabel(
        ReportDashboardSubReport subReport,
        ReportDashboardPersonType audience)
    {
        var label = subReport.Label ?? string.Empty;
        if (ResolveAudiencePersonType(audience) == ReportDashboardPersonType.FamilyMembers
            && label.EndsWith(" (FM)", StringComparison.Ordinal))
            return label[..^5];
        return label;
    }

    /// <summary>Maps an FM catalog key to the employee template / loader key (same sheet layout).</summary>
    public static string? EmployeeTemplateKeyFor(string? fmKey) => fmKey switch
    {
        InvitationReadyFmKey => "ready-by-project",
        InvitationExpiredFmKey => "expired-invitation",
        InvitationCancelledFmKey => "cancelled-invitation",
        InvitationInProcessFmKey => "in-process",
        InvitationInProcessLongFmKey => InvitationInProcessLongKey,
        InvitationUsedFmKey => "used",
        RegistrationOturumSayisiFmKey => RegistrationOturumSayisiKey,
        VisaUzatilanlarFmKey => VisaUzatilanlarKey,
        VisaAktivPersonellerFmKey => VisaAktivPersonellerKey,
        _ => null,
    };

    /// <summary>Canonical key for template lookup (FM → employee except aktiv FM which has its own columns).</summary>
    public static string ExcelTemplateLookupKey(string? subReport)
    {
        if (string.Equals(subReport, VisaAktivPersonellerFmKey, StringComparison.OrdinalIgnoreCase))
            return VisaAktivPersonellerFmKey;
        return EmployeeTemplateKeyFor(subReport) ?? subReport ?? string.Empty;
    }

    // ---- Labels ----------------------------------------------------------

    public static string CategoryLabel(ReportDashboardCategory category) =>
        ReportDashboardLocalization.Category(category);

    public static string PersonTypeLabel(ReportDashboardPersonType personType) =>
        ReportDashboardLocalization.PersonType(personType);

    /// <summary>True when the dashboard should not filter by a single <see cref="PersonRecordRole"/>.</summary>
    public static bool IsAllPersonTypes(ReportDashboardPersonType personType) =>
        personType == ReportDashboardPersonType.All;

    /// <summary>
    /// Invitation, Work Permit, Registration, and Visa Extension employee tabs force Employees
    /// (unless the active sub-report is a Family Member key).
    /// </summary>
    public static bool RestrictsToEmployeesOnly(ReportDashboardCategory category) =>
        category is ReportDashboardCategory.Invitation
            or ReportDashboardCategory.WorkPermit
            or ReportDashboardCategory.Registration
            or ReportDashboardCategory.VisaExtension;

    /// <summary>
    /// Temporary Visitor chrome still hides these categories. Family Members use dedicated FM tabs
    /// (not the person-type filter).
    /// </summary>
    public static bool SuppressesSubReportsForPersonType(
        ReportDashboardCategory category,
        ReportDashboardPersonType personType) =>
        RestrictsToEmployeesOnly(category)
        && personType is ReportDashboardPersonType.TemporaryVisitors;

    /// <summary>
    /// FM keys → FamilyMembers; employee keys on employee-only categories → Employees;
    /// Temporary Visitors stay as-is (callers empty or suppress).
    /// </summary>
    public static ReportDashboardPersonType ResolveEffectivePersonType(
        ReportDashboardCategory category,
        ReportDashboardPersonType personType,
        string? subReport = null)
    {
        if (IsFamilySubReport(subReport))
            return ReportDashboardPersonType.FamilyMembers;
        if (!RestrictsToEmployeesOnly(category))
            return personType;
        if (personType is ReportDashboardPersonType.FamilyMembers
            or ReportDashboardPersonType.TemporaryVisitors)
            return personType;
        return ReportDashboardPersonType.Employees;
    }

    /// <summary>Single-role tabs only. Throws for <see cref="ReportDashboardPersonType.All"/>.</summary>
    public static PersonRecordRole ToPersonRole(ReportDashboardPersonType personType) => personType switch
    {
        ReportDashboardPersonType.Employees         => PersonRecordRole.Employee,
        ReportDashboardPersonType.FamilyMembers     => PersonRecordRole.FamilyMember,
        ReportDashboardPersonType.TemporaryVisitors => PersonRecordRole.TemporaryVisitor,
        _ => throw new ArgumentOutOfRangeException(nameof(personType), personType,
            "All person types has no single PersonRecordRole.")
    };

    public static PersonRecordRole? TryGetPersonRole(ReportDashboardPersonType personType) =>
        IsAllPersonTypes(personType) ? null : ToPersonRole(personType);

    public static string PersonRoleCriteria(ReportDashboardPersonType personType) => personType switch
    {
        ReportDashboardPersonType.All =>
            $"({PersonRoleHelper.EmployeeCriteria}) Or ({PersonRoleHelper.FamilyMemberCriteria}) Or ({PersonRoleHelper.TemporaryVisitorCriteria})",
        ReportDashboardPersonType.Employees         => PersonRoleHelper.EmployeeCriteria,
        ReportDashboardPersonType.FamilyMembers     => PersonRoleHelper.FamilyMemberCriteria,
        ReportDashboardPersonType.TemporaryVisitors => PersonRoleHelper.TemporaryVisitorCriteria,
        _ => PersonRoleHelper.TemporaryVisitorCriteria
    };

    // ---- Excel / ListView ------------------------------------------------

    /// <summary>
    /// Excel template name fragment for the category (and optional sub-report).
    /// Sub-report overrides fall back to the category default when unset.
    /// </summary>
    public static string? ExcelTemplateNameHint(
        ReportDashboardCategory category, string? subReport = null)
    {
        // Future: distinct templates per Visa/WorkPermit sub-report.
        _ = subReport;
        return category switch
        {
            ReportDashboardCategory.VisaExtension => "433_gurlusyk_uzt",
            ReportDashboardCategory.WorkPermit => "433-ek_uzt",
            _ => null
        };
    }

    /// <summary>
    /// Extension Required — <see cref="VwRdVisaExtensionRequired"/>.
    /// </summary>
    public static bool UsesVisaExtensionRequiredListView(string? subReport) =>
        subReport is "extension-required"
            or "extension-required-by-period-category-type";

    /// <summary>
    /// Visa Validity — <see cref="VwRdVisaByDaysRemaining"/>.
    /// </summary>
    public static bool UsesVisaByDaysRemainingListView(string? subReport) =>
        subReport is "by-days-remaining";

    /// <summary>
    /// Active Visa (P) — <see cref="VwRdVisaActiveByProject"/>.
    /// </summary>
    public static bool UsesVisaActiveByProjectListView(string? subReport) =>
        subReport is "active-by-project";

    /// <summary>
    /// Active Visa (V) (+ legacy by-category/by-type/by-period) —
    /// <see cref="VwRdVisaActiveByPeriodCategoryType"/>.
    /// </summary>
    public static bool UsesVisaActiveByPeriodCategoryTypeListView(string? subReport) =>
        subReport is "by-period-category-type"
            or "by-category" or "by-type" or "by-period";

    /// <summary>
    /// Either Active Visa dedicated ListView (P or V).
    /// </summary>
    public static bool UsesVisaActiveListView(string? subReport) =>
        UsesVisaActiveByProjectListView(subReport)
        || UsesVisaActiveByPeriodCategoryTypeListView(subReport);

    /// <summary>
    /// On Extension / Extension Result dedicated views (population baked into SQL wrappers).
    /// </summary>
    public static bool UsesVisaAppProgressDedicatedListView(string? subReport) =>
        subReport is "on-extension"
            or "on-extension-by-period-category-type"
            or "extension-result"
            or "extension-result-by-period-category-type"
            or "app-progress";

    public static bool UsesApplicationViaMinistryInvitationOnProcessListView(string? subReport) =>
        string.Equals(subReport, AppViaMinistryInvitationOnProcessKey, StringComparison.Ordinal);

    /// <summary>Any ApplicationProfileInstance (via ministry) dedicated vw_rd_* ListView / loader.</summary>
    public static bool UsesApplicationViaMinistryRdListView(string? subReport) =>
        subReport is AppViaMinistryInvitationOnProcessKey
            or AppViaMinistryInvitationOnProcessVKey
            or AppViaMinistryVisaExtOnProcessKey
            or AppViaMinistryVisaExtOnProcessVKey
            or AppViaMinistryOtherOnProcessKey
            or AppViaMinistryInvitationCompletedKey
            or AppViaMinistryInvitationCompletedVKey
            or AppViaMinistryVisaExtCompletedKey
            or AppViaMinistryVisaExtCompletedVKey
            or AppViaMinistryOtherCompletedKey;


    /// <summary>Invitation + Visa Extension via-ministry tabs (Preview/ListView show Visa Period / Visa Type).</summary>
    public static bool UsesApplicationViaMinistryInvitationOrVisaExtListView(string? subReport) =>
        subReport is AppViaMinistryInvitationOnProcessKey
            or AppViaMinistryInvitationOnProcessVKey
            or AppViaMinistryInvitationCompletedKey
            or AppViaMinistryInvitationCompletedVKey
            or AppViaMinistryVisaExtOnProcessKey
            or AppViaMinistryVisaExtOnProcessVKey
            or AppViaMinistryVisaExtCompletedKey
            or AppViaMinistryVisaExtCompletedVKey;
    public static bool UsesApplicationViaMinistryRdCompletedListView(string? subReport) =>
        subReport is AppViaMinistryInvitationCompletedKey
            or AppViaMinistryInvitationCompletedVKey
            or AppViaMinistryVisaExtCompletedKey
            or AppViaMinistryVisaExtCompletedVKey
            or AppViaMinistryOtherCompletedKey;

    /// <summary>Visa Extension Completed (P)/(V) only — Preview/ListView include Visa on extension + Issued Visa.</summary>
    public static bool UsesApplicationViaMinistryVisaExtCompletedVisaColumns(string? subReport) =>
        subReport is AppViaMinistryVisaExtCompletedKey
            or AppViaMinistryVisaExtCompletedVKey;

    /// <summary>
    /// Invitation Completed (P)/(V) only — Preview/ListView include the Invitation the
    /// application issued, as proof the process produced one.
    /// </summary>
    public static bool UsesApplicationViaMinistryInvitationCompletedInvitationColumn(string? subReport) =>
        subReport is AppViaMinistryInvitationCompletedKey
            or AppViaMinistryInvitationCompletedVKey;

    public static bool UsesApplicationViaMinistryRdByPeriodCategoryType(string? subReport) =>
        subReport is AppViaMinistryInvitationOnProcessVKey
            or AppViaMinistryVisaExtOnProcessVKey
            or AppViaMinistryInvitationCompletedVKey
            or AppViaMinistryVisaExtCompletedVKey;

    /// <summary>Active Invitation (P)/(V): issued, unused, not yet expired.</summary>
    public static bool IsInvitationReadySubReport(string? subReport) =>
        subReport is "ready-by-project" or "ready-by-period-category" or InvitationReadyFmKey;

    public const string InvitationInProcessLongKey = "in-process-long";

    /// <summary>Invitation Process: applications that produce an invitation and do not have one yet.</summary>
    public static bool IsInvitationProcessSubReport(string? subReport) =>
        subReport is "in-process" or "in-process-by-period-category-type" or InvitationInProcessFmKey
            || IsInvitationProcessLongSubReport(subReport);

    /// <summary>işlemde olanlar uzun dönem: Invitation Process rows whose visa period is longer than one month.</summary>
    public static bool IsInvitationProcessLongSubReport(string? subReport) =>
        string.Equals(subReport, InvitationInProcessLongKey, StringComparison.OrdinalIgnoreCase)
        || string.Equals(subReport, InvitationInProcessLongFmKey, StringComparison.OrdinalIgnoreCase);

    public static string? InvitationProcessSheetName(string? subReport) =>
        string.Equals(subReport, "in-process", StringComparison.OrdinalIgnoreCase)
            ? "işlemde olanlar kısa dönem"
            : string.Equals(subReport, InvitationInProcessFmKey, StringComparison.OrdinalIgnoreCase)
                ? "işlemde olanlar kısa dönem (FM)"
                : string.Equals(subReport, InvitationInProcessLongFmKey, StringComparison.OrdinalIgnoreCase)
                    ? "işlemde olanlar uzun dönem (FM)"
                    : string.Equals(subReport, InvitationInProcessLongKey, StringComparison.OrdinalIgnoreCase)
                        ? "işlemde olanlar uzun dönem"
                        : null;

    /// <summary>Expired Invitation: issued, unused, expiration date already passed.</summary>
    public static bool IsInvitationExpiredSubReport(string? subReport) =>
        subReport is "expired-invitation" or InvitationExpiredFmKey;

    /// <summary>Cancelled Invitation: one invitation line cancelled by a completed cancellation application.</summary>
    public static bool IsInvitationCancelledSubReport(string? subReport) =>
        subReport is "cancelled-invitation" or InvitationCancelledFmKey;

    /// <summary>Used Invitations: one issued visa per invitation line, including a visa cancelled later.</summary>
    public static bool IsInvitationUsedSubReport(string? subReport) =>
        subReport is "used" or "used-by-period-category-type" or InvitationUsedFmKey;

    public static bool IsVisaUzatilanlarSubReport(string? subReport) =>
        string.Equals(subReport, VisaUzatilanlarKey, StringComparison.OrdinalIgnoreCase)
        || string.Equals(subReport, VisaUzatilanlarFmKey, StringComparison.OrdinalIgnoreCase);

    public static bool IsVisaAktivPersonellerSubReport(string? subReport) =>
        string.Equals(subReport, VisaAktivPersonellerKey, StringComparison.OrdinalIgnoreCase)
        || string.Equals(subReport, VisaAktivPersonellerFmKey, StringComparison.OrdinalIgnoreCase);

    public static bool IsRegistrationOturumSayisiSubReport(string? subReport) =>
        string.Equals(subReport, RegistrationOturumSayisiKey, StringComparison.OrdinalIgnoreCase)
        || string.Equals(subReport, RegistrationOturumSayisiFmKey, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Approval-step columns on Active Invitation, in leg sequence order.
    /// The ministry name is inside the cell, under the decision date and letter number.
    /// </summary>
    public static readonly string[] ActiveInvitationApprovalHeaders =
    [
        "Approval 1",
        "Approval 2",
        "Approval 3",
    ];

    private static string[] ActiveInvitationHeaders(string? chartHeader)
    {
        var includeChart = !string.IsNullOrEmpty(chartHeader);
        var headers = new string[11 + (includeChart ? 1 : 0)];
        headers[0] = "Record number";
        headers[1] = "Full name";
        headers[2] = "Position";
        headers[3] = "Project";
        headers[4] = "Firm";
        headers[5] = "Application number";
        headers[6] = "Application date";
        headers[7] = "Visa Period";
        headers[8] = "Ministry approval";
        headers[9] = "Migration";
        headers[10] = "Invitation validity";
        if (includeChart)
            headers[11] = chartHeader!;
        return headers;
    }

    private static string[] UsedInvitationHeaders(bool includeChart)
    {
        var approvalCount = ActiveInvitationApprovalHeaders.Length;
        var headers = new string[9 + approvalCount + 5 + (includeChart ? 1 : 0)];
        headers[0] = "Full name";
        headers[1] = "Project";
        headers[2] = "Position";
        headers[3] = "Firm";
        headers[4] = "App #";
        for (var i = 0; i < approvalCount; i++)
            headers[5 + i] = ActiveInvitationApprovalHeaders[i];
        var migrationIndex = 5 + approvalCount;
        headers[migrationIndex] = "Migration";
        headers[migrationIndex + 1] = "Invitation #";
        headers[migrationIndex + 2] = "Valid Until";
        headers[migrationIndex + 3] = "Visa Period";
        var visaIndex = migrationIndex + 4;
        headers[visaIndex] = "Visa #";
        headers[visaIndex + 1] = "Issued date";
        headers[visaIndex + 2] = "Place";
        headers[visaIndex + 3] = "Start date";
        headers[visaIndex + 4] = "End date";
        if (includeChart)
            headers[^1] = "Period · Category · Type";
        return headers;
    }

    private static string[] InvitationProcessHeaders()
    {
        return
        [
            "Record number",
            "Full name",
            "Position",
            "Project",
            "Firm",
            "Application number",
            "Application date",
            "Visa Period",
            "Ministry approval",
            "Submitted to migration",
            "Migration",
            "Invitation validity",
            "Process state",
        ];
    }

    /// <summary>işlemde olanlar uzun dönem Preview / ListView — Turkish company approval headers.</summary>
    private static string[] InvitationProcessLongHeaders()
    {
        return
        [
            "Record number",
            "Full name",
            "Position",
            "Project",
            "Firm",
            "Application number",
            "Application date",
            "Visa Period",
            ReportDashboardInvitationTableExcel.ApprovalThirdLastHeader,
            ReportDashboardInvitationTableExcel.ApprovalSecondLastHeader,
            ReportDashboardInvitationTableExcel.ApprovalLastHeader,
            "Submitted to migration",
            "Migration",
            "Invitation validity",
            "Process state",
        ];
    }

    /// <summary>Resolve ListView id + type for the active category / sub-report.</summary>
    public static (string ListViewId, Type ListViewType) ResolveListViewTarget(
        ReportDashboardCategory category, string? subReport = null)
    {
        if (category == ReportDashboardCategory.IncompletePersons)
        {
            return ("VwRdIncompletePersonsByMissingArea_ListView",
                typeof(VwRdIncompletePersonsByMissingArea));
        }

        if (category == ReportDashboardCategory.PersonSearch)
            return ("VwRdPersonSearch_ListView", typeof(VwRdPersonSearch));

        if (category == ReportDashboardCategory.Invitation && IsInvitationReadySubReport(subReport))
        {
            return subReport == "ready-by-period-category"
                ? ("VwRdInvitationReadyByPeriodCategory_ListView", typeof(VwRdInvitationReady))
                : ("VwRdInvitationReady_ListView", typeof(VwRdInvitationReady));
        }

        if (category == ReportDashboardCategory.Invitation && IsInvitationExpiredSubReport(subReport))
            return ("VwRdInvitationExpired_ListView", typeof(VwRdInvitationExpired));

        if (category == ReportDashboardCategory.Invitation && IsInvitationCancelledSubReport(subReport))
            return ("VwRdInvitationCancelled_ListView", typeof(VwRdInvitationCancelled));

        if (category == ReportDashboardCategory.Invitation && IsInvitationProcessLongSubReport(subReport))
            return ("VwRdInvitationInProcessLong_ListView", typeof(VwRdInvitationInProcess));

        if (category == ReportDashboardCategory.Invitation && IsInvitationProcessSubReport(subReport))
            return ("VwRdInvitationInProcess_ListView", typeof(VwRdInvitationInProcess));

        if (category == ReportDashboardCategory.Invitation && IsInvitationUsedSubReport(subReport))
            return ("VwRdInvitationUsed_ListView", typeof(VwRdInvitationUsed));

        if (category == ReportDashboardCategory.WorkPermit
            && string.Equals(subReport, WorkPermitKotaOranimizKey, StringComparison.OrdinalIgnoreCase))
            return ("WorkPermitQuotaSettings_ListView", typeof(WorkPermitQuotaSettings));

        if (category == ReportDashboardCategory.WorkPermit
            && string.Equals(subReport, WorkPermitPersonelSayiKey, StringComparison.OrdinalIgnoreCase))
            return ("VwRdWorkPermitPersonelSayi_ListView", typeof(VwRdWorkPermitPersonelSayi));

        if (category == ReportDashboardCategory.Registration
            && string.Equals(subReport, RegistrationOturumSayisiFmKey, StringComparison.OrdinalIgnoreCase))
            return ("VwRdRegistrationOturumSayisiFm_ListView", typeof(VwRdRegistrationOturumSayisiFm));

        if (category == ReportDashboardCategory.Registration
            && string.Equals(subReport, RegistrationOturumSayisiKey, StringComparison.OrdinalIgnoreCase))
            return ("VwRdRegistrationOturumSayisi_ListView", typeof(VwRdRegistrationOturumSayisi));

        if (category == ReportDashboardCategory.WorkPermit
            && string.Equals(subReport, WorkPermitCalismaIzniListesiKey, StringComparison.OrdinalIgnoreCase))
            return ("VwRdWorkPermitCalismaIzniListesi_ListView", typeof(VwRdWorkPermitCalismaIzniListesi));

        if (category == ReportDashboardCategory.WorkPermit
            && string.Equals(subReport, WorkPermitSanawKey, StringComparison.OrdinalIgnoreCase))
            return ("VwRdWorkPermitSanaw_ListView", typeof(VwRdWorkPermitSanaw));

        if (category == ReportDashboardCategory.WorkPermit
            && string.Equals(subReport, WorkPermitMaglumat3Key, StringComparison.OrdinalIgnoreCase))
            return ("VwRdWorkPermitMaglumat3_ListView", typeof(VwRdWorkPermitMaglumat3));

        if (category == ReportDashboardCategory.WorkPermit
            && string.Equals(subReport, WorkPermitMaglumat2Key, StringComparison.OrdinalIgnoreCase))
            return ("VwRdWorkPermitActiveLocations_ListView", typeof(VwRdWorkPermitActiveLocations));

        if (category == ReportDashboardCategory.WorkPermit
            && string.Equals(subReport, "active-by-project", StringComparison.OrdinalIgnoreCase))
            return ("VwRdWorkPermitActive_ListView", typeof(VwRdWorkPermitActive));

        if (category == ReportDashboardCategory.ApplicationViaMinistry
            && UsesApplicationViaMinistryRdListView(subReport))
        {
            return subReport switch
            {
                AppViaMinistryInvitationOnProcessKey =>
                    ("VwRdApplicationViaMinistryInvitationOnProcess_ListView",
                        typeof(VwRdApplicationViaMinistryInvitationOnProcess)),
                AppViaMinistryInvitationOnProcessVKey =>
                    ("VwRdApplicationViaMinistryInvitationOnProcessByPeriodCategoryType_ListView",
                        typeof(VwRdApplicationViaMinistryInvitationOnProcessByPeriodCategoryType)),
                AppViaMinistryInvitationCompletedKey =>
                    ("VwRdApplicationViaMinistryInvitationCompleted_ListView",
                        typeof(VwRdApplicationViaMinistryInvitationCompleted)),
                AppViaMinistryInvitationCompletedVKey =>
                    ("VwRdApplicationViaMinistryInvitationCompletedByPeriodCategoryType_ListView",
                        typeof(VwRdApplicationViaMinistryInvitationCompletedByPeriodCategoryType)),
                AppViaMinistryVisaExtOnProcessKey =>
                    ("VwRdApplicationViaMinistryVisaExtensionOnProcess_ListView",
                        typeof(VwRdApplicationViaMinistryVisaExtensionOnProcess)),
                AppViaMinistryVisaExtOnProcessVKey =>
                    ("VwRdApplicationViaMinistryVisaExtensionOnProcessByPeriodCategoryType_ListView",
                        typeof(VwRdApplicationViaMinistryVisaExtensionOnProcessByPeriodCategoryType)),
                AppViaMinistryVisaExtCompletedKey =>
                    ("VwRdApplicationViaMinistryVisaExtensionCompleted_ListView",
                        typeof(VwRdApplicationViaMinistryVisaExtensionCompleted)),
                AppViaMinistryVisaExtCompletedVKey =>
                    ("VwRdApplicationViaMinistryVisaExtensionCompletedByPeriodCategoryType_ListView",
                        typeof(VwRdApplicationViaMinistryVisaExtensionCompletedByPeriodCategoryType)),
                AppViaMinistryOtherOnProcessKey =>
                    ("VwRdApplicationViaMinistryOtherOnProcess_ListView",
                        typeof(VwRdApplicationViaMinistryOtherOnProcess)),
                AppViaMinistryOtherCompletedKey =>
                    ("VwRdApplicationViaMinistryOtherCompleted_ListView",
                        typeof(VwRdApplicationViaMinistryOtherCompleted)),
                _ => (ListViewId(category), ListViewType(category))
            };
        }

        if (category == ReportDashboardCategory.ApplicationDirectMigration
            && UsesApplicationDirectMigrationRdListView(subReport))
        {
            return subReport switch
            {
                AppDirectOnProcessAKey =>
                    ("VwRdApplicationDirectMigrationOnProcessA_ListView",
                        typeof(VwRdApplicationDirectMigrationOnProcessA)),
                AppDirectProcessCompleteKey =>
                    ("VwRdApplicationDirectMigrationProcessComplete_ListView",
                        typeof(VwRdApplicationDirectMigrationProcessComplete)),
                _ => (ListViewId(category), ListViewType(category))
            };
        }

        if (category == ReportDashboardCategory.VisaExtension)
        {
            if (IsVisaUzatilanlarSubReport(subReport))
                return ("VwRdVisaUzatilanlar_ListView", typeof(VwRdVisaUzatilanlar));
            if (string.Equals(subReport, VisaAktivPersonellerFmKey, StringComparison.OrdinalIgnoreCase))
                return ("VwRdVisaAktivPersonellerFm_ListView", typeof(VwRdVisaAktivPersoneller));
            if (IsVisaAktivPersonellerSubReport(subReport))
                return ("VwRdVisaAktivPersoneller_ListView", typeof(VwRdVisaAktivPersoneller));
            if (UsesVisaActiveByProjectListView(subReport))
                return ("VwRdVisaActiveByProject_ListView", typeof(VwRdVisaActiveByProject));
            if (UsesVisaActiveByPeriodCategoryTypeListView(subReport))
                return ("VwRdVisaActiveByPeriodCategoryType_ListView", typeof(VwRdVisaActiveByPeriodCategoryType));
            if (UsesVisaExtensionRequiredListView(subReport))
                return ("VwRdVisaExtensionRequired_ListView", typeof(VwRdVisaExtensionRequired));
            if (UsesVisaByDaysRemainingListView(subReport))
                return ("VwRdVisaByDaysRemaining_ListView", typeof(VwRdVisaByDaysRemaining));
            return subReport switch
            {
                "on-extension" or "app-progress" =>
                    ("VwRdVisaOnExtension_ListView", typeof(VwRdVisaOnExtension)),
                "on-extension-by-period-category-type" =>
                    ("VwRdVisaOnExtensionByPeriodCategoryType_ListView",
                        typeof(VwRdVisaOnExtensionByPeriodCategoryType)),
                "extension-result" =>
                    ("VwRdVisaExtensionResult_ListView", typeof(VwRdVisaExtensionResult)),
                "extension-result-by-period-category-type" =>
                    ("VwRdVisaExtensionResultByPeriodCategoryType_ListView",
                        typeof(VwRdVisaExtensionResultByPeriodCategoryType)),
                _ => (ListViewId(category), ListViewType(category))
            };
        }

        if (category == ReportDashboardCategory.Registration)
        {
            if (IsRegistrationToBeCheckedInSubReport(subReport))
                return ("VwRdToBeCheckedIn_ListView", typeof(VwRdToBeCheckedIn));
            if (IsRegistrationToBeCheckedOutSubReport(subReport))
                return ("VwRdToBeCheckedOut_ListView", typeof(VwRdToBeCheckedOut));
            if (IsRegistrationOnProcessSubReport(subReport))
                return (ApplicationProfileInstanceProgressRouteNavigation.SourceListView,
                    typeof(ApplicationProfileInstance));
            return ("VwRdRegistration_ListView", typeof(VwRdRegistration));
        }

        return (ListViewId(category), ListViewType(category));
    }

    public static string ListViewId(ReportDashboardCategory category) => category switch
    {
        ReportDashboardCategory.ApplicationViaMinistry =>
            ApplicationProfileInstanceProgressRouteNavigation.ListViewViaMinistries,
        ReportDashboardCategory.ApplicationDirectMigration =>
            ApplicationProfileInstanceProgressRouteNavigation.ListViewDirectMigration,
        ReportDashboardCategory.VisaExtension => "VisaExtensionStatus_ListView",
        ReportDashboardCategory.Invitation    => "InvitationItem_ListView",
        ReportDashboardCategory.Registration  => "VwRdRegistration_ListView",
        ReportDashboardCategory.WorkPermit    => "WorkPermitItem_ListView",
        ReportDashboardCategory.Travel        => "Person_ListView",
        ReportDashboardCategory.AddressOfResidence => "AddressOfResidence_ListView",
        ReportDashboardCategory.BorderZone       => "BorderZoneItem_ListView",
        ReportDashboardCategory.Passport         => "Passport_ListView",
        ReportDashboardCategory.Education        => "Education_ListView",
        ReportDashboardCategory.PositionHistory  => "EmployeePositionHistory_ListView",
        ReportDashboardCategory.Subcontractor    => "Person_ListView",
        ReportDashboardCategory.MedicalRecord   => "MedicalRecord_ListView",
        ReportDashboardCategory.IncompletePersons => "VwRdIncompletePersonsByMissingArea_ListView",
        ReportDashboardCategory.PersonSearch     => "VwRdPersonSearch_ListView",
        _ => "Person_ListView"
    };

    public static Type ListViewType(ReportDashboardCategory category) => category switch
    {
        ReportDashboardCategory.ApplicationViaMinistry
            or ReportDashboardCategory.ApplicationDirectMigration => typeof(ApplicationProfileInstance),
        ReportDashboardCategory.VisaExtension    => typeof(VisaExtensionStatus),
        ReportDashboardCategory.Invitation       => typeof(InvitationItem),
        ReportDashboardCategory.Registration     => typeof(VwRdRegistration),
        ReportDashboardCategory.WorkPermit       => typeof(WorkPermitItem),
        ReportDashboardCategory.Travel           => typeof(Person),
        ReportDashboardCategory.AddressOfResidence => typeof(AddressOfResidence),
        ReportDashboardCategory.BorderZone       => typeof(BorderZoneItem),
        ReportDashboardCategory.Passport         => typeof(Passport),
        ReportDashboardCategory.Education        => typeof(Education),
        ReportDashboardCategory.PositionHistory  => typeof(EmployeePositionHistory),
        ReportDashboardCategory.Subcontractor    => typeof(Person),
        ReportDashboardCategory.MedicalRecord   => typeof(MedicalRecord),
        ReportDashboardCategory.IncompletePersons => typeof(VwRdIncompletePersonsByMissingArea),
        ReportDashboardCategory.PersonSearch     => typeof(VwRdPersonSearch),
        _ => typeof(Person)
    };

    // ---- Table headers (sub-report-aware) --------------------------------

    public static string[] TableHeaders(ReportDashboardCategory category, string? subReport = null) =>
        ReportDashboardLocalization.Headers(EnglishTableHeaders(category, subReport));

    /// <summary>
    /// Untranslated header keys in the same order as <see cref="TableHeaders"/>. The Preview
    /// table uses these to decide per-column alignment, which cannot be derived from the
    /// localized captions.
    /// </summary>
    public static string[] EnglishTableHeaders(ReportDashboardCategory category, string? subReport = null) =>
        (category, subReport) switch
        {
            (ReportDashboardCategory.ApplicationViaMinistry, AppViaMinistryVisaExtCompletedVKey) =>
                ["Name", "Project", "Position", "App Type", "Visa Period", "Visa Type", "Visa on extension", "Issued Visa", "App #", "App Date", "Period · Category · Type · State"],
            (ReportDashboardCategory.ApplicationViaMinistry, AppViaMinistryVisaExtCompletedKey) =>
                ["Name", "Project", "Position", "App Type", "Visa Period", "Visa Type", "Visa on extension", "Issued Visa", "App #", "App Date", "Project · State"],
            // "Invitation #" reuses the existing localized header key; the column carries the
            // invitation this application issued, so "Completed" already implies issued.
            (ReportDashboardCategory.ApplicationViaMinistry, AppViaMinistryInvitationCompletedVKey) =>
                ["Name", "Project", "Position", "App Type", "Visa Period", "Visa Type", "Invitation #", "App #", "App Date", "Period · Category · Type · State"],
            (ReportDashboardCategory.ApplicationViaMinistry, AppViaMinistryInvitationCompletedKey) =>
                ["Name", "Project", "Position", "App Type", "Visa Period", "Visa Type", "Invitation #", "App #", "App Date", "Project · State"],
            (ReportDashboardCategory.ApplicationViaMinistry, AppViaMinistryInvitationOnProcessVKey)
                or (ReportDashboardCategory.ApplicationViaMinistry, AppViaMinistryVisaExtOnProcessVKey) =>
                ["Name", "Project", "Position", "App Type", "Visa Period", "Visa Type", "App #", "App Date", "Period · Category · Type · State"],
            (ReportDashboardCategory.ApplicationViaMinistry, AppViaMinistryInvitationOnProcessKey)
                or (ReportDashboardCategory.ApplicationViaMinistry, AppViaMinistryVisaExtOnProcessKey) =>
                ["Name", "Project", "Position", "App Type", "Visa Period", "Visa Type", "App #", "App Date", "Project · State"],
            (ReportDashboardCategory.ApplicationViaMinistry, _) =>
                ["Name", "Project", "Position", "App Type", "App #", "App Date", "Project · State"],
            (ReportDashboardCategory.ApplicationDirectMigration, AppDirectOnProcessAKey)
                or (ReportDashboardCategory.ApplicationDirectMigration, AppDirectProcessCompleteKey)
                or (ReportDashboardCategory.ApplicationDirectMigration, _) =>
                ["Name", "Project", "App Type", "App #", "App Date", "ApplicationProfileInstance Type · Process State"],
            // Categorical: last column = grouping dimension; ColumnA = passport # or identifier
            (ReportDashboardCategory.Passport, "by-type")         => ["Name", "Project", "Passport #",  "Expiry", "Type"],
            (ReportDashboardCategory.Passport, "by-citizenship")   => ["Name", "Project", "Passport #",  "Expiry", "Citizenship"],
            (ReportDashboardCategory.Registration, "check-in-by-project") =>
                ["Name", "Project", "Visa #", "Expiry", "Project"],
            (ReportDashboardCategory.Registration, "check-in-by-period-category-type") =>
                ["Name", "Project", "Visa #", "Expiry", "Period · Category · Type"],
            (ReportDashboardCategory.Registration, "check-in-by-city") => ["Name", "Project", "Visa #", "Expiry", "City"],
            (ReportDashboardCategory.Registration, "expiring-state") => ["Name", "Project", "Visa #", "Expiry", "Days Remaining"],
            (ReportDashboardCategory.Registration, "to-be-checked-in") => ["Name", "Project", "Visa #", "Entry", "Days Since Entry"],
            (ReportDashboardCategory.Registration, "to-be-checked-out") => ["Name", "Project", "Visa #", "Expiry", "Days Remaining"],
            (ReportDashboardCategory.Registration, "on-process") =>
                ["Name", "Project", "App #", "App Date", "ApplicationProfileInstance Type · Process State"],
            (ReportDashboardCategory.Registration, RegistrationOturumSayisiKey)
                or (ReportDashboardCategory.Registration, RegistrationOturumSayisiFmKey) =>
                ReportDashboardRegistrationOturumSayisiExcel.Headers,
            (ReportDashboardCategory.Registration, _) => ["Name", "Project", "Visa #", "Expiry", "Process State"],
            (ReportDashboardCategory.BorderZone, "by-zone")        => ["Name", "Project", "BZ Number",   "Valid Until", "Zone"],
            (ReportDashboardCategory.VisaExtension, "active-by-project") =>
                ["Name", "Project", "Passport #", "Visa #", "Expiry", "Days Remaining", "Project"],
            (ReportDashboardCategory.VisaExtension, VisaAktivPersonellerKey) =>
                ReportDashboardWorkPermitCalismaExcel.AktivPersonellerHeaders,
            (ReportDashboardCategory.VisaExtension, VisaAktivPersonellerFmKey) =>
                ReportDashboardWorkPermitCalismaExcel.AktivAileUyeleriHeaders,
            (ReportDashboardCategory.VisaExtension, VisaUzatilanlarKey)
                or (ReportDashboardCategory.VisaExtension, VisaUzatilanlarFmKey) =>
                ReportDashboardVisaUzatilanlarExcel.Headers,
            (ReportDashboardCategory.VisaExtension, "by-period-category-type") =>
                ["Name", "Project", "Passport #", "Visa #", "Expiry", "Days Remaining", "Period · Category · Type"],
            (ReportDashboardCategory.VisaExtension, "extension-required") =>
                ["Name", "Project", "Passport #", "Visa #", "Expiry", "Days Remaining", "Status"],
            (ReportDashboardCategory.VisaExtension, "on-extension") =>
                ["Name", "Project", "Passport #", "App #", "App Date", "Days Remaining", "Project · State"],
            (ReportDashboardCategory.VisaExtension, "on-extension-by-period-category-type") =>
                ["Name", "Project", "Passport #", "App #", "App Date", "Days Remaining", "Period · Category · Type · State"],
            (ReportDashboardCategory.VisaExtension, "by-days-remaining") =>
                ["Name", "Project", "Passport #", "Visa #", "Expiry", "Days Remaining", "Status"],
            (ReportDashboardCategory.VisaExtension, "extension-result") =>
                ["Name", "Project", "Passport #", "App #", "App Date", "Project · State"],
            (ReportDashboardCategory.VisaExtension, "extension-result-by-period-category-type") =>
                ["Name", "Project", "Passport #", "App #", "App Date", "Period · Category · Type · State"],
            (ReportDashboardCategory.Travel, "by-month")           => ["Name", "Project", "App #",       "Travel Date",     "Month"],
            (ReportDashboardCategory.AddressOfResidence, "by-validity")     => ["Name", "Project", "Address", "Expiry", "Validity"],
            (ReportDashboardCategory.AddressOfResidence, "by-region")       => ["Name", "Project", "Address", "Expiry", "Region"],
            (ReportDashboardCategory.AddressOfResidence, "by-city")         => ["Name", "Project", "Address", "Expiry", "City"],
            (ReportDashboardCategory.AddressOfResidence, "by-address-type") => ["Name", "Project", "Address", "Expiry", "Address Type"],
            (ReportDashboardCategory.AddressOfResidence, "by-address")      => ["Name", "Project", "Region · City", "Expiry", "Address"],
            (ReportDashboardCategory.WorkPermit, "active-by-project")  =>
                ["№", "F.A.A", "Doglan ýyly we raýatlygy", "Pasport belgesi we möhleti", "Bilimi we okan ýeri", "Bilimine görä hünäri", "Wezipesi", "Türkmenistandaky anyk ýaşaýan salgysy", "Rugsatnama belgesi we möhleti", "Wiza belgesi we möhleti", "Bellik"],
            (ReportDashboardCategory.WorkPermit, WorkPermitMaglumat2Key)  =>
                ["№", "F.A.A", "Doglan ýyly we raýatlygy", "Pasport belgesi we möhleti", "Bilimi we okan ýeri", "Bilimine görä hünäri", "Wezipesi", "Türkmenistandaky anyk ýaşaýan salgysy", "Rugsatnama belgesi we möhleti", "Rugsat berlen ýerler", "Wiza belgesi we möhleti", "Bellik"],
            (ReportDashboardCategory.WorkPermit, WorkPermitMaglumat3Key)  =>
                ["№", "F.A.A", "Doglan ýyly we raýatlygy", "Pasport belgesi we möhleti", "Bilimi we okan ýeri", "Bilimine görä hünäri", "Wezipesi", "Türkmenistandaky anyk ýaşaýan salgysy", "Rugsatnama belgesi we möhleti", "Rugsat berlen ýerler", "Goşmaça barjak ýerleri", "Wiza belgesi we möhleti", "Bellik"],
            (ReportDashboardCategory.WorkPermit, WorkPermitSanawKey) =>
                ["№", "Familiýasy", "Ady", "Doglan senesi we ýeri", "Jynsy", "Raýatlygy", "Pasport belgesi we möhleti", "Bilimi we okan ýeri", "Bilimine görä hünäri", "Wezipesi", "Möhleti we gezekligi", "Türkmenistandaky salgysy", "Daşary ýurtdaky salgysy", "Taslamasy", "Maşgala agzalary", "Adam sany"],
            (ReportDashboardCategory.WorkPermit, WorkPermitCalismaIzniListesiKey) =>
                ReportDashboardWorkPermitCalismaExcel.Headers,
            (ReportDashboardCategory.WorkPermit, WorkPermitKotaOranimizKey) =>
                ReportDashboardWorkPermitKotaExcel.ScreenHeaders,
            (ReportDashboardCategory.WorkPermit, WorkPermitPersonelSayiKey) =>
                ReportDashboardWorkPermitPersonelSayiExcel.Headers,
            (ReportDashboardCategory.WorkPermit, "on-extension") => ["Name", "Project", "App #", "App Date", "Project · State"],
            (ReportDashboardCategory.WorkPermit, "extension-result") => ["Name", "Project", "App #", "App Date", "Project · State"],
            (ReportDashboardCategory.WorkPermit, "by-status")         => ["Name", "Project", "WP Number",   "Expiry", "Status"],
            (ReportDashboardCategory.WorkPermit, "by-days-remaining") => ["Name", "Project", "WP Number",   "Expiry", "Days Remaining"],
            (ReportDashboardCategory.Invitation, "ready-by-project")
                or (ReportDashboardCategory.Invitation, InvitationReadyFmKey) =>
                ActiveInvitationHeaders(null),
            (ReportDashboardCategory.Invitation, "ready-by-period-category") =>
                ActiveInvitationHeaders("Period · Category · Type"),
            (ReportDashboardCategory.Invitation, "expired-invitation")
                or (ReportDashboardCategory.Invitation, InvitationExpiredFmKey) =>
                ActiveInvitationHeaders(null),
            (ReportDashboardCategory.Invitation, "cancelled-invitation")
                or (ReportDashboardCategory.Invitation, InvitationCancelledFmKey) =>
                ["Full name", "Project", "Invitation #", "Issued date", "Valid Until", "Visa Period", "App #", "Date", "Migration"],
            (ReportDashboardCategory.Invitation, "in-process")
                or (ReportDashboardCategory.Invitation, InvitationInProcessFmKey) => InvitationProcessHeaders(),
            (ReportDashboardCategory.Invitation, InvitationInProcessLongKey)
                or (ReportDashboardCategory.Invitation, InvitationInProcessLongFmKey) => InvitationProcessLongHeaders(),
            (ReportDashboardCategory.Invitation, "in-process-by-period-category-type") =>
                InvitationProcessHeaders(),
            (ReportDashboardCategory.Invitation, "process-result") => ["Name", "Project", "App #", "App Date", "Project · State"],
            (ReportDashboardCategory.Invitation, "process-result-by-period-category-type") =>
                ["Name", "Project", "App #", "App Date", "Period · Category · Type · State"],
            // Legacy keys (remapped in LoadInvitation)
            (ReportDashboardCategory.Invitation, "rejected-by-project") => ["Name", "Project", "App #", "App Date", "Project · State"],
            (ReportDashboardCategory.Invitation, "rejected-by-period-category-type") =>
                ["Name", "Project", "App #", "App Date", "Period · Category · Type · State"],
            (ReportDashboardCategory.Invitation, "used")
                or (ReportDashboardCategory.Invitation, InvitationUsedFmKey) => UsedInvitationHeaders(includeChart: false),
            (ReportDashboardCategory.Invitation, "used-by-period-category-type") =>
                UsedInvitationHeaders(includeChart: true),
            (ReportDashboardCategory.Invitation, "valid-until") => ["Name", "Project", "Invitation #", "Expiry", "Valid Until"],
            (ReportDashboardCategory.Invitation, "expired") => ["Name", "Project", "Invitation #", "Expiry", "Valid Until"],
            (ReportDashboardCategory.Invitation, "issued-inv") => ["Name", "Project", "Invitation #", "Expiry", "Project"],
            (ReportDashboardCategory.Education, "by-level")     => ["Name", "Project", "Institution", "Grad Year", "Level"],
            (ReportDashboardCategory.Education, "by-country")   => ["Name", "Project", "Institution", "Grad Year", "Country"],
            (ReportDashboardCategory.Education, "by-specialty") => ["Name", "Project", "Institution", "Grad Year", "Speciality"],
            (ReportDashboardCategory.PositionHistory, "by-position")        => ["Name", "Project", "Visa Position", "Start", "Visa Position"],
            (ReportDashboardCategory.PositionHistory, "by-actual-position") => ["Name", "Project", "Visa Position", "Start", "Actual Position"],
            (ReportDashboardCategory.Subcontractor, "by-company")    => ["Name", "Project", "Role", "Hire Date", "Company"],
            (ReportDashboardCategory.MedicalRecord, "by-validity")   => ["Name", "Project", "Document #", "Expiry", "Validity"],
            (ReportDashboardCategory.IncompletePersons, "by-missing-area") =>
                ["Person", "Person type", "Missing areas", "Notes", "Marked"],
            (ReportDashboardCategory.PersonSearch, _) =>
                ["Name", "Project", "Personal number", "Passport #", "Visa expiry", "Status"],
            _ => DefaultTableHeaders(category)
        };

    private static string[] DefaultTableHeaders(ReportDashboardCategory category) => category switch
    {
        ReportDashboardCategory.ApplicationViaMinistry
            or ReportDashboardCategory.ApplicationDirectMigration =>
            ["Name", "Project", "App #", "App Date", "State"],
        ReportDashboardCategory.VisaExtension    => ["Name", "Project", "Current Expiry",  "Requested Until", "Status"],
        ReportDashboardCategory.Invitation       => ["Name", "Project", "Invitation #",    "Issue Date",      "Status"],
        ReportDashboardCategory.Registration     => ["Name", "Project", "Visa #",          "Expiry",          "Process State"],
        ReportDashboardCategory.WorkPermit       => ["Name", "Project", "WP Number",       "Expiry",          "Status"],
        ReportDashboardCategory.Travel           => ["Name", "Project", "App #",           "Travel Date",     "Status"],
        ReportDashboardCategory.AddressOfResidence => ["Name", "Project", "Address",         "Expiry",          "Validity"],
        ReportDashboardCategory.BorderZone       => ["Name", "Project", "BZ Number",       "Valid Until",     "Status"],
        ReportDashboardCategory.Passport         => ["Name", "Project", "Passport #",      "Expiry",          "Validity"],
        ReportDashboardCategory.Education        => ["Name", "Project", "Institution",     "Grad Year",       "Level"],
        ReportDashboardCategory.PositionHistory  => ["Name", "Project", "Position",        "Start",           "Status"],
        ReportDashboardCategory.Subcontractor    => ["Name", "Project", "Role",            "Hire Date",       "Company"],
        ReportDashboardCategory.MedicalRecord   => ["Name", "Project", "Document #",      "Expiry",          "Validity"],
        ReportDashboardCategory.IncompletePersons =>
            ["Person", "Person type", "Missing areas", "Notes", "Marked"],
        ReportDashboardCategory.PersonSearch =>
            ["Name", "Project", "Personal number", "Passport #", "Visa expiry", "Status"],
        _ => ["Name", "Project", "Info", "Date", "Status"]
    };

    // ---- Criteria builder ------------------------------------------------

    public static string BuildListCriteria(
        ReportDashboardPersonType personType,
        ReportDashboardCategory category,
        string? projectKey,
        string? statusLabel,
        bool includeArchivedPersons = false,
        string? subReport = null,
        bool oneLastValidVisaPerPerson = false,
        string? searchTerm = null)
    {
        if (SuppressesSubReportsForPersonType(category, personType)
            && !IsFamilySubReport(subReport))
            return "False";

        personType = ResolveEffectivePersonType(category, personType, subReport);

        var usesVisaUzatilanlar = category == ReportDashboardCategory.VisaExtension
            && IsVisaUzatilanlarSubReport(subReport);
        var usesVisaAktiv = category == ReportDashboardCategory.VisaExtension
            && IsVisaAktivPersonellerSubReport(subReport);
        var usesVisaActive = category == ReportDashboardCategory.VisaExtension
            && UsesVisaActiveListView(subReport);
        var usesExtRequired = category == ReportDashboardCategory.VisaExtension
            && UsesVisaExtensionRequiredListView(subReport);
        var usesByDays = category == ReportDashboardCategory.VisaExtension
            && UsesVisaByDaysRemainingListView(subReport);
        var usesAppProgressDedicated = category == ReportDashboardCategory.VisaExtension
            && UsesVisaAppProgressDedicatedListView(subReport);
        var usesAppViaMinistryRd =
            category == ReportDashboardCategory.ApplicationViaMinistry
            && UsesApplicationViaMinistryRdListView(subReport);
        var usesAppDirectMigrationRd =
            category == ReportDashboardCategory.ApplicationDirectMigration
            && UsesApplicationDirectMigrationRdListView(subReport);
        var usesRegistrationOnProcess = category == ReportDashboardCategory.Registration
            && IsRegistrationOnProcessSubReport(subReport);
        var usesRegistrationOturumSayisi = category == ReportDashboardCategory.Registration
            && IsRegistrationOturumSayisiSubReport(subReport);
        var usesRegistrationRd = category == ReportDashboardCategory.Registration
            && !usesRegistrationOnProcess
            && !usesRegistrationOturumSayisi;
        var usesRdVisaRow = usesVisaActive || usesExtRequired || usesByDays;
        var usesRdAppRow = usesAppViaMinistryRd || usesAppDirectMigrationRd;
        var usesIncompletePersonsRd = category == ReportDashboardCategory.IncompletePersons;
        var usesPersonSearchRd = category == ReportDashboardCategory.PersonSearch;
        var usesInvitationReady = category == ReportDashboardCategory.Invitation
            && IsInvitationReadySubReport(subReport);
        var usesInvitationExpired = category == ReportDashboardCategory.Invitation
            && IsInvitationExpiredSubReport(subReport);
        var usesInvitationCancelled = category == ReportDashboardCategory.Invitation
            && IsInvitationCancelledSubReport(subReport);
        var usesInvitationProcess = category == ReportDashboardCategory.Invitation
            && IsInvitationProcessSubReport(subReport);
        var usesInvitationUsed = category == ReportDashboardCategory.Invitation
            && IsInvitationUsedSubReport(subReport);
        var usesWorkPermitMaglumat = category == ReportDashboardCategory.WorkPermit
            && IsWorkPermitMaglumatSubReport(subReport);
        var usesWorkPermitSanaw = category == ReportDashboardCategory.WorkPermit
            && string.Equals(subReport, WorkPermitSanawKey, StringComparison.OrdinalIgnoreCase);
        var usesWorkPermitCalisma = category == ReportDashboardCategory.WorkPermit
            && string.Equals(subReport, WorkPermitCalismaIzniListesiKey, StringComparison.OrdinalIgnoreCase);
        var usesWorkPermitPersonelSayi = category == ReportDashboardCategory.WorkPermit
            && string.Equals(subReport, WorkPermitPersonelSayiKey, StringComparison.OrdinalIgnoreCase);

        string roleCriteria;
        if (usesPersonSearchRd)
        {
            roleCriteria = IsAllPersonTypes(personType)
                ? "True"
                : $"[PersonRoleCode] = {(int)ToPersonRole(personType)}";

            var searchCriteria = BuildPersonSearchCriteria(searchTerm);
            if (!string.IsNullOrEmpty(searchCriteria))
                roleCriteria = $"({roleCriteria}) And ({searchCriteria})";
        }
        else if (usesIncompletePersonsRd)
        {
            roleCriteria = IsAllPersonTypes(personType)
                ? "True"
                : $"[PersonRoleCode] = {(int)ToPersonRole(personType)}";
        }
        else if (usesAppProgressDedicated || usesRdAppRow || usesRegistrationRd)
        {
            // Population baked into dedicated SQL views.
            roleCriteria = IsAllPersonTypes(personType)
                ? "[IsArchived] = False"
                : $"[IsArchived] = False And [PersonRoleCode] = {(int)ToPersonRole(personType)}";
        }
        else if (usesRdVisaRow || usesVisaAktiv || usesVisaUzatilanlar)
        {
            roleCriteria = IsAllPersonTypes(personType)
                ? "[IsArchived] = False"
                : $"[IsArchived] = False And [PersonRoleCode] = {(int)ToPersonRole(personType)}";
            if ((usesVisaActive || usesByDays) && oneLastValidVisaPerPerson)
                roleCriteria = $"({roleCriteria}) And [IsOneLastValidPerPerson] = True";
        }
        else if (usesInvitationReady || usesInvitationExpired || usesInvitationCancelled || usesInvitationProcess || usesInvitationUsed)
        {
            roleCriteria = IsAllPersonTypes(personType)
                ? "[IsArchived] = False"
                : $"[IsArchived] = False And [PersonRoleCode] = {(int)ToPersonRole(personType)}";
            if (usesInvitationProcess
                && !string.Equals(subReport, "in-process-by-period-category-type", StringComparison.OrdinalIgnoreCase))
            {
                var period = IsInvitationProcessLongSubReport(subReport)
                    ? "[IsShortVisaPeriod] = False"
                    : "[IsShortVisaPeriod] = True";
                roleCriteria = $"({roleCriteria}) And ({period})";
            }
        }
        else if (usesWorkPermitPersonelSayi || usesRegistrationOturumSayisi)
        {
            roleCriteria = "[IsArchived] = False";
            if (!IsAllPersonTypes(personType))
                roleCriteria = $"({roleCriteria}) And [PersonRoleCode] = {(int)ToPersonRole(personType)}";
        }
        else if (IsAllPersonTypes(personType))
        {
            roleCriteria = category is ReportDashboardCategory.VisaExtension
                or ReportDashboardCategory.Passport
                or ReportDashboardCategory.Invitation
                or ReportDashboardCategory.WorkPermit
                or ReportDashboardCategory.BorderZone
                or ReportDashboardCategory.Travel
                or ReportDashboardCategory.AddressOfResidence
                or ReportDashboardCategory.Education
                or ReportDashboardCategory.PositionHistory
                or ReportDashboardCategory.MedicalRecord
                ? "Person is not null"
                : IsApplicationCategory(category) || usesRegistrationOnProcess
                ? "True"
                : PersonRoleCriteria(personType);
        }
        else
        {
            roleCriteria = category == ReportDashboardCategory.VisaExtension
                || category == ReportDashboardCategory.Passport
                || category == ReportDashboardCategory.Education
                || category == ReportDashboardCategory.PositionHistory
                || category == ReportDashboardCategory.AddressOfResidence
                || category == ReportDashboardCategory.MedicalRecord
                    ? $"Person is not null And [{PersonRolePath(category)}] = ##Enum#Visa2026.Module.BusinessObjects.PersonRecordRole,{ToPersonRole(personType)}#"
                    : category == ReportDashboardCategory.Invitation
                        || category == ReportDashboardCategory.WorkPermit
                        || category == ReportDashboardCategory.BorderZone
                        || category == ReportDashboardCategory.Travel
                        ? $"Person is not null And [Person.PersonRole] = ##Enum#Visa2026.Module.BusinessObjects.PersonRecordRole,{ToPersonRole(personType)}#"
                        : IsApplicationCategory(category) || usesRegistrationOnProcess
                        ? "True"
                        : PersonRoleCriteria(personType);
        }

        // Domain ApplicationProfileInstance ListViews only (not dedicated vw_rd_* ApplicationProfileInstance rows).
        if ((IsApplicationCategory(category) && !usesRdAppRow) || usesRegistrationOnProcess)
        {
            if (usesRegistrationOnProcess)
            {
                roleCriteria =
                    $"({roleCriteria}) And [ApplicationProfile.ActionFamily] = ##Enum#Visa2026.Module.BusinessObjects.ApplicationProfileActionFamily,Registration#";
            }
            else
            {
                var routeCriteria = category == ReportDashboardCategory.ApplicationViaMinistry
                    ? ApplicationProfileInstanceProgressRouteNavigation.CriteriaViaMinistries
                    : ApplicationProfileInstanceProgressRouteNavigation.CriteriaDirectMigration;
                roleCriteria = $"({roleCriteria}) And ({routeCriteria})";
            }
        }

        if (!string.IsNullOrWhiteSpace(projectKey) && projectKey != "All")
        {
            var projectCriteria = usesAppProgressDedicated || usesRdVisaRow || usesRdAppRow
                    || usesIncompletePersonsRd || usesPersonSearchRd || usesRegistrationRd
                    || usesInvitationReady || usesInvitationExpired || usesInvitationCancelled || usesInvitationProcess || usesInvitationUsed
                    || usesWorkPermitMaglumat
                    || usesWorkPermitSanaw
                    || usesWorkPermitCalisma
                    || usesWorkPermitPersonelSayi
                    || usesRegistrationOturumSayisi
                    || usesVisaAktiv
                    || usesVisaUzatilanlar
                ? $"[ProjectName] = '{Escape(projectKey)}' Or [ProjectNameTm] = '{Escape(projectKey)}' Or [ProjectNameRaw] = '{Escape(projectKey)}'"
                : category switch
                {
                    ReportDashboardCategory.ApplicationViaMinistry
                        or ReportDashboardCategory.ApplicationDirectMigration
                        or ReportDashboardCategory.Registration =>
                        $"[ProjectContract.Name] = '{Escape(projectKey)}' Or [ProjectContract.NameTm] = '{Escape(projectKey)}'",
                    ReportDashboardCategory.Subcontractor =>
                        $"[ProjectContract.Name] = '{Escape(projectKey)}' Or [ProjectContract.NameTm] = '{Escape(projectKey)}'",
                    ReportDashboardCategory.VisaExtension =>
                        $"[Application.ProjectContract.Name] = '{Escape(projectKey)}' Or [Application.ProjectContract.NameTm] = '{Escape(projectKey)}'",
                    ReportDashboardCategory.Invitation =>
                        $"[Invitation.ApplicationProfileInstance.ProjectContract.Name] = '{Escape(projectKey)}' Or [Invitation.ApplicationProfileInstance.ProjectContract.NameTm] = '{Escape(projectKey)}'",
                    ReportDashboardCategory.WorkPermit =>
                        $"[WorkPermit.ApplicationProfileInstance.ProjectContract.Name] = '{Escape(projectKey)}' Or [WorkPermit.ApplicationProfileInstance.ProjectContract.NameTm] = '{Escape(projectKey)}'",
                    ReportDashboardCategory.BorderZone =>
                        $"[BorderZone.ApplicationProfileInstance.ProjectContract.Name] = '{Escape(projectKey)}' Or [BorderZone.ApplicationProfileInstance.ProjectContract.NameTm] = '{Escape(projectKey)}'",
                    ReportDashboardCategory.Travel =>
                        $"[Application.ProjectContract.Name] = '{Escape(projectKey)}' Or [Application.ProjectContract.NameTm] = '{Escape(projectKey)}'",
                    ReportDashboardCategory.Passport
                        or ReportDashboardCategory.Education
                        or ReportDashboardCategory.PositionHistory
                        or ReportDashboardCategory.AddressOfResidence
                        or ReportDashboardCategory.MedicalRecord =>
                        $"[Person.ProjectContract.Name] = '{Escape(projectKey)}' Or [Person.ProjectContract.NameTm] = '{Escape(projectKey)}'",
                    _ => "True"
                };
            roleCriteria = $"({roleCriteria}) And ({projectCriteria})";
        }

        if (!string.IsNullOrWhiteSpace(statusLabel))
        {
            if (UsesApplicationViaMinistryRdListView(subReport)
                && category == ReportDashboardCategory.ApplicationViaMinistry)
            {
                // Chart Status = Project · State or Period · Category · Type · State;
                // view StatusLabel is process alone (ministry suffix may be chart-only).
                var parts = statusLabel.Split(" · ", StringSplitOptions.None);
                if (parts.Length >= 4 && UsesApplicationViaMinistryRdByPeriodCategoryType(subReport))
                {
                    var statePart = parts[^1].Trim();
                    var stateCore = statePart;
                    var dash = statePart.IndexOf(" - ", StringComparison.Ordinal);
                    if (dash >= 0)
                        stateCore = statePart[..dash].Trim();
                    var stateCrit =
                        $"[StatusLabel] = '{Escape(statePart)}' Or [StatusLabel] = '{Escape(stateCore)}' Or StartsWith([StatusLabel], '{Escape(stateCore)}') Or [CurrentState.Name] = '{Escape(stateCore)}'";
                    roleCriteria =
                        $"({roleCriteria}) And [PeriodLabel] = '{Escape(parts[0].Trim())}' And [CategoryLabel] = '{Escape(parts[1].Trim())}' And [TypeLabel] = '{Escape(parts[2].Trim())}' And ({stateCrit})";
                }
                else if (parts.Length >= 2)
                {
                    var projectPart = parts[0].Trim();
                    var statePart = string.Join(" · ", parts.Skip(1)).Trim();
                    var stateCore = statePart;
                    var dash = statePart.IndexOf(" - ", StringComparison.Ordinal);
                    if (dash >= 0)
                        stateCore = statePart[..dash].Trim();
                    var stateCrit =
                        $"[StatusLabel] = '{Escape(statePart)}' Or [StatusLabel] = '{Escape(stateCore)}' Or StartsWith([StatusLabel], '{Escape(stateCore)}') Or [CurrentState.Name] = '{Escape(stateCore)}'";
                    var projectCrit = string.Equals(projectPart, "(No project)", StringComparison.OrdinalIgnoreCase)
                        ? "([ProjectName] = '' Or [ProjectName] Is Null Or [ProjectName] = '(No project)')"
                        : $"[ProjectName] = '{Escape(projectPart)}'";
                    roleCriteria = $"({roleCriteria}) And ({projectCrit}) And ({stateCrit})";
                }
                else
                {
                    roleCriteria = $"({roleCriteria}) And [StatusLabel] = '{Escape(statusLabel)}'";
                }
            }
            else if (UsesApplicationDirectMigrationRdListView(subReport)
                && category == ReportDashboardCategory.ApplicationDirectMigration)
            {
                // Chart Status = ApplicationProfileInstance Type · StatusListLabel; view StatusLabel is process alone.
                var parts = statusLabel.Split(" · ", StringSplitOptions.None);
                if (parts.Length >= 2)
                {
                    var typePart = parts[0].Trim();
                    var statePart = string.Join(" · ", parts.Skip(1)).Trim();
                    var stateCore = statePart;
                    var dash = statePart.IndexOf(" - ", StringComparison.Ordinal);
                    if (dash >= 0)
                        stateCore = statePart[..dash].Trim();
                    var stateCrit =
                        $"[StatusLabel] = '{Escape(statePart)}' Or [StatusLabel] = '{Escape(stateCore)}' Or StartsWith([StatusLabel], '{Escape(stateCore)}') Or [CurrentState.Name] = '{Escape(stateCore)}'";
                    var typeCrit = string.Equals(typePart, "(No type)", StringComparison.OrdinalIgnoreCase)
                        ? "([ApplicationTypeLabel] = '' Or [ApplicationTypeLabel] Is Null Or [ApplicationTypeLabel] = '(No type)')"
                        : $"[ApplicationTypeLabel] = '{Escape(typePart)}'";
                    roleCriteria = $"({roleCriteria}) And ({typeCrit}) And ({stateCrit})";
                }
                else
                {
                    roleCriteria = $"({roleCriteria}) And [StatusLabel] = '{Escape(statusLabel)}'";
                }
            }
            else if (usesAppProgressDedicated || usesVisaActive || usesVisaAktiv || usesVisaUzatilanlar)
            {
                // Dedicated Active / OnExtension / ExtensionResult views expose StatusLabel.
                roleCriteria = $"({roleCriteria}) And [StatusLabel] = '{Escape(statusLabel)}'";
            }
            else if (usesExtRequired)
            {
                var mil = BuildMilestoneExpirationCriteria(statusLabel);
                if (!string.IsNullOrEmpty(mil))
                    roleCriteria = $"({roleCriteria}) And ({mil})";
            }
            else if (usesByDays)
            {
                roleCriteria = $"({roleCriteria}) And [StatusLabel] = '{Escape(statusLabel)}'";
            }
            else if (usesInvitationReady || usesInvitationExpired)
            {
                var field = string.Equals(subReport, "ready-by-period-category", StringComparison.OrdinalIgnoreCase)
                    ? "PeriodCategoryTypeLabel"
                    : "StatusLabel";
                roleCriteria = $"({roleCriteria}) And [{field}] = '{Escape(statusLabel)}'";
            }
            else if (usesInvitationCancelled)
            {
                roleCriteria = $"({roleCriteria}) And [StatusLabel] = '{Escape(statusLabel)}'";
            }
            else if (usesWorkPermitMaglumat || usesWorkPermitSanaw || usesWorkPermitCalisma || usesWorkPermitPersonelSayi || usesRegistrationOturumSayisi)
            {
                roleCriteria = $"({roleCriteria}) And [StatusLabel] = '{Escape(statusLabel)}'";
            }
            else if (usesInvitationUsed)
            {
                var field = string.Equals(subReport, "used-by-period-category-type", StringComparison.OrdinalIgnoreCase)
                    ? "PeriodCategoryTypeLabel"
                    : "StatusLabel";
                roleCriteria = $"({roleCriteria}) And [{field}] = '{Escape(statusLabel)}'";
            }
            else if (usesInvitationProcess)
            {
                var field = string.Equals(subReport, "in-process-by-period-category-type", StringComparison.OrdinalIgnoreCase)
                    ? "PeriodCategoryTypeLabel"
                    : "ChartStatusLabel";
                roleCriteria = $"({roleCriteria}) And [{field}] = '{Escape(statusLabel)}'";
            }
            else if (category == ReportDashboardCategory.VisaExtension)
            {
                var extStatus = BuildVisaExtensionStatusCriteria(subReport, statusLabel);
                if (!string.IsNullOrEmpty(extStatus))
                    roleCriteria = $"({roleCriteria}) And ({extStatus})";
            }
            else if (category == ReportDashboardCategory.Subcontractor)
            {
                var companyCriteria = string.Equals(statusLabel, "Unassigned", StringComparison.OrdinalIgnoreCase)
                    ? "[Subcontractor] is null"
                    : $"[Subcontractor.NameTm] = '{Escape(statusLabel)}' Or [Subcontractor.Name] = '{Escape(statusLabel)}'";
                roleCriteria = $"({roleCriteria}) And ({companyCriteria})";
            }
            else if (usesIncompletePersonsRd)
            {
                var flagCriteria = statusLabel switch
                {
                    PersonIncompleteDataLabels.PersonalData => "[MissingPersonalData] = True",
                    PersonIncompleteDataLabels.Passport => "[MissingPassport] = True",
                    PersonIncompleteDataLabels.Cv => "[MissingCv] = True",
                    PersonIncompleteDataLabels.Photo => "[MissingPhoto] = True",
                    PersonIncompleteDataLabels.Education => "[MissingEducation] = True",
                    PersonIncompleteDataLabels.Medical => "[MissingMedical] = True",
                    PersonIncompleteDataLabels.Address => "[MissingAddress] = True",
                    PersonIncompleteDataLabels.FamilyDocs => "[MissingFamilyDocs] = True",
                    PersonIncompleteDataLabels.Other => "[MissingOther] = True",
                    _ => "True"
                };
                roleCriteria = $"({roleCriteria}) And ({flagCriteria})";
            }
            else if (usesPersonSearchRd)
            {
                var statusCriteria = string.Equals(statusLabel, PersonSearchNoVisaLabel, StringComparison.OrdinalIgnoreCase)
                    ? "[StatusLabel] = '' Or [StatusLabel] Is Null Or [StatusLabel] = '" + Escape(PersonSearchNoVisaLabel) + "'"
                    : $"[StatusLabel] = '{Escape(statusLabel)}'";
                roleCriteria = $"({roleCriteria}) And ({statusCriteria})";
            }
            else if (usesRegistrationRd)
            {
                var statusField = IsRegistrationExpiringStateSubReport(subReport)
                    || IsRegistrationToBeCheckedOutSubReport(subReport)
                    ? "ExpiryBucketLabel"
                    : IsRegistrationToBeCheckedInSubReport(subReport)
                        ? "EntryBucketLabel"
                        : IsRegistrationCheckInByCitySubReport(subReport)
                            ? "CityLabel"
                            : IsRegistrationCheckInByProjectSubReport(subReport)
                                ? "ProjectName"
                                : "ProgressStateLabel";
                roleCriteria = $"({roleCriteria}) And [{statusField}] = '{Escape(statusLabel)}'";
            }
        }

        // Work Permit has no archived checkbox. Archived people stay off the list.
        if (category == ReportDashboardCategory.WorkPermit
            || (!includeArchivedPersons && SupportsIncludeArchivedPersons(category)))
        {
            var archivedCriteria = category switch
            {
                ReportDashboardCategory.WorkPermit =>
                    "[Person.IsArchived] = False",
                ReportDashboardCategory.Education =>
                    "[Person.IsArchived] = False",
                ReportDashboardCategory.AddressOfResidence =>
                    "[Person.IsArchived] = False",
                ReportDashboardCategory.Subcontractor =>
                    "[IsArchived] = False",
                ReportDashboardCategory.MedicalRecord =>
                    "[Person.IsArchived] = False",
                _ => "True"
            };
            roleCriteria = $"({roleCriteria}) And ({archivedCriteria})";
        }

        // Passport active sub-reports exclude archived persons.
        if (category == ReportDashboardCategory.Passport && !includeArchivedPersons)
            roleCriteria = $"({roleCriteria}) And ([Person.IsArchived] = False)";

        return roleCriteria;
    }

    /// <summary>
    /// Population filter for legacy shared <see cref="VwRdVisaAppProgress"/> (base view).
    /// Dedicated On Extension / Extension Result wrappers bake population into SQL — do not use for those BOs.
    /// </summary>
    public static string BuildVisaAppProgressPopulationCriteria(string? subReport)
    {
        var issued = ApplicationProfileInstanceProgressStateCodes.ProcessIssued;
        var cancelled = ApplicationProfileInstanceProgressStateCodes.ProcessCancelled;
        var rejected = ApplicationProfileInstanceProgressStateCodes.ProcessRejected;
        var terminal =
            $"([ProgressStateCode] In ('{issued}', '{cancelled}', '{rejected}') Or EndsWith([ProgressStateCode], '_REVIEW_REJECTED'))";
        if (subReport is "extension-result" or "extension-result-by-period-category-type")
            return terminal;

        // Visa On Extension: in-flight only (null / empty allowed); exclude terminal outcomes.
        return $"([ProgressStateCode] Is Null Or [ProgressStateCode] = '' Or Not ({terminal}))";
    }


    /// <summary>Status filter when Open ListView targets legacy <see cref="VwRdVisaAppProgress"/>.</summary>
    private static string? BuildVisaAppProgressStatusCriteria(string? subReport, string statusLabel)
    {
        var parts = statusLabel.Split(" · ", StringSplitOptions.None);
        if (parts.Length >= 2)
        {
            var state = Escape(parts[^1].Trim());
            var stateCrit =
                $"[CurrentState.Name] = '{state}' Or [ProgressStateLabel] = '{state}' Or StartsWith([ProgressStateLabel], '{state}')";
            if (subReport is "on-extension" or "extension-result")
            {
                var projectPart = parts[0].Trim();
                if (string.Equals(projectPart, "(No project)", StringComparison.OrdinalIgnoreCase))
                    return $"([ProjectName] = '' Or [ProjectName] Is Null) And ({stateCrit})";
                var project = Escape(projectPart);
                return $"([ProjectName] = '{project}' Or [ProjectNameTm] = '{project}') And ({stateCrit})";
            }

            // V variants: Period · Category · Type · State — match process state (last segment).
            return stateCrit;
        }

        var s = Escape(statusLabel);
        return $"[CurrentState.Name] = '{s}' Or [ProgressStateLabel] = '{s}'";
    }

    /// <summary>Legacy Status filter for shared <see cref="VwRdVisaByPeriod"/> (prefer StatusLabel on dedicated Active views).</summary>
    private static string? BuildVisaByPeriodStatusCriteria(string? subReport, string statusLabel)
    {
        if (subReport is "active-by-project")
        {
            if (string.Equals(statusLabel, "(No project)", StringComparison.OrdinalIgnoreCase))
                return "[ProjectName] = '' Or [ProjectName] Is Null";
            return $"[ProjectName] = '{Escape(statusLabel)}' Or [ProjectNameTm] = '{Escape(statusLabel)}'";
        }

        // Active Visa (V): Status = Period · Category · Type — filter by period label (first segment).
        var parts = statusLabel.Split(" · ", StringSplitOptions.None);
        if (parts.Length >= 1)
        {
            var period = Escape(parts[0].Trim());
            return $"[PeriodLabel] = '{period}'";
        }

        return null;
    }

    /// <summary>Status filter when Open ListView targets <see cref="VisaExtensionStatus"/> (nav fallback).</summary>
    private static string? BuildVisaExtensionStatusCriteria(string? subReport, string statusLabel)
    {
        var parts = statusLabel.Split(" · ", StringSplitOptions.None);
        if (parts.Length >= 2)
        {
            var state = Escape(parts[^1].Trim());
            if (subReport is "on-extension" or "extension-result")
            {
                var project = Escape(parts[0].Trim());
                return $"([Application.ProjectContract.Name] = '{project}' Or [Application.ProjectContract.NameTm] = '{project}') And [CurrentState.Name] = '{state}'";
            }

            // V variants: Period · Category · Type · State — match process state (last segment).
            return $"[CurrentState.Name] = '{state}'";
        }

        return $"[CurrentState.Name] = '{Escape(statusLabel)}'";
    }

    /// <summary>
    /// Approximate ExpirationDate window for Extension Required milestone labels ("0 days", "7 days", …).
    /// </summary>
    private static string? BuildMilestoneExpirationCriteria(string statusLabel)
    {
        if (!TryParseDaysLabel(statusLabel, out var milestone))
            return null;

        // Snap bounds mirror ReportDashboardQueryService.SnapDaysRemainingToMilestone.
        int[] milestones = [0, 7, 14, 30, 60, 90, 180, 365];
        if (milestone == 0)
        {
            return "[ExpirationDate] >= LocalDateTimeToday() And [ExpirationDate] < AddDays(LocalDateTimeToday(), 1)";
        }

        var idx = Array.IndexOf(milestones, milestone);
        if (idx < 1)
            return null;

        var lo = idx == 1
            ? 1
            : (milestones[idx - 1] + milestone) / 2 + 1;
        var hiExclusive = idx == milestones.Length - 1
            ? 10000
            : (milestone + milestones[idx + 1]) / 2 + 1;

        return $"[ExpirationDate] >= AddDays(LocalDateTimeToday(), {lo}) And [ExpirationDate] < AddDays(LocalDateTimeToday(), {hiExclusive})";
    }

    private static bool TryParseDaysLabel(string label, out int days)
    {
        days = 0;
        if (string.IsNullOrWhiteSpace(label))
            return false;
        var s = label.Trim();
        if (s.EndsWith(" days", StringComparison.OrdinalIgnoreCase))
            s = s[..^5].Trim();
        else if (s.EndsWith(" day", StringComparison.OrdinalIgnoreCase))
            s = s[..^4].Trim();
        return int.TryParse(s, System.Globalization.NumberStyles.Integer,
            System.Globalization.CultureInfo.InvariantCulture, out days);
    }

    private static string PersonRolePath(ReportDashboardCategory category) => "Person.PersonRole";

    private static string Escape(string value) => value.Replace("'", "''");
}
