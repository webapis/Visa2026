using System;
using System.Linq;
using Visa2026.Module.Services;
using Visa2026.Module.Services.ApplicationPersonRoster;

namespace Visa2026.Module.BusinessObjects;

/// <summary>
/// Effective ApplicationProfileInstance configuration: <see cref="Application.ApplicationProfile"/> first,
/// deprecated <see cref="Application.ApplicationType"/> fallback during dual-read (slice 6).
/// Inverse of <see cref="DatabaseUpdate.ApplicationProfileFromApplicationTypeMapper"/> where mapped.
/// </summary>
public static class ApplicationProfileConfigurationResolver
{
    public static ApplicationProfileInstanceProgressRouteKind? GetProgressRoute(ApplicationProfileInstance? application)
    {
        if (application == null)
            return null;

        // Submit-to-organization profiles never use Approval-leg Via graphs.
        if (IsSubmitToOrganizationProfile(application.ApplicationProfile))
            return ApplicationProfileInstanceProgressRouteKind.DirectToMigrationService;

        if (application.CreationProgressRoute.HasValue)
            return application.CreationProgressRoute.Value;

        // Dual-list Seretmezlik legacy: Via create stamped approval legs while template ProgressRoute is Direct.
        if (HasPersistedViaMinistryEvidence(application))
            return ApplicationProfileInstanceProgressRouteKind.ViaMinistries;

        if (application.ApplicationProfile != null)
            return application.ApplicationProfile.ProgressRoute;

        return application.ApplicationType?.ApplicationProfileInstanceProgressRoute;
    }

    /// <summary>
    /// True when the instance carries ministry approval-leg data from a Via create
    /// (shared profile FK and/or snapshot rows).
    /// </summary>
    public static bool HasPersistedViaMinistryEvidence(ApplicationProfileInstance? application)
    {
        if (application == null)
            return false;

        if (application.ApprovalLegProfile != null)
            return true;

        return application.ApprovalLegSnapshots?
            .Any(s => !string.IsNullOrWhiteSpace(s.MinistryShortName)) == true;
    }

    public static bool HasConfiguration(ApplicationProfileInstance? application) =>
        application?.ApplicationProfile != null || application?.ApplicationType != null;

    public static bool CanIssueVisa(ApplicationProfileInstance? application) =>
        Resolve(application, p => p.ProduceVisa, t => t.CanIssueVisa);

    public static bool CanIssueInvitation(ApplicationProfileInstance? application) =>
        Resolve(application, p => p.ProduceInvitation, t => t.CanIssueInvitation);

    public static bool CanIssueWorkPermit(ApplicationProfileInstance? application) =>
        Resolve(application, p => p.ProduceWorkPermit, t => t.CanIssueWorkPermit);

    public static bool CanIssueBorderZone(ApplicationProfileInstance? application) =>
        Resolve(application, p => p.ProduceBorderZone, t => t.ShowBorderZoneLocation);

    public static bool CanIssueRejection(ApplicationProfileInstance? application) =>
        Resolve(application, p => p.ProduceRejection, t => t.ShowRejections);

    public static bool CanBeIssuingApplicationProfileInstanceForVisa(ApplicationProfileInstance? application) =>
        CanIssueVisa(application) || CanIssueInvitation(application);

    public static int GetMigrationSlaMaxDays(ApplicationProfileInstance? application)
    {
        if (application?.ApplicationProfile is { MigrationSlaDays: > 0 } profile)
            return profile.MigrationSlaDays;

        return 0;
    }

    public static int GetMinistrySlaMaxDays(ApplicationProfileInstance? application)
    {
        if (application?.ApplicationProfile is { MinistrySlaDays: > 0 } profile)
            return profile.MinistrySlaDays;

        return 0;
    }

    public static bool HasMigrationSlaConfigured(ApplicationProfileInstance? application) =>
        GetMigrationSlaMaxDays(application) > 0;

