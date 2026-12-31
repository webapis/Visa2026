using System;
using System.Collections.Generic;
using System.Linq;
using DevExpress.ExpressApp;
using Microsoft.EntityFrameworkCore;
using Visa2026.Module.BusinessObjects;
using Visa2026.Module.Services;
using Visa2026.Module.Services.ApplicationProfilePicker;
using Visa2026.Module.Services.UserReports;

namespace Visa2026.Module.Services.ApplicationProfileOverview;

/// <summary>
/// Live Application Profile overview — configuration, defaults, nested templates,
/// and linked <see cref="ApplicationProfileInstance"/> rows. Mock snapshot only when the
/// profile id cannot be resolved (designer / missing object space).
/// </summary>
public sealed class ApplicationProfileOverviewQueryService : IApplicationProfileOverviewQueryService
{
    public const int LinkedApplicationsDisplayCap = 25;

    public ApplicationProfileOverviewSnapshot Load(Guid applicationProfileId, IObjectSpace? objectSpace = null)
    {
        if (objectSpace != null && applicationProfileId != Guid.Empty)
        {
            var profile = LoadProfile(objectSpace, applicationProfileId);
            if (profile != null)
                return MapFromProfile(profile, objectSpace);
        }

        return BuildFallbackMock(applicationProfileId);
    }

    private static ApplicationProfile? LoadProfile(IObjectSpace objectSpace, Guid applicationProfileId)
    {
        try
        {
            return objectSpace.GetObjectsQuery<ApplicationProfile>()
                .Include(p => p.NestedTemplates)
                .Include(p => p.DefaultVisaType)
                .Include(p => p.DefaultVisaCategory)
                .Include(p => p.DefaultVisaPeriod)
                .Include(p => p.DefaultUrgency)
                .Include(p => p.DefaultProjectContract)
                .Include(p => p.DefaultDepartment)
                .Include(p => p.DefaultMigrationService)
                .Include(p => p.DefaultEntryCheckPoint)
                .Include(p => p.DefaultRegion)
                .Include(p => p.DefaultCity)
#pragma warning disable CS0618
                .Include(p => p.DefaultBusinessTripAddress)
#pragma warning restore CS0618
                .Include(p => p.DefaultBusinessTripLodging)
                .Include(p => p.DefaultBusinessTripHotel)
                .Include(p => p.DefaultBusinessTripHospital)
                .Include(p => p.DefaultBusinessTripOtherSite)
                .FirstOrDefault(p => p.ID == applicationProfileId);
        }
        catch (Exception)
        {
            return objectSpace.GetObjectByKey<ApplicationProfile>(applicationProfileId);
        }
    }

    internal static ApplicationProfileOverviewSnapshot MapFromProfile(
        ApplicationProfile profile,
        IObjectSpace? objectSpace)
    {
        var audience = new List<string>();
        if (profile.ForEmployee)
            audience.Add("Employee");
        if (profile.ForFamilyMember)
            audience.Add("Family member");
        if (profile.ForTemporaryVisitor)
            audience.Add("Temporary visitor");

        var templates = profile.NestedTemplates?
            .OrderBy(t => t.SortOrder)
            .Select(t => new ApplicationProfileOverviewTemplateRow
            {
                Name = string.IsNullOrWhiteSpace(t.TemplateName) ? "—" : t.TemplateName,
                Kind = FormatTemplateKind(t.TemplateKind),
                Scope = FormatCatalogScope(t.CatalogScope),
                DataScope = FormatDataScope(t.DataScope),
                Category = FormatCategory(t.CategoryKey),
            })
            .ToList() ?? [];

        var (linkedRows, linkedCount) = LoadLinkedApplications(profile, objectSpace);
        var locked = ApplicationProfileLockHelper.IsProfileConfigLocked(profile, objectSpace);
        var viaMinistry = profile.ProgressRoute
            == ApplicationProfileInstanceProgressRouteKind.ViaMinistries;

        return new ApplicationProfileOverviewSnapshot
        {
            ApplicationProfileId = profile.ID,
            Name = profile.Name,
            Code = profile.Code,
            SelectionCode = profile.SelectionCode,
            Description = profile.Description,
            ActionFamilyLabel = ApplicationProfilePickerDisplayHelper.FormatRelatedTo(profile),
            ProgressRouteLabel = ApplicationProfilePickerDisplayHelper.FormatProgressRoute(profile.ProgressRoute),
            IsViaMinistry = viaMinistry,
            IsAlwaysAvailable = string.IsNullOrWhiteSpace(profile.ApplicabilityCriteria),
            ApplicabilityCriteria = profile.ApplicabilityCriteria,
            AudienceLabels = audience,
            IsConfigLocked = locked,
            IsActive = profile.IsActive,
            LiveConfigurationLines = BuildLiveConfigurationLines(profile),
            MinistrySlaDays = profile.MinistrySlaDays,
            MigrationSlaDays = profile.MigrationSlaDays,
            ProgressStates = [],
            PerApplicationDefaults = BuildDefaultRows(profile),
            PersonDataToggles = BuildPersonToggles(profile),
            NestedTemplates = templates,
            LinkedApplications = linkedRows,
            LinkedApplicationCount = linkedCount,
            IsPrototypeMock = false,
        };
    }

