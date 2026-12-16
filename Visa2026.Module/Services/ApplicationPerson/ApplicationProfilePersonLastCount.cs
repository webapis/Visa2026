using Visa2026.Module.BusinessObjects;

namespace Visa2026.Module.Services.ApplicationPersonRoster;

/// <summary>
/// How many latest person-owned rows to auto-link for dated document types
/// (Passport, Visa, Invitation item, Work permit item, Border zone item).
/// Address of residence uses <see cref="ApplicationProfilePersonAddressMaxCount"/>
/// for visible slots; this helper still returns 1 for address completeness.
/// Other person types stay at one current row.
/// Cancellation profiles use unlimited Inv/WP/Visa selection (chip multi-select).
/// </summary>
public static class ApplicationProfilePersonLastCount
{
    public const int Min = 1;
    public const int Max = 3;
    public const int Default = 1;
    /// <summary>Cancel Inv/WP/Visa multi-select — no hard cap.</summary>
    public const int Unlimited = int.MaxValue;

    public static int Clamp(int value) =>
        value < Min ? Default : (value > Max ? Max : value);

    /// <summary>Clamp 1–3, or keep <see cref="Unlimited"/> for cancel multi-select.</summary>
    public static int NormalizeSelectable(int value) =>
        value >= Unlimited ? Unlimited : Clamp(value);

    public static bool IsUnlimited(int value) => value >= Unlimited;

    /// <summary>
    /// Cancellation profiles pick Inv/WP/Visa via one chip multi-select (unlimited).
    /// </summary>
    public static bool IsCancelDocumentMultiSelect(
        ApplicationProfile? profile,
        ApplicationProfileInstancePersonLinkKind kind)
    {
        if (profile == null)
            return false;

        return kind switch
        {
            ApplicationProfileInstancePersonLinkKind.InvitationItem => profile.CancelInvitations,
            ApplicationProfileInstancePersonLinkKind.WorkPermitItem => profile.CancelWorkPermits,
            ApplicationProfileInstancePersonLinkKind.Visa => profile.CancelVisas,
            _ => false,
        };
    }

    public static bool IsCancelDocumentMultiSelect(
        ApplicationProfileInstance? application,
        ApplicationProfileInstancePersonLinkKind kind) =>
        IsCancelDocumentMultiSelect(application?.ApplicationProfile, kind);

    /// <summary>
    /// Expected auto-link count for a kind. 0 when the profile toggle is off
    /// (no new links). Types without a Last-N control always return 1 when enabled.
    /// Cancel Inv/WP/Visa return <see cref="Unlimited"/>.
    /// </summary>
    public static int For(ApplicationProfile? profile, ApplicationProfileInstancePersonLinkKind kind)
    {
        if (profile == null)
            return Default;

        if (IsCancelDocumentMultiSelect(profile, kind))
        {
            return kind switch
            {
                ApplicationProfileInstancePersonLinkKind.InvitationItem =>
                    profile.RequirePersonInvitationItem ? Unlimited : 0,
                ApplicationProfileInstancePersonLinkKind.WorkPermitItem =>
                    profile.RequirePersonWorkPermitItem ? Unlimited : 0,
                ApplicationProfileInstancePersonLinkKind.Visa =>
                    profile.RequirePersonVisa ? Unlimited : 0,
                _ => 0,
            };
        }

        return kind switch
        {
            ApplicationProfileInstancePersonLinkKind.Passport =>
                profile.RequirePersonPassport ? Clamp(profile.PersonPassportLastCount) : 0,
            ApplicationProfileInstancePersonLinkKind.Visa =>
                profile.RequirePersonVisa ? Clamp(profile.PersonVisaLastCount) : 0,
            ApplicationProfileInstancePersonLinkKind.InvitationItem =>
                profile.RequirePersonInvitationItem ? Clamp(profile.PersonInvitationItemLastCount) : 0,
            ApplicationProfileInstancePersonLinkKind.WorkPermitItem =>
                profile.RequirePersonWorkPermitItem ? Clamp(profile.PersonWorkPermitItemLastCount) : 0,
            ApplicationProfileInstancePersonLinkKind.BorderZoneItem =>
                profile.RequirePersonBorderZoneItem ? Clamp(profile.PersonBorderZoneItemLastCount) : 0,
            ApplicationProfileInstancePersonLinkKind.Education =>
                ApplicationProfileEducationPolicy.AllowsPersonEducation(profile) && profile.RequirePersonEducation
                    ? Default
                    : 0,
            ApplicationProfileInstancePersonLinkKind.AddressOfResidence =>
                profile.RequirePersonAddressOfResidence ? Default : 0,
            ApplicationProfileInstancePersonLinkKind.Position =>
                profile.RequirePersonPosition ? Default : 0,
            ApplicationProfileInstancePersonLinkKind.WorkDuty =>
                profile.RequirePersonPosition
                && ApplicationProfileConfigurationResolver.IsWorkPermitStyleForWorkDuty(profile)
                    ? Default
                    : 0,
            ApplicationProfileInstancePersonLinkKind.Salary =>
                profile.RequirePersonSalary ? Default : 0,
            ApplicationProfileInstancePersonLinkKind.MedicalRecord =>
                profile.RequirePersonMedical ? Default : 0,
            ApplicationProfileInstancePersonLinkKind.RejectionItem =>
                profile.RequirePersonRejectionItem ? Default : 0,
            ApplicationProfileInstancePersonLinkKind.TravelHistory =>
                profile.RequirePersonTravelHistory ? Default : 0,
            _ => 0,
        };
    }

    public static int For(ApplicationProfileInstance? application, ApplicationProfileInstancePersonLinkKind kind)
    {
        if (application?.ApplicationProfile != null)
            return For(application.ApplicationProfile, kind);

        return ApplicationProfileInstancePersonResolver.IsAutoLinkEnabled(application, kind) ? Default : 0;
    }

    public static bool SupportsLastCount(ApplicationProfileInstancePersonLinkKind kind) =>
        kind is ApplicationProfileInstancePersonLinkKind.Passport
            or ApplicationProfileInstancePersonLinkKind.Visa
            or ApplicationProfileInstancePersonLinkKind.InvitationItem
            or ApplicationProfileInstancePersonLinkKind.WorkPermitItem
            or ApplicationProfileInstancePersonLinkKind.BorderZoneItem;
}