    public static bool HasMinistrySlaConfigured(ApplicationProfileInstance? application) =>
        GetMinistrySlaMaxDays(application) > 0;

    public static int GetEmbeddedProfileMinistryLegCount(ApplicationProfileInstance? application)
    {
        var snapshotCount = application?.ApprovalLegSnapshots?
            .Count(s => !string.IsNullOrWhiteSpace(s.MinistryShortName)) ?? 0;
        if (snapshotCount > 0)
            return snapshotCount;

        return ApplicationProfileApprovalLegVersionHelper.GetConfiguredLegCount(application?.ApplicationProfile);
    }

    // --- ApplicationProfileInstance DetailView visibility (maps from profile Require* / ActionFamily) ---

    public static bool ShowVisaType(ApplicationProfileInstance? application) =>
        Resolve(application, p => p.RequireVisaType, t => t.ShowVisaType);

    public static bool ShowEntryCheckPoint(ApplicationProfileInstance? application) =>
        Resolve(application, p => p.RequireEntryCheckPoint, t => false);

    /// <summary>
    /// Seretmezlik (and any profile that requires a target case): show Target Application Profile Instance.
    /// </summary>
    public static bool ShowTargetApplicationProfileInstance(ApplicationProfileInstance? application) =>
        Resolve(application, p => p.RequireTargetApplicationProfileInstance, _ => false);

    /// <summary>
    /// Submit-to-organization: Via-create lists for RequireSubmitToOrganization profiles,
    /// and always for Seretmezlik (created only from the Direct list, ministry or migration).
    /// Other Direct-create profiles skip destination (generic migration hand-in).
    /// </summary>
    public static bool ShowSubmitToOrganization(ApplicationProfileInstance? application) =>
        IsSubmitToOrganizationProfile(application?.ApplicationProfile)
        && (IsSeretmezlikInstance(application)
            || ResolveCreateListRoute(application)
                == ApplicationProfileInstanceProgressRouteKind.ViaMinistries);

    public static bool IsSubmitToOrganizationProfile(ApplicationProfile? profile) =>
        profile?.RequireSubmitToOrganization == true;

    /// <summary>Create-list route (Via vs Direct), not the progress-graph route.</summary>
    public static ApplicationProfileInstanceProgressRouteKind? ResolveCreateListRoute(
        ApplicationProfileInstance? application)
    {
        if (application == null)
            return null;

        if (application.CreationProgressRoute.HasValue)
            return application.CreationProgressRoute.Value;

        return application.ApplicationProfile?.ProgressRoute
            ?? application.ApplicationType?.ApplicationProfileInstanceProgressRoute;
    }

    /// <summary>True when this profile's instances exclude people on a linked target case.</summary>
    public static bool IsSeretmezlikProfile(ApplicationProfile? profile) =>
        profile?.RequireTargetApplicationProfileInstance == true;

    public static bool IsSeretmezlikInstance(ApplicationProfileInstance? application) =>
        IsSeretmezlikProfile(application?.ApplicationProfile);

    public static bool ShowVisaCategory(ApplicationProfileInstance? application) =>
        Resolve(application, p => p.RequireVisaCategory, t => t.ShowVisaCategory);

    public static bool ShowVisaPeriod(ApplicationProfileInstance? application) =>
        Resolve(application, p => p.RequireVisaPeriod, t => t.ShowVisaPeriod);

    public static bool ShowProjectContract(ApplicationProfileInstance? application) =>
        Resolve(application, p => p.RequireProject, t => t.ShowProjectContract);

    /// <summary>
    /// Department (subcontract) is shown wherever Project is shown: the profile Use flag,
    /// or the legacy type's project flag when the instance has no profile yet.
    /// </summary>
    public static bool ShowDepartment(ApplicationProfileInstance? application) =>
        Resolve(application, p => p.RequireDepartment, t => t.ShowProjectContract);

