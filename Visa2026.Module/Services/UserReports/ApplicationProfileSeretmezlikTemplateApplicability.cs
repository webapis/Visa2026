#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using DevExpress.ExpressApp;
using Microsoft.EntityFrameworkCore;
using Visa2026.Module.BusinessObjects;
using Visa2026.Module.Services;
using Visa2026.Module.Services.ApplicationProfileWizard;

namespace Visa2026.Module.Services.UserReports;

/// <summary>One Gurama iber choice for a Seretmezlik template wizard.</summary>
public sealed class ApplicationProfileTemplateGuramaLookupItem
{
    public string Value { get; init; } = string.Empty;
    public string DisplayName { get; init; } = string.Empty;
    public Guid? MinistryId { get; init; }
    public Guid? MigrationServiceId { get; init; }
}

/// <summary>
/// Seretmezlik profile-specific templates bind a target application type, an optional Contractor Ministry,
/// and a required Gurama iber. Empty Contractor Ministry means every contractor ministry.
/// Empty target type or Gurama iber on an older row stays visible until the template is saved again.
/// </summary>
public static class ApplicationProfileSeretmezlikTemplateApplicability
{
    public const string TargetTypeRequiredMessage =
        "Select the application type this Seretmezlik template is for.";

    public const string GuramaRequiredMessage =
        "Select the Gurama iber this Seretmezlik template is for.";

    public static bool IsSeretmezlik(ApplicationProfile? profile) =>
        ApplicationProfileConfigurationResolver.IsSeretmezlikProfile(profile);

    public static bool IsSeretmezlik(ApplicationProfileInstance? application) =>
        ApplicationProfileConfigurationResolver.IsSeretmezlikInstance(application);

