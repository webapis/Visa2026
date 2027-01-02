#nullable enable

using System;
using Visa2026.Module.BusinessObjects;

namespace Visa2026.Module.Services.WordReports;

/// <summary>
/// Visibility values shown on the template readiness report.
/// Created templates count only when these case values match the template.
/// </summary>
public static class ApplicationProfileInstanceTemplateVisibilityDisplay
{
    public static bool UsesSeretmezlikCaseFields(ApplicationProfileInstance? application) =>
        ApplicationProfileConfigurationResolver.IsSeretmezlikInstance(application);

    public static bool UsesProjectCaseFields(ApplicationProfileInstance? application) =>
        !UsesSeretmezlikCaseFields(application)
        && ApplicationProfileConfigurationResolver.GetProgressRoute(application)
            == ApplicationProfileInstanceProgressRouteKind.ViaMinistries;

    public static bool UsesMigrationServiceCaseField(ApplicationProfileInstance? application) =>
        !UsesSeretmezlikCaseFields(application)
        && ApplicationProfileConfigurationResolver.GetProgressRoute(application)
            == ApplicationProfileInstanceProgressRouteKind.DirectToMigrationService;

    public static string TargetApplicationType(ApplicationProfileInstance? application)
    {
        if (!UsesSeretmezlikCaseFields(application))
            return string.Empty;

        var target = ResolveTarget(application);
        var profile = target?.ApplicationProfile;
        if (profile == null
            && target?.ID is Guid targetId
            && targetId != Guid.Empty)
        {
            var objectSpace = ObjectSpaceHelper.Get(application) ?? ObjectSpaceHelper.Get(target);
            profile = objectSpace?.GetObjectByKey<ApplicationProfileInstance>(targetId)?.ApplicationProfile;
        }

        if (profile == null)
            return string.Empty;

        if (!string.IsNullOrWhiteSpace(profile.Name))
            return profile.Name.Trim();

        return profile.Code?.Trim() ?? string.Empty;
    }

    public static string ContractorMinistry(ApplicationProfileInstance? application)
    {
        if (!UsesSeretmezlikCaseFields(application))
            return string.Empty;

        return application?.ContractorMinistry?.Trim() ?? string.Empty;
    }

    public static string Gurama(ApplicationProfileInstance? application)
    {
        if (application == null || !UsesSeretmezlikCaseFields(application))
            return string.Empty;

        var ministry = application.SubmitToApprovingMinistry;
        if (ministry == null
            && application.SubmitToApprovingMinistryId is Guid ministryId
            && ministryId != Guid.Empty)
        {
            ministry = ObjectSpaceHelper.Get(application)?.GetObjectByKey<ApprovingMinistry>(ministryId);
        }

        if (ministry != null)
        {
            var shortName = ministry.ShortNameTm?.Trim();
            if (!string.IsNullOrWhiteSpace(shortName))
                return shortName;
            return ministry.NameTm?.Trim() ?? string.Empty;
        }

        if (application.SubmitToMigrationService != null
            || application.SubmitToMigrationServiceId is Guid migrationId && migrationId != Guid.Empty)
        {
            return ApplicationProfileSubmitToOrganizationHelper.StaticMigrationServiceDisplayName();
        }

        return string.Empty;
    }

    public static string ProjectContract(ApplicationProfileInstance? application)
    {
        if (!UsesProjectCaseFields(application))
            return string.Empty;

        return LookupName(application?.ProjectContract);
    }

    public static string Department(ApplicationProfileInstance? application)
    {
        if (!UsesProjectCaseFields(application))
            return string.Empty;

        return LookupName(application?.Department);
    }

    public static string MigrationService(ApplicationProfileInstance? application)
    {
        if (!UsesMigrationServiceCaseField(application))
            return string.Empty;

        return LookupName(application?.MigrationService);
    }

    private static string LookupName(LookupBase? lookup)
    {
        if (lookup == null)
            return string.Empty;

        if (!string.IsNullOrWhiteSpace(lookup.NameTm))
            return lookup.NameTm.Trim();

        return string.Empty;
    }

    private static ApplicationProfileInstance? ResolveTarget(ApplicationProfileInstance? application)
    {
        if (application?.TargetApplicationProfileInstance != null)
            return application.TargetApplicationProfileInstance;

        if (application?.TargetApplicationProfileInstanceId is not Guid id || id == Guid.Empty)
            return null;

        return ObjectSpaceHelper.Get(application)?.GetObjectByKey<ApplicationProfileInstance>(id);
    }
}