    public static bool ShowUrgency(ApplicationProfileInstance? application) =>
        Resolve(application, p => p.RequireUrgency, t => t.ShowUrgency);

    /// <summary>
    /// Instance Border zone (location) is required when the profile may produce invitation or visa.
    /// Distinct from <see cref="ApplicationProfile.ProduceBorderZone"/> (border-zone permit output).
    /// <see cref="ApplicationProfileInvitationAddressPolicy.IsChangeInvitation"/> opts out (catalog flag only).
    /// </summary>
    public static bool RequireBorderZoneWhenProducingInvitationOrVisa(
        bool produceInvitation,
        bool produceVisa,
        bool requireBorderZone) =>
        requireBorderZone || produceInvitation || produceVisa;

    /// <summary>
    /// Effective Border zone Use flag: change-invitation respects the catalog/profile flag only;
    /// other profiles still force on when May produce Invitation or Visa.
    /// </summary>
    public static bool EffectiveRequireBorderZone(ApplicationProfile? profile)
    {
        if (profile == null)
            return false;

        if (ApplicationProfileInvitationAddressPolicy.IsChangeInvitation(null, profile.Code))
            return profile.RequireBorderZone;

        return RequireBorderZoneWhenProducingInvitationOrVisa(
            profile.ProduceInvitation, profile.ProduceVisa, profile.RequireBorderZone);
    }

    public static bool ShowBorderZoneLocation(ApplicationProfileInstance? application) =>
        Resolve(
            application,
            EffectiveRequireBorderZone,
            t => t.ShowBorderZoneLocation || t.CanIssueInvitation || t.CanIssueVisa);

    /// <summary>
    /// Instance work-permit location is required when the profile may produce a work permit.
    /// Distinct from <see cref="ApplicationProfile.ProduceWorkLocation"/> (work-location output).
    /// </summary>
    public static bool RequireWorkPermitLocationWhenProducingWorkPermit(
        bool produceWorkPermit,
        bool requireWorkPermitLocation) =>
        requireWorkPermitLocation || produceWorkPermit;