    public static IReadOnlyList<ApplicationProfileWizardLookupItem> LoadTargetApplicationTypes(
        IObjectSpace? objectSpace)
    {
        if (objectSpace == null)
            return Array.Empty<ApplicationProfileWizardLookupItem>();

        return objectSpace.GetObjectsQuery<ApplicationProfile>()
            .AsEnumerable()
            .Where(profile => profile.IsActive && !IsSeretmezlik(profile) && profile.ID != Guid.Empty)
            .Select(profile => new ApplicationProfileWizardLookupItem
            {
                Id = profile.ID,
                DisplayName = string.IsNullOrWhiteSpace(profile.Name) ? profile.ID.ToString("D") : profile.Name.Trim(),
            })
            .OrderBy(item => item.DisplayName, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }

    public static IReadOnlyList<ApplicationProfileTemplateGuramaLookupItem> LoadGuramaItems(IObjectSpace? objectSpace)
    {
        if (objectSpace == null)
            return Array.Empty<ApplicationProfileTemplateGuramaLookupItem>();

        return ApplicationProfileSubmitToOrganizationHelper.ListLookupOptions(objectSpace)
            .Select(option =>
            {
                var isMigration = string.Equals(option.Detail, "migration", StringComparison.OrdinalIgnoreCase);
                return new ApplicationProfileTemplateGuramaLookupItem
                {
                    Value = isMigration
                        ? ApplicationProfileSubmitToOrganizationHelper.MigrationGenericValue
                        : ApplicationProfileSubmitToOrganizationHelper.MinistryValuePrefix + option.Id.ToString("D"),
                    DisplayName = option.DisplayName,
                    MinistryId = isMigration ? null : option.Id,
                    MigrationServiceId = isMigration ? option.Id : null,
                };
            })
            .ToList();
    }

    public static Guid? TargetProfileIdForInstance(
        IObjectSpace? objectSpace,
        ApplicationProfileInstance? instance)
    {
        if (instance == null)
            return null;

        var fromNav = instance.TargetApplicationProfileInstance?.ApplicationProfile?.ID;
        if (fromNav is Guid navId && navId != Guid.Empty)
            return navId;

        var targetId = instance.TargetApplicationProfileInstanceId
            ?? instance.TargetApplicationProfileInstance?.ID;
        if (objectSpace == null || targetId is not Guid id || id == Guid.Empty)
            return null;

        var loaded = objectSpace.GetObjectsQuery<ApplicationProfileInstance>()
            .Include(i => i.ApplicationProfile)
            .FirstOrDefault(i => i.ID == id);
        var profileId = loaded?.ApplicationProfile?.ID;
        return profileId is Guid value && value != Guid.Empty ? value : null;
    }

    public static string GuramaValueForInstance(ApplicationProfileInstance? instance) =>
        ApplicationProfileSubmitToOrganizationHelper.EncodeValue(instance);

    public static void DecodeGurama(
        string? value,
        IReadOnlyList<ApplicationProfileTemplateGuramaLookupItem>? lookups,
        out Guid? ministryId,
        out Guid? migrationServiceId)
    {
        ministryId = null;
        migrationServiceId = null;
        if (string.IsNullOrWhiteSpace(value))
            return;

        var match = lookups?.FirstOrDefault(item =>
            string.Equals(item.Value, value.Trim(), StringComparison.OrdinalIgnoreCase));
        if (match != null)
        {
            ministryId = match.MinistryId;
            migrationServiceId = match.MigrationServiceId;
            return;
        }

        if (!ApplicationProfileSubmitToOrganizationHelper.TryParseValue(value, out var kind, out var id))
            return;

        if (string.Equals(kind, "ministry", StringComparison.OrdinalIgnoreCase) && id != Guid.Empty)
            ministryId = id;
        else if (string.Equals(kind, "migration", StringComparison.OrdinalIgnoreCase))
            migrationServiceId = id;
    }

    public static string EncodeGurama(ApplicationProfileTemplate? template)
    {
        if (template == null)
            return string.Empty;

        var ministryId = template.ApplicableSubmitToApprovingMinistryId
            ?? template.ApplicableSubmitToApprovingMinistry?.ID;
        if (ministryId is Guid mid && mid != Guid.Empty)
            return ApplicationProfileSubmitToOrganizationHelper.MinistryValuePrefix + mid.ToString("D");

        var migrationId = template.ApplicableSubmitToMigrationServiceId
            ?? template.ApplicableSubmitToMigrationService?.ID;
        if (migrationId is Guid sid && sid != Guid.Empty)
            return ApplicationProfileSubmitToOrganizationHelper.MigrationGenericValue;

        return string.Empty;
    }

    public static bool Matches(
        ApplicationProfileTemplate template,
        ApplicationProfileInstance? application,
        IObjectSpace? objectSpace = null)
    {
        var requiredType = template.ApplicableTargetApplicationProfileId
            ?? template.ApplicableTargetApplicationProfile?.ID;
        if (requiredType is Guid typeId && typeId != Guid.Empty)
        {
            var instanceType = TargetProfileIdForInstance(objectSpace, application);
            if (instanceType is not Guid actual || actual != typeId)
                return false;
        }

        var requiredMinistry = CaseAddressAutocomplete.NormalizeDisplay(
            template.ApplicableContractorMinistry,
            CaseAddressAutocomplete.ContractorMinistryMaxLength);
        if (!string.IsNullOrEmpty(requiredMinistry))
        {
            var instanceMinistry = CaseAddressAutocomplete.NormalizeDisplay(
                application?.ContractorMinistry,
                CaseAddressAutocomplete.ContractorMinistryMaxLength);
            if (string.IsNullOrEmpty(instanceMinistry)
                || !string.Equals(
                    CaseAddressAutocomplete.FoldKey(requiredMinistry),
                    CaseAddressAutocomplete.FoldKey(instanceMinistry),
                    StringComparison.Ordinal))
                return false;
        }

        return MatchesGurama(template, application);
    }

    private static bool MatchesGurama(
        ApplicationProfileTemplate template,
        ApplicationProfileInstance? application)
    {
        var ministryId = template.ApplicableSubmitToApprovingMinistryId
            ?? template.ApplicableSubmitToApprovingMinistry?.ID;
        if (ministryId is Guid requiredMinistry && requiredMinistry != Guid.Empty)
        {
            var instanceMinistry = application?.SubmitToApprovingMinistryId
                ?? application?.SubmitToApprovingMinistry?.ID;
            return instanceMinistry is Guid actualMinistry && actualMinistry == requiredMinistry;
        }

        var migrationId = template.ApplicableSubmitToMigrationServiceId
            ?? template.ApplicableSubmitToMigrationService?.ID;
        if (migrationId is Guid requiredMigration && requiredMigration != Guid.Empty)
        {
            var instanceMigration = application?.SubmitToMigrationServiceId
                ?? application?.SubmitToMigrationService?.ID;
            return instanceMigration is Guid actualMigration && actualMigration != Guid.Empty;
        }

        return true;
    }

    public static void Apply(
        ApplicationProfileTemplate template,
        IObjectSpace? objectSpace,
        ApplicationProfileTemplateCatalogScope catalogScope,
        Guid? targetApplicationProfileId,
        string? contractorMinistry,
        Guid? submitToApprovingMinistryId,
        Guid? submitToMigrationServiceId)
    {
        ArgumentNullException.ThrowIfNull(template);
        ClearContractAndService(template);
        ClearGurama(template);

        if (catalogScope != ApplicationProfileTemplateCatalogScope.ProfileSpecific)
        {
            ClearSeretmezlik(template);
            return;
        }

        if (targetApplicationProfileId is not Guid typeId || typeId == Guid.Empty)
            throw new UserFriendlyException(TargetTypeRequiredMessage);

        template.ApplicableTargetApplicationProfileId = typeId;
        template.ApplicableTargetApplicationProfile = objectSpace?.GetObjectByKey<ApplicationProfile>(typeId);

        var ministry = CaseAddressAutocomplete.NormalizeDisplay(
            contractorMinistry,
            CaseAddressAutocomplete.ContractorMinistryMaxLength);
        template.ApplicableContractorMinistry = string.IsNullOrEmpty(ministry) ? null : ministry;

        if (submitToApprovingMinistryId is Guid guramaMinistryId && guramaMinistryId != Guid.Empty)
        {
            template.ApplicableSubmitToApprovingMinistryId = guramaMinistryId;
            template.ApplicableSubmitToApprovingMinistry = objectSpace?.GetObjectByKey<ApprovingMinistry>(guramaMinistryId);
            return;
        }

        if (submitToMigrationServiceId is Guid migrationId && migrationId != Guid.Empty)
        {
            template.ApplicableSubmitToMigrationServiceId = migrationId;
            template.ApplicableSubmitToMigrationService = objectSpace?.GetObjectByKey<MigrationService>(migrationId);
            return;
        }

        if (submitToMigrationServiceId.HasValue)
        {
            var resolved = objectSpace?.GetObjectsQuery<MigrationService>()
                .AsEnumerable()
                .OrderBy(m => m.NameTm ?? m.Code ?? string.Empty, StringComparer.CurrentCultureIgnoreCase)
                .Select(m => m.ID)
                .FirstOrDefault() ?? Guid.Empty;
            if (resolved == Guid.Empty)
                throw new UserFriendlyException(GuramaRequiredMessage);

            template.ApplicableSubmitToMigrationServiceId = resolved;
            template.ApplicableSubmitToMigrationService = objectSpace?.GetObjectByKey<MigrationService>(resolved);
            return;
        }

        throw new UserFriendlyException(GuramaRequiredMessage);
    }

    public static void ClearSeretmezlik(ApplicationProfileTemplate template)
    {
        template.ApplicableTargetApplicationProfile = null;
        template.ApplicableTargetApplicationProfileId = null;
        template.ApplicableSubmitToApprovingMinistry = null;
        template.ApplicableSubmitToApprovingMinistryId = null;
        template.ApplicableSubmitToMigrationService = null;
        template.ApplicableSubmitToMigrationServiceId = null;
        template.ApplicableContractorMinistry = null;
    }

    private static void ClearGurama(ApplicationProfileTemplate template)
    {
        template.ApplicableSubmitToApprovingMinistry = null;
        template.ApplicableSubmitToApprovingMinistryId = null;
        template.ApplicableSubmitToMigrationService = null;
        template.ApplicableSubmitToMigrationServiceId = null;
    }

    private static void ClearContractAndService(ApplicationProfileTemplate template)
    {
        template.ApplicableProjectContract = null;
        template.ApplicableProjectContractId = null;
        template.ApplicableDepartment = null;
        template.ApplicableDepartmentId = null;
        template.ApplicableMigrationService = null;
        template.ApplicableMigrationServiceId = null;
    }
}