    internal static ApplicationProfileOverviewLinkedAppRow MapLinkedRow(ApplicationProfileInstance instance)
    {
        var caption = ApplicationProcessNumberHelper.FormatDisplayCaption(instance);
        var status = instance.LatestProgress?.State?.LocalizedDisplayName
            ?? instance.LatestProgress?.State?.NameTm
            ?? instance.LatestProgressDisplay;

        return new ApplicationProfileOverviewLinkedAppRow
        {
            ApplicationProfileInstanceId = instance.ID,
            FullNumber = string.IsNullOrWhiteSpace(caption) ? "—" : caption,
            ApplicationDate = instance.ApplicationDateText,
            Status = string.IsNullOrWhiteSpace(status) ? "—" : status,
        };
    }

    internal static (IReadOnlyList<ApplicationProfileOverviewLinkedAppRow> Rows, int Total) LoadLinkedApplications(
        ApplicationProfile profile,
        IObjectSpace? objectSpace)
    {
        try
        {
            if (objectSpace != null && profile.ID != Guid.Empty)
            {
                var query = objectSpace.GetObjectsQuery<ApplicationProfileInstance>()
                    .Where(a => a.ApplicationProfile != null && a.ApplicationProfile.ID == profile.ID);
                var total = query.Count();
                var page = query
                    .OrderByDescending(a => a.ApplicationDate)
                    .Take(LinkedApplicationsDisplayCap)
                    .ToList();
                return (page.Select(MapLinkedRow).ToList(), total);
            }
        }
        catch (Exception)
        {
            // Designer / non-queryable object space — fall through to in-memory collection.
        }

        var instances = profile.Instances?.ToList() ?? [];
        var rows = instances
            .OrderByDescending(a => a.ApplicationDate)
            .Take(LinkedApplicationsDisplayCap)
            .Select(MapLinkedRow)
            .ToList();
        return (rows, instances.Count);
    }

    private static List<string> BuildLiveConfigurationLines(ApplicationProfile profile)
    {
        var produce = new List<string>();
        if (profile.ProduceInvitation)
            produce.Add("invitation");
        if (profile.ProduceWorkPermit)
            produce.Add("work permit");
        if (profile.ProduceVisa)
            produce.Add("visa");
        if (profile.ProduceBorderZone)
            produce.Add("border zone");
        if (profile.ProduceRejection)
            produce.Add("rejection");
        if (profile.ProduceWorkLocation)
            produce.Add("work location");

        var cancel = new List<string>();
        if (profile.CancelInvitations)
            cancel.Add("invitations");
        if (profile.CancelWorkPermits)
            cancel.Add("work permits");
        if (profile.CancelVisas)
            cancel.Add("visas");
        if (profile.CancelBorderZonePermits)
            cancel.Add("border zone permits");
        if (profile.CancelApplicationProfileInstances)
            cancel.Add("applications");

        var change = new List<string>();
        if (profile.ChangeInvitations)
            change.Add("invitations");
        if (profile.ChangeWorkPermits)
            change.Add("work permits");
        if (profile.ChangeVisas)
            change.Add("visas");
        if (profile.ChangeBorderZonePermits)
            change.Add("border zone permits");
        if (profile.ChangeApplicationProfileInstances)
            change.Add("applications");

        var lines = new List<string>();

        if (produce.Count > 0)
            lines.Add("May produce: " + string.Join(", ", produce));
        if (cancel.Count > 0)
            lines.Add("May cancel: " + string.Join(", ", cancel));
        if (change.Count > 0)
            lines.Add("May change: " + string.Join(", ", change));
        if (profile.ActionFamily == ApplicationProfileActionFamily.Registration
            && profile.RegistrationKind != ApplicationProfileRegistrationKind.None)
        {
            lines.Add("Registration is: "
                + ApplicationProfilePickerDisplayHelper.FormatRegistrationKind(profile.RegistrationKind));
        }

        return lines;
    }