    /// <summary>
    /// Wiza we Iş Rugsatnamasyny Uzaltmak (<c>extend_visa_wp</c>): Address 1, requested border
    /// zone, and requested work permit location are filled on the linked person. The create
    /// wizard and case summary stay off via the Require flags.
    /// </summary>
    public static bool PersonFillsAddressAndRequestedLocations(ApplicationProfile? profile) =>
        string.Equals(profile?.Code?.Trim(), "extend_visa_wp", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Requested border zone is filled on the linked person while Case stays off.
    /// <c>extend_visa_wp</c> and <c>change_invitation</c>. Work-permit location stays on the extension profile only.
    /// </summary>
    public static bool PersonFillsRequestedBorderZone(ApplicationProfile? profile)
    {
        var code = profile?.Code?.Trim();
        return string.Equals(code, "extend_visa_wp", StringComparison.OrdinalIgnoreCase)
            || string.Equals(code, "change_invitation", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Case summary / create: optional Requested border zone location — visibility from profile
    /// <see cref="ApplicationProfile.RequireBorderZone"/> (Results &amp; fields USE / template JSON).
    /// Empty never blocks Create.
    /// </summary>
    public static bool ShowCaseRequestedBorderZone(ApplicationProfile? profile) =>
        profile?.RequireBorderZone == true;

    public static bool ShowCaseRequestedBorderZone(ApplicationProfileInstance? application) =>
        Resolve(application, ShowCaseRequestedBorderZone, t => t.ShowBorderZoneLocation);

    /// <summary>
    /// Case summary / create: optional Requested work permit location — visibility from profile
    /// <see cref="ApplicationProfile.RequireWorkPermitLocation"/> (Results &amp; fields USE / template JSON).
    /// Empty never blocks Create.
    /// </summary>
    public static bool ShowCaseRequestedWorkPermitLocation(ApplicationProfile? profile) =>
        profile?.RequireWorkPermitLocation == true;

    public static bool ShowCaseRequestedWorkPermitLocation(ApplicationProfileInstance? application) =>
        Resolve(
            application,
            ShowCaseRequestedWorkPermitLocation,
            t => t.ShowMovementPermitLocation || t.ShowWorkPermittedLocations);

    public static bool ShowMovementPermitLocation(ApplicationProfileInstance? application) =>
        Resolve(
            application,
            p => p.ProduceWorkLocation || RequireWorkPermitLocationWhenProducingWorkPermit(p.ProduceWorkPermit, p.RequireWorkPermitLocation),
            t => t.ShowMovementPermitLocation || t.ShowWorkPermittedLocations || t.CanIssueWorkPermit);

    public static bool ShowWorkPermittedLocations(ApplicationProfileInstance? application) =>
        ShowMovementPermitLocation(application);

    /// <summary>
    /// Process / CO number is required on the AS step when the profile may produce Visa, Work permit,
    /// Invitation, Border zone, or Work location. Other templates may opt in via
    /// <paramref name="requireProcessNumber"/>.
    /// </summary>
    public static bool RequireProcessNumberWhenProducingIssuedDocuments(
        bool produceInvitation,
        bool produceWorkPermit,
        bool produceVisa,
        bool requireProcessNumber,
        bool produceBorderZone = false,
        bool produceWorkLocation = false) =>
        requireProcessNumber
        || produceInvitation
        || produceWorkPermit
        || produceVisa
        || produceBorderZone
        || produceWorkLocation;

    public static bool ProcessNumberUseLocked(
        bool produceInvitation,
        bool produceWorkPermit,
        bool produceVisa,
        bool produceBorderZone = false,
        bool produceWorkLocation = false) =>
        produceInvitation
        || produceWorkPermit
        || produceVisa
        || produceBorderZone
        || produceWorkLocation;

    public static bool ShowProcessNumber(ApplicationProfileInstance? application) =>
        Resolve(
            application,
            p => RequireProcessNumberWhenProducingIssuedDocuments(
                p.ProduceInvitation,
                p.ProduceWorkPermit,
                p.ProduceVisa,
                p.RequireProcessNumber,
                p.ProduceBorderZone,
                p.ProduceWorkLocation),
            t => t.CanIssueInvitation
                || t.CanIssueWorkPermit
                || t.CanIssueVisa
                || t.ShowBorderZoneLocation);

    /// <summary>
    /// Direct Issuance/Change: third timeline step (AS number received → PROCESS_ISSUED).
    /// Other ActionFamily values end at Migrasiýa gullugyna tabşyryldy (SUBMITTED_MIGRATION).
    /// </summary>
    public static bool DirectFinalStepRequiresAsNumber(ApplicationProfile? profile) =>
        profile != null
        && profile.ActionFamily is ApplicationProfileActionFamily.Issuance
            or ApplicationProfileActionFamily.Change;

    public static bool DirectFinalStepRequiresAsNumber(ApplicationProfileInstance? application) =>
        DirectFinalStepRequiresAsNumber(application?.ApplicationProfile);

    /// <summary>Direct non–Issuance/Change: hand-in is the last step (no AS / Issued node).</summary>
    public static bool DirectEndsAtMigrationSubmission(ApplicationProfile? profile) =>
        profile != null
        && (IsSubmitToOrganizationProfile(profile)
            || (profile.ProgressRoute == ApplicationProfileInstanceProgressRouteKind.DirectToMigrationService
                && !DirectFinalStepRequiresAsNumber(profile)));

    public static bool DirectEndsAtMigrationSubmission(ApplicationProfileInstance? application) =>
        application != null
        && (IsSubmitToOrganizationProfile(application.ApplicationProfile)
            || (GetProgressRoute(application) == ApplicationProfileInstanceProgressRouteKind.DirectToMigrationService
                && !DirectFinalStepRequiresAsNumber(application)));

    /// <summary>Direct Issuance/Change final timeline node label.</summary>
    public static string DirectFinalTimelineLabel(ApplicationProfile? profile) =>
        "AS number received";

    public static string DirectFinalTimelineLabel(ApplicationProfileInstance? application) =>
        DirectFinalTimelineLabel(application?.ApplicationProfile);

    /// <summary>
    /// Business-trip departure/arrival and internal registration check-in/out use From/To Region+City.
    /// </summary>
    public static bool UsesFromToRegionCity(ApplicationProfile? profile)
    {
        if (profile == null)
            return false;

        if (profile.ActionFamily == ApplicationProfileActionFamily.BusinessTrip)
            return true;

        if (profile.ActionFamily != ApplicationProfileActionFamily.Registration)
            return false;

        var code = profile.Code?.Trim();
        return string.Equals(code, "check_in_internal", StringComparison.OrdinalIgnoreCase)
            || string.Equals(code, "check_out_internal", StringComparison.OrdinalIgnoreCase);
    }

    public static bool UsesFromToRegionCity(ApplicationProfileInstance? application) =>
        UsesFromToRegionCity(application?.ApplicationProfile);

    public static bool ShowFromRegion(ApplicationProfileInstance? application) =>
        Resolve(
            application,
            p => UsesFromToRegionCity(p) && (p.RequireFromRegion
#pragma warning disable CS0618
                || p.RequireRegionCity),
#pragma warning restore CS0618
            _ => false);

    public static bool ShowFromCity(ApplicationProfileInstance? application) =>
        Resolve(
            application,
            p => UsesFromToRegionCity(p) && (p.RequireFromCity
#pragma warning disable CS0618
                || p.RequireRegionCity
                || (p.ActionFamily == ApplicationProfileActionFamily.BusinessTrip && p.RequireRegion)),
#pragma warning restore CS0618
            t => t.ShowFromCity);

    public static bool ShowToRegion(ApplicationProfileInstance? application) =>
        Resolve(
            application,
            p => UsesFromToRegionCity(p) && (p.RequireToRegion
#pragma warning disable CS0618
                || p.RequireRegion),
#pragma warning restore CS0618
            _ => false);

    public static bool ShowToCity(ApplicationProfileInstance? application) =>
        Resolve(
            application,
            p => UsesFromToRegionCity(p) && (p.RequireToCity
#pragma warning disable CS0618
                || p.RequireCity
                || p.RequireRegionCity),
#pragma warning restore CS0618
            t => t.ShowToCity);

    /// <summary>Obsolete bare Region tile — prefer <see cref="ShowToRegion"/>.</summary>
    public static bool ShowRegion(ApplicationProfileInstance? application) => false;

    /// <summary>Obsolete bare City tile — prefer <see cref="ShowToCity"/>.</summary>
    public static bool ShowCity(ApplicationProfileInstance? application) => false;

    public static bool ShowBusinessTripAddress(ApplicationProfileInstance? application) =>
        Resolve(application, p => p.RequireBusinessTripAddress, t => t.ShowBusinessTrips);

    public static bool ShowPurpose(ApplicationProfileInstance? application) =>
        Resolve(application, p => p.RequirePurpose, t => t.ShowBusinessTrips);

    public static bool ShowBusinessTrips(ApplicationProfileInstance? application) =>
        Resolve(
            application,
            p => p.ActionFamily == ApplicationProfileActionFamily.BusinessTrip || p.RequireStartDate,
            t => t.ShowBusinessTrips);

    public static bool ShowRegistrations(ApplicationProfileInstance? application) =>
        Resolve(
            application,
            p => p.ActionFamily == ApplicationProfileActionFamily.Registration,
            t => t.ShowRegistrations);

    public static bool ShowMigrationService(ApplicationProfileInstance? application) =>
        !ShowRegistrations(application) && !ShowBusinessTrips(application);

    public static bool ShowInvitations(ApplicationProfileInstance? application) =>
        Resolve(application, p => p.ProduceInvitation, t => t.ShowInvitations || t.CanIssueInvitation);

    public static bool ShowWorkPermits(ApplicationProfileInstance? application) =>
        Resolve(application, p => p.ProduceWorkPermit, t => t.ShowWorkPermits || t.CanIssueWorkPermit);

    public static bool ShowBorderZones(ApplicationProfileInstance? application) =>
        Resolve(application, p => p.ProduceBorderZone, t => t.ShowBorderZoneLocation);

    public static bool CanIssueWorkPermitLocationGrant(ApplicationProfileInstance? application) =>
        Resolve(application, p => p.ProduceWorkLocation, _ => false);

    public static bool ShowWorkPermitLocationGrants(ApplicationProfileInstance? application) =>
        Resolve(application, p => p.ProduceWorkLocation, _ => false);

    public static bool ShowIssuedVisas(ApplicationProfileInstance? application) =>
        CanIssueVisa(application);

    public static bool ShowRejections(ApplicationProfileInstance? application) =>
        Resolve(application, p => p.ProduceRejection, t => t.ShowRejections);

    public static bool RequirePersonRejectionItem(ApplicationProfileInstance? application) =>
        Resolve(application, p => p.RequirePersonRejectionItem, t => t.ShowRejections);

    public static bool ShowApplicationItems(ApplicationProfileInstance? application)
    {
        if (application?.ApplicationProfile is { } profile)
        {
            if (profile.ActionFamily is ApplicationProfileActionFamily.Registration
                or ApplicationProfileActionFamily.BusinessTrip)
            {
                return true;
            }

            if (application.ApplicationType != null)
                return application.ApplicationType.ShowApplicationItems;

            return profile.RequirePersonPassport
                || profile.RequirePersonVisa
                || profile.RequirePersonInvitationItem
                || profile.RequirePersonWorkPermitItem;
        }

        return application?.ApplicationType?.ShowApplicationItems == true;
    }

    public static bool ShowApprovalLegProfile(ApplicationProfileInstance? application)
    {
        if (GetProgressRoute(application) != ApplicationProfileInstanceProgressRouteKind.ViaMinistries)
            return false;

        if (application?.ApplicationProfile is { } profile)
        {
            if (profile.ApprovalLegs?.Any(l => l.ApprovingMinistry != null) == true
                || ApplicationProfileApprovalLegVersionHelper.GetConfiguredLegCount(profile) > 0)
                return true;

            if (application.ApplicationType?.ShowApprovalLegProfile == true)
                return true;

            return false;
        }

        return application?.ApplicationType?.ShowApprovalLegProfile == true;
    }

    // --- ApplicationRosterMergeLine visibility ---

    public static bool ShowPreviousPassport(ApplicationProfileInstance? application) =>
        Resolve(application, p => p.RequirePersonPassport, t => t.ShowPreviousPassport);

    public static bool ShowCurrentVisa(ApplicationProfileInstance? application) =>
        Resolve(application, p => p.RequirePersonVisa, t => t.ShowCurrentVisa);

    public static bool ShowNextVisa(ApplicationProfileInstance? application) =>
        Resolve(application, p => p.RequirePersonVisa, t => t.ShowNextVisa);

    public static bool ShowCurrentWorkPermitItem(ApplicationProfileInstance? application) =>
        Resolve(application, p => p.RequirePersonWorkPermitItem, t => t.ShowCurrentWorkPermitItem);

    public static bool ShowPreviousWorkPermitItem(ApplicationProfileInstance? application) =>
        Resolve(application, p => p.RequirePersonWorkPermitItem, t => t.ShowPreviousWorkPermitItem);

    public static bool ShowCurrentInvitationItem(ApplicationProfileInstance? application) =>
        Resolve(application, p => p.RequirePersonInvitationItem, t => t.ShowCurrentInvitationItem);

    public static bool ShowPreviousInvitationItem(ApplicationProfileInstance? application) =>
        Resolve(application, p => p.RequirePersonInvitationItem, t => t.ShowPreviousInvitationItem);

    /// <summary>Case summary Address 1 — catalog <see cref="ApplicationProfile.RequireAddress1"/> only. Visa-and-work-permit extension fills Address 1 on the linked person.</summary>
    public static bool ShowAddress1(ApplicationProfileInstance? application)
    {
        if (PersonFillsAddressAndRequestedLocations(application?.ApplicationProfile))
            return false;
        return Resolve(application, p => p.RequireAddress1, t => t.ShowCurrentAddressOfResidence);
    }

    /// <summary>Case summary Address 2 — catalog <see cref="ApplicationProfile.RequireAddress2"/> only.</summary>
    public static bool ShowAddress2(ApplicationProfileInstance? application) =>
        Resolve(application, p => p.RequireAddress2, t => t.ShowCurrentAddressOfResidence);

    /// <summary>
    /// People and links / Linked Records address tiles. Dual-reads Case Address flags and
    /// obsolete <see cref="ApplicationProfile.RequirePersonAddressOfResidence"/>.
    /// </summary>
    public static bool ShowCurrentAddressOfResidence(ApplicationProfileInstance? application) =>
        Resolve(
            application,
            p => ApplicationProfilePersonAddressMaxCount.EffectiveRequireAddress1(p)
                || ApplicationProfilePersonAddressMaxCount.EffectiveRequireAddress2(p),
            t => t.ShowCurrentAddressOfResidence);

    /// <summary>
    /// Employee position history tile / auto-link. Profile <see cref="ApplicationProfile.RequirePersonPosition"/>;
    /// Type fallback uses salary/work-duty era flags (no dedicated ShowCurrentPosition on Type).
    /// </summary>
    public static bool ShowCurrentPosition(ApplicationProfileInstance? application) =>
        Resolve(
            application,
            p => p.RequirePersonPosition,
            t => t.ShowCurrentSalary || t.ShowCurrentWorkDuty);

    /// <summary>
    /// Work duty (Gelmeginiň maksady) tile / auto-link. Requires Position on the profile and a
    /// work-permit-style profile (produce WP, work location, or a non-cancellation WP code).
    /// Cancellation templates keep Position and hide this row. Type fallback:
    /// <see cref="ApplicationType.ShowCurrentWorkDuty"/>.
    /// </summary>
    public static bool ShowCurrentWorkDuty(ApplicationProfileInstance? application)
    {
        if (application?.ApplicationProfile is { } profile)
            return profile.RequirePersonPosition && IsWorkPermitStyleForWorkDuty(profile);

        return application?.ApplicationType?.ShowCurrentWorkDuty == true;
    }

    /// <summary>
    /// Profiles that should show/link <see cref="WorkDuty"/> when Position is required.
    /// Cancellation profiles do not, even when they cancel a work permit.
    /// </summary>
    public static bool IsWorkPermitStyleForWorkDuty(ApplicationProfile? profile)
    {
        if (profile == null)
            return false;

        if (profile.ActionFamily == ApplicationProfileActionFamily.Cancellation)
            return false;

        var code = profile.Code ?? string.Empty;
        if (code.StartsWith("cancel_", StringComparison.OrdinalIgnoreCase))
            return false;

        if (profile.ProduceWorkPermit || profile.CancelWorkPermits || profile.ProduceWorkLocation)
            return true;

        return code.Contains("workpermit", StringComparison.OrdinalIgnoreCase)
            || code.Contains("invitation_wp", StringComparison.OrdinalIgnoreCase)
            || code.Contains("according_to_wp", StringComparison.OrdinalIgnoreCase)
            || code.Contains("visa_wp", StringComparison.OrdinalIgnoreCase)
            || code.Equals("extend_visa_wp", StringComparison.OrdinalIgnoreCase)
            || code.Equals("get_invitation_wp", StringComparison.OrdinalIgnoreCase)
            || code.Equals("change_workpermit", StringComparison.OrdinalIgnoreCase);
    }

    public static bool ShowCurrentSalary(ApplicationProfileInstance? application) =>
        Resolve(application, p => p.RequirePersonSalary, t => t.ShowCurrentSalary);

    public static bool ShowCurrentMedicalRecord(ApplicationProfileInstance? application) =>
        Resolve(application, p => p.RequirePersonMedical, t => t.ShowCurrentMedicalRecord);

    public static bool ShowCurrentEducation(ApplicationProfileInstance? application)
    {
        if (!ApplicationProfileEducationPolicy.AllowsPersonEducation(application?.ApplicationProfile))
            return false;

        return Resolve(application, p => p.RequirePersonEducation, t => t.ShowCurrentEducation);
    }

    /// <summary>Profile-only (no Type Show*); gates BorderZoneItem auto-link.</summary>
    public static bool RequirePersonBorderZoneItem(ApplicationProfileInstance? application) =>
        Resolve(application, p => p.RequirePersonBorderZoneItem, _ => false);

    /// <summary>Profile-only (no Type Show*); gates TravelHistory auto-link. Registration templates only.</summary>
    public static bool RequirePersonTravelHistory(ApplicationProfileInstance? application)
    {
        if (!ApplicationProfileTravelHistoryPolicy.AllowsPersonTravelHistory(application?.ApplicationProfile))
            return false;

        return Resolve(application, p => p.RequirePersonTravelHistory, _ => false);
    }

    public static bool ShowInvitationItemIsCancelled(ApplicationProfileInstance? application) =>
        Resolve(application, p => p.CancelInvitations, t => t.ShowInvitationItemIsCancelled);

    public static bool ShowWorkPermitItemIsCancelled(ApplicationProfileInstance? application) =>
        Resolve(application, p => p.CancelWorkPermits, t => t.ShowWorkPermitItemIsCancelled);

    public static bool ShowVisaIsCancelled(ApplicationProfileInstance? application) =>
        Resolve(application, p => p.CancelVisas, t => t.ShowVisaIsCancelled);

    public static bool ShowInvitationItemIsIssued(ApplicationProfileInstance? application) =>
        ResolveTypeOnly(application, t => t.ShowInvitationItemIsIssued);

    public static bool ShowWorkPermitItemIsIssued(ApplicationProfileInstance? application) =>
        ResolveTypeOnly(application, t => t.ShowWorkPermitItemIsIssued);

    public static bool ShowRejectionIssued(ApplicationProfileInstance? application) =>
        ResolveTypeOnly(application, t => t.ShowRejectionIssued);

    public static bool ShowVisaIssued(ApplicationProfileInstance? application) =>
        ResolveTypeOnly(application, t => t.ShowVisaIssued);

    public static bool ShowInvitationItemIsChanged(ApplicationProfileInstance? application) =>
        ResolveTypeOnly(application, t => t.ShowInvitationItemIsChanged);

    public static bool ShowWorkPermitItemIsChanged(ApplicationProfileInstance? application) =>
        ResolveTypeOnly(application, t => t.ShowWorkPermitItemIsChanged);

    public static bool ShowVisaIsChanged(ApplicationProfileInstance? application) =>
        ResolveTypeOnly(application, t => t.ShowVisaIsChanged);

    private static bool Resolve(
        ApplicationProfileInstance? application,
        Func<ApplicationProfile, bool> fromProfile,
        Func<ApplicationType, bool> fromType)
    {
        if (application?.ApplicationProfile is { } profile)
            return fromProfile(profile);

        if (application?.ApplicationType is { } type)
            return fromType(type);

        return false;
    }

    private static bool ResolveTypeOnly(ApplicationProfileInstance? application, Func<ApplicationType, bool> fromType) =>
        application?.ApplicationType is { } type && fromType(type);
}
