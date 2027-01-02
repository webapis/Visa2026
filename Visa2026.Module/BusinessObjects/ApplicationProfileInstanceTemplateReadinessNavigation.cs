namespace Visa2026.Module.BusinessObjects;

/// <summary>Left-nav template readiness report: staged, via-ministry, and direct lists.</summary>
public static class ApplicationProfileInstanceTemplateReadinessNavigation
{
    public const string NavItemId = "Application_TemplateReadiness";

    public const string DashboardViewId = "Application_TemplateReadiness_DashboardView";

    public const string ListViewStaged = "Application_ListView_TemplateReadiness_Staged";

    public const string ListViewViaMinistries = "Application_ListView_TemplateReadiness_ViaMinistries";

    public const string ListViewDirectMigration = "Application_ListView_TemplateReadiness_DirectMigration";

    public const string Caption = "Template readiness";

    public const string CaptionStaged = "Staged applications";

    public const string CaptionViaMinistries = "Applications being agreed with ministries";

    public const string CaptionDirectMigration = "Applications not requiring agreement";

    public const string Legend =
        "0% none created · 1–99% incomplete · 100% complete · over 100% extra files";

    public const string PermissionPath =
        @"Application/NavigationItems/Items/Configuration/Items/Application_TemplateReadiness";

    public const string LegacyPermissionPath =
        @"Application/NavigationItems/Items/Application/Items/Application_TemplateReadiness";

    public static readonly string[] ListViewIds =
    [
        ListViewStaged,
        ListViewViaMinistries,
        ListViewDirectMigration,
    ];

    public static bool IsReportListView(string? viewId) =>
        viewId == ListViewStaged
        || viewId == ListViewViaMinistries
        || viewId == ListViewDirectMigration;

    /// <summary>
    /// Case fields that can decide This-profile template visibility on that list.
    /// A cell stays empty when that field does not decide visibility for the row's profile.
    /// A template with no Case filter stays visible on every instance of its profile.
    /// </summary>
    public static string[] VisibilityColumns(string? viewId)
    {
        if (viewId == ListViewViaMinistries)
        {
            return
            [
                nameof(ApplicationProfileInstance.TemplateVisibilityProjectDisplay),
                nameof(ApplicationProfileInstance.TemplateVisibilityDepartmentDisplay),
            ];
        }

        if (viewId == ListViewDirectMigration)
        {
            return
            [
                nameof(ApplicationProfileInstance.TemplateVisibilityMigrationServiceDisplay),
                nameof(ApplicationProfileInstance.TargetApplicationTypeDisplay),
                nameof(ApplicationProfileInstance.TemplateVisibilityContractorMinistryDisplay),
                nameof(ApplicationProfileInstance.TemplateVisibilityGuramaDisplay),
            ];
        }

        return
        [
            nameof(ApplicationProfileInstance.TargetApplicationTypeDisplay),
            nameof(ApplicationProfileInstance.TemplateVisibilityContractorMinistryDisplay),
            nameof(ApplicationProfileInstance.TemplateVisibilityGuramaDisplay),
            nameof(ApplicationProfileInstance.TemplateVisibilityProjectDisplay),
            nameof(ApplicationProfileInstance.TemplateVisibilityDepartmentDisplay),
            nameof(ApplicationProfileInstance.TemplateVisibilityMigrationServiceDisplay),
        ];
    }
}