    private static List<ApplicationProfileOverviewDefaultRow> BuildDefaultRows(ApplicationProfile profile)
    {
        var rows = new List<ApplicationProfileOverviewDefaultRow>();

        void Add(string label, string? value, bool required)
        {
            if (!required && string.IsNullOrWhiteSpace(value))
                return;

            rows.Add(new ApplicationProfileOverviewDefaultRow
            {
                FieldLabel = label,
                DefaultValue = string.IsNullOrWhiteSpace(value) ? "—" : value,
                Required = required,
            });
        }

        Add("Visa Type", LookupLabel(profile.DefaultVisaType), profile.RequireVisaType);
        Add("Visa Category", LookupLabel(profile.DefaultVisaCategory), profile.RequireVisaCategory);
        Add("Visa Period", LookupLabel(profile.DefaultVisaPeriod), profile.RequireVisaPeriod);
        Add("Urgency", LookupLabel(profile.DefaultUrgency), profile.RequireUrgency);
        Add("Project Contract", LookupLabel(profile.DefaultProjectContract), profile.RequireProject);
        Add("Department", LookupLabel(profile.DefaultDepartment), profile.RequireDepartment);
        Add("Migration Service", LookupLabel(profile.DefaultMigrationService), profile.RequireMigrationService);
        Add("Border Zone", profile.DefaultBorderZoneLocation,
            ApplicationProfileConfigurationResolver.EffectiveRequireBorderZone(profile));
        Add("Entry Check Point", LookupLabel(profile.DefaultEntryCheckPoint), profile.RequireEntryCheckPoint);
        Add("Start date", null, profile.RequireStartDate);
        Add("End date", null, profile.RequireEndDate);
        Add("Region", LookupLabel(profile.DefaultRegion), profile.RequireRegion);
        Add("City", LookupLabel(profile.DefaultCity), profile.RequireCity);
        Add("Business trip address", FormatDefaultBusinessTripDestination(profile), profile.RequireBusinessTripAddress);
        Add("Address 1", null, profile.RequireAddress1);
        Add("Address 2", null, profile.RequireAddress2);
        Add("Purpose", profile.DefaultPurpose, profile.RequirePurpose);
        Add("Contractor Ministry", null, profile.RequireContractorMinistry);
        Add("Work permit location", profile.DefaultWorkPermitLocation,
            ApplicationProfileConfigurationResolver.RequireWorkPermitLocationWhenProducingWorkPermit(
                profile.ProduceWorkPermit, profile.RequireWorkPermitLocation));
        Add("Process number", null,
            ApplicationProfileConfigurationResolver.RequireProcessNumberWhenProducingIssuedDocuments(
                profile.ProduceInvitation,
                profile.ProduceWorkPermit,
                profile.ProduceVisa,
                profile.RequireProcessNumber,
                profile.ProduceBorderZone,
                profile.ProduceWorkLocation));
        Add("Target application profile instance", null, profile.RequireTargetApplicationProfileInstance);
        Add("Submit to organization", null, profile.RequireSubmitToOrganization);
        Add("Entry date", null, profile.RequireEntryDate);

        return rows;
    }

    private static string? LookupLabel(LookupBase? lookup)
    {
        if (lookup == null)
            return null;

        if (!string.IsNullOrWhiteSpace(lookup.LocalizedDisplayName))
            return lookup.LocalizedDisplayName;
        return string.IsNullOrWhiteSpace(lookup.NameTm) ? null : lookup.NameTm;
    }

    private static string? FormatDefaultBusinessTripDestination(ApplicationProfile profile) =>
        BusinessTripDestinationHelper.FormatFullAddress(
            profile.DefaultBusinessTripAddressType,
            profile.DefaultBusinessTripLodging,
            profile.DefaultBusinessTripHotel,
            profile.DefaultBusinessTripHospital,
            profile.DefaultBusinessTripOtherSite,
            profile.DefaultBusinessTripPrivateHouseAddress,
#pragma warning disable CS0618
            profile.DefaultBusinessTripAddress);
#pragma warning restore CS0618

    private static string? FormatBusinessTripAddress(BusinessTripAddress? address)
    {
        if (address == null)
            return null;
        if (!string.IsNullOrWhiteSpace(address.FullAddress))
            return address.FullAddress.Trim();
        return LookupLabel(address.City);
    }

    private static List<string> BuildPersonToggles(ApplicationProfile profile)
    {
        var toggles = new List<string>();
        if (profile.RequirePersonPassport)
            toggles.Add(FormatPersonToggle("Passport", profile.PersonPassportLastCount));
        if (profile.RequirePersonEducation
            && ApplicationProfileEducationPolicy.AllowsPersonEducation(profile))
            toggles.Add("Education");
        if (profile.RequirePersonPosition)
            toggles.Add("Position");
        if (profile.RequirePersonAddressOfResidence)
            toggles.Add(FormatPersonToggle("Address of residence", profile.PersonAddressOfResidenceMaxCount));
        if (profile.RequirePersonVisa)
            toggles.Add(FormatPersonToggle("Visa", profile.PersonVisaLastCount));
        if (profile.RequirePersonInvitationItem)
            toggles.Add(FormatPersonToggle("Invitation item", profile.PersonInvitationItemLastCount));
        if (profile.RequirePersonWorkPermitItem)
            toggles.Add(FormatPersonToggle("Work permit item", profile.PersonWorkPermitItemLastCount));
        if (profile.RequirePersonBorderZoneItem)
            toggles.Add(FormatPersonToggle("Border zone item", profile.PersonBorderZoneItemLastCount));
        if (profile.RequirePersonSalary)
            toggles.Add("Salary");
        if (profile.RequirePersonMedical)
            toggles.Add("Medical");
        if (profile.RequirePersonRejectionItem)
            toggles.Add("Rejection item");
        if (profile.RequirePersonTravelHistory
            && ApplicationProfileTravelHistoryPolicy.AllowsPersonTravelHistory(profile))
            toggles.Add("Travel history");
        return toggles;
    }

    private static string FormatPersonToggle(string label, int lastCount)
    {
        var n = lastCount < 1 ? 1 : lastCount;
        return n > 1 ? $"{label} (Last {n})" : label;
    }

    private static string FormatTemplateKind(ApplicationProfileTemplateKind kind) => kind switch
    {
        ApplicationProfileTemplateKind.Excel => "Excel",
        ApplicationProfileTemplateKind.PdfForm => "PDF form",
        _ => "Word",
    };

    private static string FormatCatalogScope(ApplicationProfileTemplateCatalogScope scope) => scope switch
    {
        ApplicationProfileTemplateCatalogScope.Category => "Shared",
        ApplicationProfileTemplateCatalogScope.Global => "Shared",
        ApplicationProfileTemplateCatalogScope.Clonable => "Clonable",
        _ => "Profile-specific",
    };

    private static string FormatDataScope(ApplicationProfileTemplateDataScope scope) => scope switch
    {
        ApplicationProfileTemplateDataScope.ApplicationHeader => "ApplicationProfileInstance header",
        ApplicationProfileTemplateDataScope.Both => "Header + M2M",
        _ => "People (M2M)",
    };

    private static string? FormatCategory(string? key)
    {
        if (string.IsNullOrWhiteSpace(key))
            return null;

        var chip = ApplicationProfileWizardTemplateCatalog.CategoryChips
            .FirstOrDefault(c => c.Key.Equals(key, StringComparison.OrdinalIgnoreCase));
        return string.IsNullOrWhiteSpace(chip.Label) ? key : chip.Label;
    }

    private static ApplicationProfileOverviewSnapshot BuildFallbackMock(Guid applicationProfileId) =>
        new()
        {
            ApplicationProfileId = applicationProfileId == Guid.Empty
                ? Guid.Parse("22222222-2222-2222-2222-222222222222")
                : applicationProfileId,
            Name = "Invitation + work permit (employee)",
            Code = "INV_WP_EMP",
            SelectionCode = "101",
            Description = "Prototype profile — mock overview when profile id is not resolved.",
            ActionFamilyLabel = "Issuance",
            ProgressRouteLabel = "Via ministry",
            IsViaMinistry = true,
            IsAlwaysAvailable = true,
            AudienceLabels = ["Employee"],
            IsConfigLocked = false,
            LiveConfigurationLines =
            [
                "May produce: invitation, work permit, visa",
            ],
            MinistrySlaDays = 14,
            MigrationSlaDays = 14,
            ProgressStates = [],
            PerApplicationDefaults =
            [
                new() { FieldLabel = "Visa Type", DefaultValue = "WP", Required = true },
                new() { FieldLabel = "Visa Period", DefaultValue = "6 months", Required = true },
            ],
            PersonDataToggles = ["Passport", "Position", "Education"],
            NestedTemplates =
            [
                new() { Name = "Invitation package", Kind = "Word", Scope = "Profile-specific", DataScope = "People (M2M)" },
                new() { Name = "Work permit forms", Kind = "Excel", Scope = "Shared", DataScope = "Header + M2M", Category = "Work permit" },
            ],
            LinkedApplications = [],
            LinkedApplicationCount = 0,
            IsPrototypeMock = true,
        };
}
