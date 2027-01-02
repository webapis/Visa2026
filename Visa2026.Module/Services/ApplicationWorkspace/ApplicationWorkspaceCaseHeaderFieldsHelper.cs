using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using DevExpress.ExpressApp;
using DevExpress.ExpressApp.EFCore;
using DevExpress.Persistent.BaseImpl.EF;
using Microsoft.EntityFrameworkCore;
using Visa2026.Module.BusinessObjects;
using Visa2026.Module.DatabaseUpdate.LookupCatalogs;
using Visa2026.Module.Localization;
using Visa2026.Module.Services;
using Visa2026.Module.Services.ApplicationPersonRoster;
using Visa2026.Module.Services.ApplicationProfileWizard;
using Visa2026.Module.Services.ReportDashboard;

namespace Visa2026.Module.Services.ApplicationWorkspace;

public static class ApplicationWorkspaceCaseHeaderFieldsHelper
{
    public const string VisaType = "VisaType";
    public const string VisaCategory = "VisaCategory";
    public const string VisaPeriod = "VisaPeriod";
    public const string BorderZone = "BorderZone";
    public const string MigrationService = "MigrationService";
    public const string StartDate = "StartDate";
    public const string EndDate = "EndDate";
    public const string FromCity = "FromCity";
    public const string ToCity = "ToCity";
    public const string FromRegion = "FromRegion";
    public const string ToRegion = "ToRegion";
    public const string Region = "Region";
    public const string City = "City";
    public const string Address1 = "Address1";
    public const string Address2 = "Address2";
    public const string BusinessTripAddress = "BusinessTripAddress";
    public const string BusinessTripAddressType = "BusinessTripAddressType";
    public const string BusinessTripLodging = "BusinessTripLodging";
    public const string BusinessTripHotel = "BusinessTripHotel";
    public const string BusinessTripHospital = "BusinessTripHospital";
    public const string BusinessTripOtherSite = "BusinessTripOtherSite";
    public const string BusinessTripPrivateHouseAddress = "BusinessTripPrivateHouseAddress";
    public const int BusinessTripPrivateHouseAddressMaxLength = 255;
    public const string InvitationRegion = "InvitationRegion";
    public const string InvitationCity = "InvitationCity";
    public const string InvitationAddressType = "InvitationAddressType";
    public const string InvitationLodging = "InvitationLodging";
    public const string InvitationHotel = "InvitationHotel";
    public const string InvitationHospital = "InvitationHospital";
    public const string InvitationOtherSite = "InvitationOtherSite";
    public const string InvitationPrivateHouse = "InvitationPrivateHouse";
    public const string InvitationAlternativeAddress = "InvitationAlternativeAddress";
    public const string Purpose = "Purpose";
    public const int PurposeMaxLength = CaseAddressAutocomplete.PurposeMaxLength;
    public const string ContractorMinistry = "ContractorMinistry";
    public const int ContractorMinistryMaxLength = CaseAddressAutocomplete.ContractorMinistryMaxLength;

    /// <summary>Case Address 2 default — large notes; keep a hard ceiling for SetText.</summary>
    public const int Address2DefaultTextMaxLength = 8000;
    public const string Project = "Project";
    public const string Department = "Department";

    /// <summary>Project and Department on a case use the one-line catalog search, not a dropdown.</summary>
    public static bool UsesCatalogSearch(string? key) =>
        string.Equals(key, Project, StringComparison.Ordinal)
        || string.Equals(key, Department, StringComparison.Ordinal);
    public const string Urgency = "Urgency";
    public const string WorkPermitLocation = "WorkPermitLocation";
    public const string EntryCheckPoint = "EntryCheckPoint";
    public const string InstanceNumber = "InstanceNumber";
    public const string InstanceDate = "InstanceDate";
    public const string ProcessNumber = "ProcessNumber";
    public const string TargetApplicationProfileInstance = "TargetApplicationProfileInstance";
    public const string TargetApplicationProfileInstanceProgress = "TargetApplicationProfileInstanceProgress";
    public const string SubmitToOrganization = "SubmitToOrganization";
    public const int InstanceNumberMaxLength = 100;

    /// <summary>Case summary right-frame fields: number, date, process number, urgency (when shown).</summary>
    public static readonly string[] IdentityFieldKeys =
    [
        InstanceNumber,
        InstanceDate,
        ProcessNumber,
        Urgency,
    ];

    /// <summary>
    /// Invitation address chain in dependency order (region → city → type → site → alternative).
    /// </summary>
    public static readonly string[] InvitationAddressGroupFieldKeys =
    [
        InvitationRegion,
        InvitationCity,
        InvitationAddressType,
        InvitationLodging,
        InvitationHotel,
        InvitationHospital,
        InvitationOtherSite,
        InvitationPrivateHouse,
        InvitationAlternativeAddress,
    ];

    public static bool IsIdentityField(string? key) =>
        !string.IsNullOrEmpty(key)
        && (string.Equals(key, InstanceNumber, StringComparison.Ordinal)
            || string.Equals(key, InstanceDate, StringComparison.Ordinal)
            || string.Equals(key, ProcessNumber, StringComparison.Ordinal)
            || string.Equals(key, Urgency, StringComparison.Ordinal));

    public static bool IsInvitationAddressGroupField(string? key)
    {
        if (string.IsNullOrEmpty(key))
            return false;

        foreach (var groupKey in InvitationAddressGroupFieldKeys)
        {
            if (string.Equals(key, groupKey, StringComparison.Ordinal))
                return true;
        }

        return false;
    }

    public static List<ApplicationWorkspaceCaseHeaderField> OrderedInvitationAddressGroupFields(
        IEnumerable<ApplicationWorkspaceCaseHeaderField> fields)
    {
        var map = fields
            .Where(field => IsInvitationAddressGroupField(field.Key))
            .GroupBy(field => field.Key, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.First(), StringComparer.Ordinal);
        var result = new List<ApplicationWorkspaceCaseHeaderField>(InvitationAddressGroupFieldKeys.Length);
        foreach (var key in InvitationAddressGroupFieldKeys)
        {
            if (map.TryGetValue(key, out var field))
                result.Add(field);
        }

        return result;
    }

    public static IReadOnlyList<ApplicationWorkspaceCaseHeaderField> Build(
        ApplicationProfileInstance application,
        ApplicationProfile? profile,
        IObjectSpace? objectSpace,
        bool loadLookupCatalogs = false)
    {
        ArgumentNullException.ThrowIfNull(application);

        // Lookup catalogs (cities, contracts, …) are only needed for Edit dropdowns.
        var catalogs = loadLookupCatalogs && objectSpace != null
            ? Catalogs.Load(objectSpace, application)
            : Catalogs.Empty;
        var fields = new List<ApplicationWorkspaceCaseHeaderField>();
        var instanceNumber = FormatInstanceNumber(application);
        var instanceDate = application.ApplicationDate == default ? (DateTime?)null : application.ApplicationDate;

        AddShortText(fields, InstanceNumber, ApplicationProfileLocalization.Field("ApplicationNumber"), "blue", "№",
            visible: true,
            instanceNumber,
            InstanceNumberMaxLength,
            ApplicationWorkspaceCaseSummaryFill.Resolve(
                string.IsNullOrWhiteSpace(instanceNumber),
                !application.IsManualEntry));

        AddDate(fields, InstanceDate, ApplicationProfileLocalization.Field("ApplicationDate"), "green", "📅",
            visible: true,
            instanceDate,
            ApplicationWorkspaceCaseSummaryFill.Resolve(
                instanceDate == null,
                !application.IsManualEntry));

        var processNumber = application.ProcessNumber?.Trim() ?? string.Empty;
        AddShortText(fields, ProcessNumber, ApplicationProfileLocalization.Field("ProcessNumber"), "teal", "№",
            ApplicationProfileConfigurationResolver.ShowProcessNumber(application),
            processNumber,
            ApplicationProcessNumberHelper.MaxLength,
            ProcessNumberFill(application, processNumber));

        var targetVisible = Visible(
            profile,
            p => p.RequireTargetApplicationProfileInstance,
            ApplicationProfileConfigurationResolver.ShowTargetApplicationProfileInstance,
            application);
        var targetId = application.TargetApplicationProfileInstanceId
            ?? application.TargetApplicationProfileInstance?.ID;
        var target = ResolveTargetApplicationProfileInstance(application, objectSpace, targetId);
        var targetLocked = targetVisible
            && targetId.HasValue
            && targetId.Value != Guid.Empty
            && (application.People?.Any(p => p != null && p.ID != Guid.Empty) == true);
        AddLookup(
            fields,
            TargetApplicationProfileInstance,
            ApplicationProfileLocalization.Field("TargetApplicationProfileInstance"),
            "purple",
            "🔗",
            targetVisible,
            targetId,
            FormatTargetInstanceLabel(target),
            EnsureSelectedTargetOption(catalogs.TargetApplicationProfileInstances, target),
            readOnly: targetLocked,
            LookupFill(targetId, defaultId: null));

        var sourceProgress = ApplicationProfileInstanceSeretmezlikSourceProgress.Resolve(application, objectSpace);
        var sourceProgressId = sourceProgress?.ID;
        var sourceProgressOptions = LoadSourceProgressOptions(application, objectSpace, target, sourceProgress);
        AddLookup(
            fields,
            TargetApplicationProfileInstanceProgress,
            ApplicationProfileLocalization.Field("TargetApplicationProfileInstanceProgress"),
            "purple",
            "№",
            targetVisible,
            sourceProgressId,
            sourceProgress == null
                ? string.Empty
                : ApplicationProfileInstanceSeretmezlikSourceProgress.FormatLabel(sourceProgress),
            sourceProgressOptions,
            readOnly: false,
            LookupFill(sourceProgressId, defaultId: null));

        AddSubmitToOrganizationField(fields, application, profile, catalogs);

        AddText(
            fields,
            ContractorMinistry,
            ApplicationProfileLocalization.Field("ContractorMinistry"),
            "orange",
            "🏛",
            profile?.RequireContractorMinistry == true,
            application.ContractorMinistry,
            TextFill(application.ContractorMinistry, defaultValue: null));

        AddLookup(fields, VisaType, ApplicationProfileLocalization.Field("VisaType"), "blue", "🛂",
            Visible(profile, p => p.RequireVisaType, ApplicationProfileConfigurationResolver.ShowVisaType, application),
            application.VisaType?.ID, LookupLabel(application.VisaType), catalogs.VisaTypes, readOnly: false,
            LookupFill(application.VisaType?.ID, DefaultId(profile?.DefaultVisaType?.ID, profile?.DefaultVisaTypeId)));

        AddLookup(fields, VisaCategory, ApplicationProfileLocalization.Field("Category"), "purple", "◆",
            Visible(profile, p => p.RequireVisaCategory, ApplicationProfileConfigurationResolver.ShowVisaCategory, application),
            application.VisaCategory?.ID, LookupLabel(application.VisaCategory), catalogs.VisaCategories, readOnly: false,
            LookupFill(application.VisaCategory?.ID, DefaultId(profile?.DefaultVisaCategory?.ID, profile?.DefaultVisaCategoryId)));

        AddLookup(fields, VisaPeriod, ApplicationProfileLocalization.Field("Period"), "green", "📅",
            Visible(profile, p => p.RequireVisaPeriod, ApplicationProfileConfigurationResolver.ShowVisaPeriod, application),
            application.VisaPeriod?.ID, LookupLabel(application.VisaPeriod), catalogs.VisaPeriods, readOnly: false,
            LookupFill(application.VisaPeriod?.ID, DefaultId(profile?.DefaultVisaPeriod?.ID, profile?.DefaultVisaPeriodId)));

        AddLookup(fields, Project, ApplicationProfileLocalization.Field("Project"), "orange", "💼",
            Visible(profile, p => p.RequireProject, ApplicationProfileConfigurationResolver.ShowProjectContract, application),
            application.ProjectContract?.ID, LookupLabel(application.ProjectContract), catalogs.ProjectContracts, readOnly: false,
            LookupFill(application.ProjectContract?.ID, DefaultId(profile?.DefaultProjectContract?.ID, profile?.DefaultProjectContractId)));

        AddLookup(fields, Department, ApplicationProfileLocalization.Field("Department"), "orange", "🏢",
            Visible(profile, p => p.RequireDepartment, ApplicationProfileConfigurationResolver.ShowDepartment, application),
            application.Department?.ID, LookupLabel(application.Department), catalogs.Departments, readOnly: false,
            LaterSummaryFill(application, Department,
                LookupFill(application.Department?.ID, DefaultId(profile?.DefaultDepartment?.ID, profile?.DefaultDepartmentId))));

        AddDate(fields, StartDate, ApplicationProfileLocalization.Field("StartDate"), "green", "📅",
            Visible(profile, p => p.RequireStartDate, ApplicationProfileConfigurationResolver.ShowBusinessTrips, application),
            application.BusinessTripStartDate,
            DateFill(application.BusinessTripStartDate, defaultDate: null));

        AddLookup(fields, EntryCheckPoint, ApplicationProfileLocalization.Field("EntryCheckPoint"), "blue", "📍",
            Visible(profile, p => p.RequireEntryCheckPoint, ApplicationProfileConfigurationResolver.ShowEntryCheckPoint, application),
            application.EntryCheckPoint?.ID, LookupLabel(application.EntryCheckPoint), catalogs.CheckPoints, readOnly: false,
            LookupFill(application.EntryCheckPoint?.ID, DefaultId(profile?.DefaultEntryCheckPoint?.ID, profile?.DefaultEntryCheckPointId)));

        AddLookup(fields, Urgency, ApplicationProfileLocalization.Field("Urgency"), "orange", "⚡",
            Visible(profile, p => p.RequireUrgency, ApplicationProfileConfigurationResolver.ShowUrgency, application),
            application.Urgency?.ID, LookupLabel(application.Urgency), catalogs.Urgencies, readOnly: false,
            LookupFill(application.Urgency?.ID, DefaultId(profile?.DefaultUrgency?.ID, profile?.DefaultUrgencyId)));

        // Optional case defaults — USE RequireBorderZone (JSON / Results & fields); Linked Records uses the same gate.
        AddCommaSeparatedMultiSelect(fields, BorderZone, ApplicationProfileLocalization.Field("BorderZone"), "teal", "📍",
            ApplicationProfileConfigurationResolver.ShowCaseRequestedBorderZone(application),
            application.BorderZoneLocation,
            FormatBorderZoneDisplay(application.BorderZoneLocation_NameTm, application.BorderZoneLocation),
            catalogs.BorderZoneNames, readOnly: false,
            OptionalRequestedLocationFill(application.BorderZoneLocation, profile?.DefaultBorderZoneLocation));

        AddDate(fields, EndDate, ApplicationProfileLocalization.Field("EndDate"), "green", "📅",
            Visible(profile, p => p.RequireEndDate, ApplicationProfileConfigurationResolver.ShowBusinessTrips, application),
            application.BusinessTripEndDate,
            DateFill(application.BusinessTripEndDate, defaultDate: null));

        AddLookup(fields, MigrationService, ApplicationProfileLocalization.Field("MigrationService"), "teal", "🏛",
            Visible(profile, p => p.RequireMigrationService, ApplicationProfileConfigurationResolver.ShowMigrationService, application),
            application.MigrationService?.ID, LookupLabel(application.MigrationService), catalogs.MigrationServices, readOnly: false,
            LookupFill(application.MigrationService?.ID, DefaultId(profile?.DefaultMigrationService?.ID, profile?.DefaultMigrationServiceId)));

        AddLookup(fields, FromRegion, ApplicationProfileLocalization.Field("FromRegion"), "purple", "📍",
            Visible(profile, p => p.RequireFromRegion, ApplicationProfileConfigurationResolver.ShowFromRegion, application),
            application.FromRegion?.ID, LookupLabel(application.FromRegion), catalogs.Regions, readOnly: false,
            FromGeoLookupFill(
                application,
                application.FromRegion?.ID,
                DefaultId(profile?.DefaultFromRegion?.ID, profile?.DefaultFromRegionId)));

        AddLookup(fields, FromCity, ApplicationProfileLocalization.Field("FromCity"), "purple", "📍",
            Visible(profile, p => p.RequireFromCity, ApplicationProfileConfigurationResolver.ShowFromCity, application),
            application.FromCity?.ID, LookupLabel(application.FromCity),
            CitiesForSelectedRegion(catalogs.Cities, catalogs.RegionCatalog, application.FromRegion?.ID),
            readOnly: false,
            FromGeoLookupFill(
                application,
                application.FromCity?.ID,
                DefaultId(profile?.DefaultFromCity?.ID, profile?.DefaultFromCityId)));

        AddLookup(fields, ToRegion, ApplicationProfileLocalization.Field("ToRegion"), "purple", "📍",
            Visible(profile, p => p.RequireToRegion, ApplicationProfileConfigurationResolver.ShowToRegion, application),
            application.ToRegion?.ID, LookupLabel(application.ToRegion), catalogs.Regions, readOnly: false,
            LookupFill(application.ToRegion?.ID, DefaultId(profile?.DefaultToRegion?.ID, profile?.DefaultToRegionId)));

        AddLookup(fields, ToCity, ApplicationProfileLocalization.Field("ToCity"), "purple", "📍",
            Visible(profile, p => p.RequireToCity, ApplicationProfileConfigurationResolver.ShowToCity, application),
            application.ToCity?.ID, LookupLabel(application.ToCity),
            CitiesForSelectedRegion(catalogs.Cities, catalogs.RegionCatalog, application.ToRegion?.ID),
            readOnly: false,
            LookupFill(application.ToCity?.ID, DefaultId(profile?.DefaultToCity?.ID, profile?.DefaultToCityId)));

        var destinationCityId = application.ToCity?.ID
#pragma warning disable CS0618
            ?? application.City?.ID;
#pragma warning restore CS0618

        var showTripAddress = Visible(profile, p => p.RequireBusinessTripAddress, ApplicationProfileConfigurationResolver.ShowBusinessTripAddress, application);
        if (showTripAddress)
        {
            AddLookup(fields, BusinessTripAddressType, ApplicationProfileLocalization.Field("BusinessTripAddressType"), "purple", "📍",
                visible: true,
                application.BusinessTripAddressType is ResidenceType type
                    ? ResidenceTypeOptionId(type)
                    : null,
                application.BusinessTripAddressType is ResidenceType tripType
                    ? ResidenceTypeLabel(tripType)
                    : string.Empty,
                catalogs.ResidenceTypes,
                readOnly: false,
                LookupFill(
                    application.BusinessTripAddressType is ResidenceType t ? ResidenceTypeOptionId(t) : null,
                    profile?.DefaultBusinessTripAddressType is ResidenceType dt ? ResidenceTypeOptionId(dt) : null));

            switch (application.BusinessTripAddressType)
            {
                case ResidenceType.Lodging:
                    AddLookup(fields, BusinessTripLodging, ApplicationProfileLocalization.Field("BusinessTripLodging"), "purple", "📍",
                        visible: true,
                        application.BusinessTripLodging?.ID,
                        application.BusinessTripLodging?.FullAddress ?? string.Empty,
                        FilterSitesByCity(
                            catalogs.Lodgings,
                            destinationCityId,
                            application.ToCity?.NameTm),
                        readOnly: false,
                        LookupFill(application.BusinessTripLodging?.ID, DefaultId(profile?.DefaultBusinessTripLodging?.ID, profile?.DefaultBusinessTripLodgingId)));
                    break;
                case ResidenceType.Hotel:
                    AddLookup(fields, BusinessTripHotel, ApplicationProfileLocalization.Field("BusinessTripHotel"), "purple", "📍",
                        visible: true,
                        application.BusinessTripHotel?.ID,
                        application.BusinessTripHotel?.Name ?? string.Empty,
                        FilterSitesByCity(
                            catalogs.Hotels,
                            destinationCityId,
                            application.ToCity?.NameTm),
                        readOnly: false,
                        LookupFill(application.BusinessTripHotel?.ID, DefaultId(profile?.DefaultBusinessTripHotel?.ID, profile?.DefaultBusinessTripHotelId)));
                    break;
                case ResidenceType.Hospital:
                    AddLookup(fields, BusinessTripHospital, ApplicationProfileLocalization.Field("BusinessTripHospital"), "purple", "📍",
                        visible: true,
                        application.BusinessTripHospital?.ID,
                        application.BusinessTripHospital?.Name ?? string.Empty,
                        FilterSitesByCity(
                            catalogs.Hospitals,
                            destinationCityId,
                            application.ToCity?.NameTm),
                        readOnly: false,
                        LookupFill(application.BusinessTripHospital?.ID, DefaultId(profile?.DefaultBusinessTripHospital?.ID, profile?.DefaultBusinessTripHospitalId)));
                    break;
                case ResidenceType.Other:
                    AddLookup(fields, BusinessTripOtherSite, ApplicationProfileLocalization.Field("BusinessTripOtherSite"), "purple", "📍",
                        visible: true,
                        application.BusinessTripOtherSite?.ID,
                        application.BusinessTripOtherSite?.FullAddress ?? string.Empty,
                        FilterSitesByCity(
                            catalogs.OtherSites,
                            destinationCityId,
                            application.ToCity?.NameTm),
                        readOnly: false,
                        LookupFill(application.BusinessTripOtherSite?.ID, DefaultId(profile?.DefaultBusinessTripOtherSite?.ID, profile?.DefaultBusinessTripOtherSiteId)));
                    break;
                case ResidenceType.PrivateHouse:
                    AddShortText(fields, BusinessTripPrivateHouseAddress, ApplicationProfileLocalization.Field("BusinessTripAddress"), "purple", "📍",
                        visible: true,
                        application.BusinessTripPrivateHouseAddress,
                        BusinessTripPrivateHouseAddressMaxLength,
                        TextFill(application.BusinessTripPrivateHouseAddress, profile?.DefaultBusinessTripPrivateHouseAddress));
                    break;
                default:
#pragma warning disable CS0618
                    // Dual-read legacy catalog until officers re-pick Type + site.
                    if (application.BusinessTripAddress != null)
                    {
                        AddLookup(fields, BusinessTripAddress, ApplicationProfileLocalization.Field("BusinessTripAddressLegacy"), "purple", "📍",
                            visible: true,
                            application.BusinessTripAddress?.ID,
                            FormatBusinessTripAddress(application.BusinessTripAddress),
                            catalogs.BusinessTripAddresses, readOnly: true,
                            LookupFill(application.BusinessTripAddress?.ID, null));
                    }
#pragma warning restore CS0618
                    break;
            }
        }

        if (ShowInvitationAddress(profile, application))
        {
            var stay = application.InvitationAddress;
            AddLookup(fields, InvitationRegion, ApplicationProfileLocalization.Field("InvitationRegion"), "purple", "📍",
                visible: true,
                stay?.Region?.ID, LookupLabel(stay?.Region), catalogs.Regions, readOnly: false,
                LookupFill(stay?.Region?.ID, null));
            AddLookup(fields, InvitationCity, ApplicationProfileLocalization.Field("InvitationCity"), "purple", "📍",
                visible: true,
                stay?.City?.ID, LookupLabel(stay?.City),
                CitiesForSelectedRegion(catalogs.Cities, catalogs.RegionCatalog, stay?.Region?.ID),
                readOnly: false,
                LookupFill(stay?.City?.ID, null));
        }

        if (ShowInvitationPlace(profile, application))
        {
            var stay = application.InvitationAddress;
            AddLookup(fields, InvitationAddressType, ApplicationProfileLocalization.Field("InvitationAddressType"), "purple", "📍",
                visible: true,
                stay?.Type is ResidenceType invitationType ? ResidenceTypeOptionId(invitationType) : null,
                stay?.Type is ResidenceType invitationLabel ? ResidenceTypeLabel(invitationLabel) : string.Empty,
                catalogs.ResidenceTypes,
                readOnly: false,
                LookupFill(
                    stay?.Type is ResidenceType selectedType ? ResidenceTypeOptionId(selectedType) : null,
                    null));
            AddInvitationSite(fields, stay, catalogs);
        }

        if (ShowInvitationAddress(profile, application))
        {
            var stay = application.InvitationAddress;
            AddLookup(fields, InvitationAlternativeAddress, ApplicationProfileLocalization.Field("InvitationAlternativeAddress"), "purple", "📍",
                visible: true,
                stay?.AlternativeAddress?.ID,
                stay?.AlternativeAddress?.AddressLine ?? string.Empty,
                catalogs.AlternativeAddresses,
                readOnly: false,
                ApplicationWorkspaceCaseSummaryFillState.Officer);
        }

        var address1Text = ResolveAddress1DefaultText(application);
        var rosterHasLinkedAddress = RosterHasLinkedAddressOfResidence(application);
        var address1Fill = string.IsNullOrWhiteSpace(address1Text)
            ? (rosterHasLinkedAddress
                ? ApplicationWorkspaceCaseSummaryFillState.Default
                : ApplicationWorkspaceCaseSummaryFillState.Empty)
            : ApplicationWorkspaceCaseSummaryFillState.Officer;
        AddText(
            fields,
            Address1,
            ResolveAddressFieldLabel(Address1, ApplicationProfileLocalization.Field("Address1")),
            "purple",
            "📍",
            ApplicationProfileConfigurationResolver.ShowAddress1(application),
            address1Text,
            LaterSummaryFill(application, Address1, address1Fill));

        // Optional case-level Address 2 default (free text) — copy-on-Join into person notes.
        AddText(
            fields,
            Address2,
            ResolveAddressFieldLabel(Address2, ApplicationProfileLocalization.Field("Address2")),
            "purple",
            "📍",
            ApplicationProfileConfigurationResolver.ShowAddress2(application),
            application.Address2DefaultText,
            LaterSummaryFill(
                application,
                Address2,
                string.IsNullOrWhiteSpace(application.Address2DefaultText)
                    ? ApplicationWorkspaceCaseSummaryFillState.Default
                    : ApplicationWorkspaceCaseSummaryFillState.Officer));

        AddText(fields, Purpose, ApplicationProfileLocalization.Field("Purpose"), "blue", "📝",
            Visible(profile, p => p.RequirePurpose, ApplicationProfileConfigurationResolver.ShowPurpose, application),
            application.Purpose,
            TextFill(application.Purpose, profile?.DefaultPurpose));

        // Optional case defaults — USE RequireWorkPermitLocation (JSON / Results & fields); Linked Records uses the same gate.
        AddCommaSeparatedMultiSelect(fields, WorkPermitLocation, ApplicationProfileLocalization.Field("WorkPermitLocation"), "blue", "🏢",
            ApplicationProfileConfigurationResolver.ShowCaseRequestedWorkPermitLocation(application),
            application.MovementPermitLocation,
            application.MovementPermitLocation_NameTm,
            catalogs.WorkPermittedLocationNames, readOnly: false,
            OptionalRequestedLocationFill(application.MovementPermitLocation, profile?.DefaultWorkPermitLocation));

        return fields;
    }

    public static bool TryApply(
        ApplicationProfileInstance application,
        IObjectSpace objectSpace,
        ApplicationWorkspaceCaseHeaderFieldUpdate update,
        out string? error)
    {
        ArgumentNullException.ThrowIfNull(application);
        ArgumentNullException.ThrowIfNull(objectSpace);
        error = null;

        var key = update?.Key ?? string.Empty;
        var value = update?.Value;
        var profile = application.ApplicationProfile;

        bool Edited(bool applied)
        {
            if (applied)
                InvitationStayAddressCopy.EnsureForPeopleWithoutAddress(objectSpace, application);
            return applied;
        }

        switch (key)
        {
            case InstanceNumber:
                return TrySetInstanceNumber(application, value, out error);
            case InstanceDate:
                return TrySetInstanceDate(application, value, out error);
            case ProcessNumber:
                if (!ApplicationProfileConfigurationResolver.ShowProcessNumber(application))
                    return Hidden(out error);
                return ApplicationProcessNumberHelper.TryAssign(
                    objectSpace,
                    application,
                    value,
                    requireWhenVisible: ApplicationProcessNumberHelper.HasProcessStartedStep(application),
                    out error);
            case TargetApplicationProfileInstance:
                if (!Visible(
                    profile,
                    p => p.RequireTargetApplicationProfileInstance,
                    ApplicationProfileConfigurationResolver.ShowTargetApplicationProfileInstance,
                    application))
                    return Hidden(out error);
                return TrySetTargetApplicationProfileInstance(application, objectSpace, value, out error);
            case TargetApplicationProfileInstanceProgress:
                if (!Visible(
                    profile,
                    p => p.RequireTargetApplicationProfileInstance,
                    ApplicationProfileConfigurationResolver.ShowTargetApplicationProfileInstance,
                    application))
                    return Hidden(out error);
                return ApplicationProfileInstanceSeretmezlikSourceProgress.TryAssign(
                    application,
                    objectSpace,
                    value,
                    out error);
            case SubmitToOrganization:
                if (!ApplicationProfileConfigurationResolver.ShowSubmitToOrganization(application))
                    return Hidden(out error);
                return ApplicationProfileSubmitToOrganizationHelper
                    .TryApply(objectSpace, application, value, out error);
            case VisaType:
                if (!Visible(profile, p => p.RequireVisaType, ApplicationProfileConfigurationResolver.ShowVisaType, application))
                    return Hidden(out error);
                return SetLookup<VisaType>(objectSpace, value, item => application.VisaType = item!, out error);
            case VisaCategory:
                if (!Visible(profile, p => p.RequireVisaCategory, ApplicationProfileConfigurationResolver.ShowVisaCategory, application))
                    return Hidden(out error);
                return SetLookup<VisaCategory>(objectSpace, value, item => application.VisaCategory = item!, out error);
            case VisaPeriod:
                if (!Visible(profile, p => p.RequireVisaPeriod, ApplicationProfileConfigurationResolver.ShowVisaPeriod, application))
                    return Hidden(out error);
                return SetLookup<VisaPeriod>(objectSpace, value, item => application.VisaPeriod = item!, out error);
            case BorderZone:
                if (!ApplicationProfileConfigurationResolver.ShowCaseRequestedBorderZone(application))
                    return Hidden(out error);
                if (!SetBorderZone(value, application, out error))
                    return false;
                var borderZoneStored = application.BorderZoneLocation;
                CaseSavedLocation.RememberAll(
                    objectSpace,
                    application,
                    ApplicationProfileSavedLocationField.BorderZone,
                    CaseLocationAutocomplete.ParseChips(borderZoneStored));
                application.BorderZoneLocation = borderZoneStored;
                CaseBorderZoneLocationCopy.EnsureForPeopleWithEmptyLocations(objectSpace, application);
                CaseVisaBorderZoneLocationCopy.EnsureForPeopleWithEmptyLocations(objectSpace, application);
                return true;
            case EntryCheckPoint:
                if (!Visible(profile, p => p.RequireEntryCheckPoint, ApplicationProfileConfigurationResolver.ShowEntryCheckPoint, application))
                    return Hidden(out error);
                return SetLookup<CheckPoint>(objectSpace, value, item => application.EntryCheckPoint = item, out error);
            case MigrationService:
                if (!Visible(profile, p => p.RequireMigrationService, ApplicationProfileConfigurationResolver.ShowMigrationService, application))
                    return Hidden(out error);
                return SetLookup<MigrationService>(objectSpace, value, item => application.MigrationService = item!, out error);
            case StartDate:
                if (!Visible(profile, p => p.RequireStartDate, ApplicationProfileConfigurationResolver.ShowBusinessTrips, application))
                    return Hidden(out error);
                return SetDate(value, date => application.BusinessTripStartDate = date, out error);
            case EndDate:
                if (!Visible(profile, p => p.RequireEndDate, ApplicationProfileConfigurationResolver.ShowBusinessTrips, application))
                    return Hidden(out error);
                return SetDate(value, date => application.BusinessTripEndDate = date, out error);
            case FromRegion:
                if (!Visible(profile, p => p.RequireFromRegion, ApplicationProfileConfigurationResolver.ShowFromRegion, application))
                    return Hidden(out error);
                return SetLookup<Region>(objectSpace, value, item =>
                {
                    application.FromRegion = item;
                    if (application.FromCity?.Region != null && item != null && application.FromCity.Region.ID != item.ID)
                        application.FromCity = null;
                }, out error);
            case FromCity:
                if (!Visible(profile, p => p.RequireFromCity, ApplicationProfileConfigurationResolver.ShowFromCity, application))
                    return Hidden(out error);
                return SetLookup<City>(objectSpace, value, item =>
                {
                    application.FromCity = item;
                    var region = ResolveCityRegion(objectSpace, item);
                    if (region != null)
                        application.FromRegion = region;
                }, out error);
            case ToRegion:
                if (!Visible(profile, p => p.RequireToRegion, ApplicationProfileConfigurationResolver.ShowToRegion, application))
                    return Hidden(out error);
                return SetLookup<Region>(objectSpace, value, item =>
                {
                    application.ToRegion = item;
                    if (application.ToCity?.Region != null && item != null && application.ToCity.Region.ID != item.ID)
                        application.ToCity = null;
                }, out error);
            case ToCity:
                if (!Visible(profile, p => p.RequireToCity, ApplicationProfileConfigurationResolver.ShowToCity, application))
                    return Hidden(out error);
                return SetLookup<City>(objectSpace, value, item =>
                {
                    application.ToCity = item;
                    if (item?.Region != null)
                        application.ToRegion = item.Region;
                    ClearTripSitesIfCityMismatch(application, item);
                }, out error);
            case BusinessTripAddressType:
                if (!Visible(profile, p => p.RequireBusinessTripAddress, ApplicationProfileConfigurationResolver.ShowBusinessTripAddress, application))
                    return Hidden(out error);
                return SetBusinessTripAddressType(application, value, out error);
            case BusinessTripLodging:
                if (!Visible(profile, p => p.RequireBusinessTripAddress, ApplicationProfileConfigurationResolver.ShowBusinessTripAddress, application)
                    || application.BusinessTripAddressType != ResidenceType.Lodging)
                    return Hidden(out error);
                return SetLookup<Lodging>(objectSpace, value, item =>
                {
                    application.BusinessTripAddressType = ResidenceType.Lodging;
                    BusinessTripDestinationHelper.ClearSitesExcept(application, ResidenceType.Lodging);
                    application.BusinessTripLodging = item;
#pragma warning disable CS0618
                    application.BusinessTripAddress = null;
#pragma warning restore CS0618
                }, out error);
            case BusinessTripHotel:
                if (!Visible(profile, p => p.RequireBusinessTripAddress, ApplicationProfileConfigurationResolver.ShowBusinessTripAddress, application)
                    || application.BusinessTripAddressType != ResidenceType.Hotel)
                    return Hidden(out error);
                return SetLookup<Hotel>(objectSpace, value, item =>
                {
                    application.BusinessTripAddressType = ResidenceType.Hotel;
                    BusinessTripDestinationHelper.ClearSitesExcept(application, ResidenceType.Hotel);
                    application.BusinessTripHotel = item;
#pragma warning disable CS0618
                    application.BusinessTripAddress = null;
#pragma warning restore CS0618
                }, out error);
            case BusinessTripHospital:
                if (!Visible(profile, p => p.RequireBusinessTripAddress, ApplicationProfileConfigurationResolver.ShowBusinessTripAddress, application)
                    || application.BusinessTripAddressType != ResidenceType.Hospital)
                    return Hidden(out error);
                return SetLookup<Hospital>(objectSpace, value, item =>
                {
                    application.BusinessTripAddressType = ResidenceType.Hospital;
                    BusinessTripDestinationHelper.ClearSitesExcept(application, ResidenceType.Hospital);
                    application.BusinessTripHospital = item;
#pragma warning disable CS0618
                    application.BusinessTripAddress = null;
#pragma warning restore CS0618
                }, out error);
            case BusinessTripOtherSite:
                if (!Visible(profile, p => p.RequireBusinessTripAddress, ApplicationProfileConfigurationResolver.ShowBusinessTripAddress, application)
                    || application.BusinessTripAddressType != ResidenceType.Other)
                    return Hidden(out error);
                return SetLookup<OtherSite>(objectSpace, value, item =>
                {
                    application.BusinessTripAddressType = ResidenceType.Other;
                    BusinessTripDestinationHelper.ClearSitesExcept(application, ResidenceType.Other);
                    application.BusinessTripOtherSite = item;
#pragma warning disable CS0618
                    application.BusinessTripAddress = null;
#pragma warning restore CS0618
                }, out error);
            case BusinessTripPrivateHouseAddress:
                if (!Visible(profile, p => p.RequireBusinessTripAddress, ApplicationProfileConfigurationResolver.ShowBusinessTripAddress, application)
                    || application.BusinessTripAddressType != ResidenceType.PrivateHouse)
                    return Hidden(out error);
                return SetText(value, BusinessTripPrivateHouseAddressMaxLength, text =>
                {
                    application.BusinessTripAddressType = ResidenceType.PrivateHouse;
                    BusinessTripDestinationHelper.ClearSitesExcept(application, ResidenceType.PrivateHouse);
                    application.BusinessTripPrivateHouseAddress = text;
#pragma warning disable CS0618
                    application.BusinessTripAddress = null;
#pragma warning restore CS0618
                }, out error);
#pragma warning disable CS0618
            case BusinessTripAddress:
                if (!Visible(profile, p => p.RequireBusinessTripAddress, ApplicationProfileConfigurationResolver.ShowBusinessTripAddress, application))
                    return Hidden(out error);
                error = "Pick address type and a lodging/hotel/hospital/other site instead of the legacy catalog.";
                return false;
#pragma warning restore CS0618
            case InvitationRegion:
                if (!ShowInvitationAddress(profile, application))
                    return Hidden(out error);
                return Edited(SetLookup<Region>(objectSpace, value, item =>
                {
                    var stay = EnsureInvitationAddress(objectSpace, application);
                    stay.Region = item;
                    if (item == null || (stay.City?.Region != null && stay.City.Region.ID != item.ID))
                    {
                        stay.City = null;
                        ClearInvitationSitesIfCityMismatch(stay, null);
                    }
                }, out error));
            case InvitationCity:
                if (!ShowInvitationAddress(profile, application))
                    return Hidden(out error);
                return Edited(SetLookup<City>(objectSpace, value, item =>
                {
                    var stay = EnsureInvitationAddress(objectSpace, application);
                    stay.City = item;
                    if (item?.Region != null)
                        stay.Region = item.Region;
                    ClearInvitationSitesIfCityMismatch(stay, item);
                }, out error));
            case Address1:
                if (!Visible(profile, p => p.RequireAddress1, ApplicationProfileConfigurationResolver.ShowAddress1, application))
                    return true;
                if (!SetText(value, CaseAddressAutocomplete.MaxLength, text => application.Address1DefaultText = text, out error))
                    return false;
#pragma warning disable CS0618
                application.Address1 = null;
#pragma warning restore CS0618
                CaseSavedAddress.Remember(objectSpace, application, ApplicationProfileSavedAddressField.Address1, application.Address1DefaultText);
                return true;
            case Address2:
                if (!Visible(profile, p => p.RequireAddress2, ApplicationProfileConfigurationResolver.ShowAddress2, application))
                    return true;
                if (!SetText(value, CaseAddressAutocomplete.MaxLength, text => application.Address2DefaultText = text, out error))
                    return false;
                CaseSavedAddress.Remember(objectSpace, application, ApplicationProfileSavedAddressField.Address2, application.Address2DefaultText);
                return true;
            case InvitationAddressType:
                if (!ShowInvitationPlace(profile, application))
                    return Hidden(out error);
                return Edited(SetInvitationAddressType(objectSpace, application, value, out error));
            case InvitationLodging:
                if (!ShowInvitationPlace(profile, application))
                    return Hidden(out error);
                return Edited(SetLookup<Lodging>(objectSpace, value, item =>
                {
                    var stay = EnsureInvitationAddress(objectSpace, application);
                    stay.Type = ResidenceType.Lodging;
                    stay.ClearSitesExcept(ResidenceType.Lodging);
                    stay.Lodging = item;
                }, out error));
            case InvitationHotel:
                if (!ShowInvitationPlace(profile, application))
                    return Hidden(out error);
                return Edited(SetLookup<Hotel>(objectSpace, value, item =>
                {
                    var stay = EnsureInvitationAddress(objectSpace, application);
                    stay.Type = ResidenceType.Hotel;
                    stay.ClearSitesExcept(ResidenceType.Hotel);
                    stay.Hotel = item;
                }, out error));
            case InvitationHospital:
                if (!ShowInvitationPlace(profile, application))
                    return Hidden(out error);
                return Edited(SetLookup<Hospital>(objectSpace, value, item =>
                {
                    var stay = EnsureInvitationAddress(objectSpace, application);
                    stay.Type = ResidenceType.Hospital;
                    stay.ClearSitesExcept(ResidenceType.Hospital);
                    stay.Hospital = item;
                }, out error));
            case InvitationOtherSite:
                if (!ShowInvitationPlace(profile, application))
                    return Hidden(out error);
                return Edited(SetLookup<OtherSite>(objectSpace, value, item =>
                {
                    var stay = EnsureInvitationAddress(objectSpace, application);
                    stay.Type = ResidenceType.Other;
                    stay.ClearSitesExcept(ResidenceType.Other);
                    stay.OtherSite = item;
                }, out error));
            case InvitationPrivateHouse:
                if (!ShowInvitationPlace(profile, application))
                    return Hidden(out error);
                return Edited(SetText(value, BusinessTripPrivateHouseAddressMaxLength, text =>
                {
                    var stay = EnsureInvitationAddress(objectSpace, application);
                    stay.Type = ResidenceType.PrivateHouse;
                    stay.ClearSitesExcept(ResidenceType.PrivateHouse);
                    stay.PrivateHouseAddress = text;
                }, out error));
            case InvitationAlternativeAddress:
                if (!ShowInvitationAddress(profile, application))
                    return Hidden(out error);
                return SetLookup<AlternativeAddressesForInvitation>(objectSpace, value, item =>
                {
                    var stay = EnsureInvitationAddress(objectSpace, application);
                    stay.AlternativeAddress = item;
                }, out error);
            case Purpose:
                if (!Visible(profile, p => p.RequirePurpose, ApplicationProfileConfigurationResolver.ShowPurpose, application))
                    return Hidden(out error);
                if (!SetText(value, PurposeMaxLength, text => application.Purpose = text, out error))
                    return false;
                CaseSavedAddress.Remember(objectSpace, application, ApplicationProfileSavedAddressField.Purpose, application.Purpose);
                return true;
            case ContractorMinistry:
                if (profile?.RequireContractorMinistry != true)
                    return Hidden(out error);
                if (!SetText(value, ContractorMinistryMaxLength, text => application.ContractorMinistry = text, out error))
                    return false;
                CaseSavedAddress.Remember(
                    objectSpace,
                    application,
                    ApplicationProfileSavedAddressField.ContractorMinistry,
                    application.ContractorMinistry);
                return true;
            case Project:
                if (!Visible(profile, p => p.RequireProject, ApplicationProfileConfigurationResolver.ShowProjectContract, application))
                    return Hidden(out error);
                return SetLookup<ProjectContract>(objectSpace, value, item => application.ProjectContract = item!, out error);
            case Department:
                if (!Visible(profile, p => p.RequireDepartment, ApplicationProfileConfigurationResolver.ShowDepartment, application))
                    return Hidden(out error);
                return SetLookup<Department>(objectSpace, value, item => application.Department = item, out error);
            case Urgency:
                if (!Visible(profile, p => p.RequireUrgency, ApplicationProfileConfigurationResolver.ShowUrgency, application))
                    return Hidden(out error);
                return SetLookup<Urgency>(objectSpace, value, item => application.Urgency = item!, out error);
            case WorkPermitLocation:
                if (!ApplicationProfileConfigurationResolver.ShowCaseRequestedWorkPermitLocation(application))
                    return Hidden(out error);
                if (!SetWorkPermitLocation(value, application, out error))
                    return false;
                var workPermitStored = application.MovementPermitLocation;
                CaseSavedLocation.RememberAll(
                    objectSpace,
                    application,
                    ApplicationProfileSavedLocationField.WorkPermitLocation,
                    CaseLocationAutocomplete.ParseChips(workPermitStored, string.Empty));
                // Remember / profile fix-up must not drop multi-select chips.
                application.MovementPermitLocation = workPermitStored;
                CaseWorkPermitLocationCopy.EnsureForPeopleWithEmptyLocations(objectSpace, application);
                return true;
            default:
                error = ApplicationProfileLocalization.Field("CannotEdit");
                return false;
        }
    }

    /// <summary>
    /// Legacy Invitation region/city/type/place UI — replaced by Address 1 / Address 2.
    /// </summary>
    private static bool ShowInvitationAddress(ApplicationProfile? profile, ApplicationProfileInstance application)
    {
        _ = profile;
        _ = application;
        return false;
    }

    /// <summary>
    /// Legacy invitation stay type/site UI — replaced by Address 1 / Address 2.
    /// </summary>
    private static bool ShowInvitationPlace(ApplicationProfile? profile, ApplicationProfileInstance application)
    {
        _ = profile;
        _ = application;
        return false;
    }

    private static string ResidenceTypeLabel(ResidenceType type) =>
        type switch
        {
            ResidenceType.Lodging => ApplicationProfileLocalization.Msg("ApplicationProfile.Site.Lodging"),
            ResidenceType.Hotel => ApplicationProfileLocalization.Msg("ApplicationProfile.Site.Hotel"),
            ResidenceType.Hospital => ApplicationProfileLocalization.Msg("ApplicationProfile.Site.Hospital"),
            ResidenceType.Other => ApplicationProfileLocalization.Msg("ApplicationProfile.Site.Other"),
            ResidenceType.PrivateHouse => ApplicationProfileLocalization.Msg("ApplicationProfile.Site.PrivateHouse"),
            _ => type.ToString(),
        };

    public static bool IsInvitationSiteCatalogField(string? fieldKey) =>
        fieldKey is InvitationLodging or InvitationHotel or InvitationHospital or InvitationOtherSite;

    public static bool CanCreateInvitationSite(
        ApplicationWorkspaceCaseHeaderField field,
        IEnumerable<ApplicationWorkspaceCaseHeaderField>? fields)
    {
        if (field.ReadOnly || !IsInvitationSiteCatalogField(field.Key))
            return false;

        var cityId = fields?.FirstOrDefault(item => item.Key == InvitationCity)?.SelectedId;
        return cityId is Guid id && id != Guid.Empty;
    }

    private static void AddInvitationSite(
        List<ApplicationWorkspaceCaseHeaderField> fields,
        InvitationAddress? stay,
        Catalogs catalogs)
    {
        if (stay == null)
            return;

        switch (stay.Type)
        {
            case ResidenceType.Lodging:
                AddLookup(fields, InvitationLodging, ApplicationProfileLocalization.Field("InvitationLodging"), "purple", "📍",
                    visible: true,
                    stay.Lodging?.ID,
                    stay.Lodging?.FullAddress ?? string.Empty,
                    SitesForInvitationCity(catalogs.Lodgings, stay.City),
                    readOnly: false,
                    LookupFill(stay.Lodging?.ID, null));
                break;
            case ResidenceType.Hotel:
                AddLookup(fields, InvitationHotel, ApplicationProfileLocalization.Field("InvitationHotel"), "purple", "📍",
                    visible: true,
                    stay.Hotel?.ID,
                    stay.Hotel?.Name ?? string.Empty,
                    SitesForInvitationCity(catalogs.Hotels, stay.City),
                    readOnly: false,
                    LookupFill(stay.Hotel?.ID, null));
                break;
            case ResidenceType.Hospital:
                AddLookup(fields, InvitationHospital, ApplicationProfileLocalization.Field("InvitationHospital"), "purple", "📍",
                    visible: true,
                    stay.Hospital?.ID,
                    stay.Hospital?.Name ?? string.Empty,
                    SitesForInvitationCity(catalogs.Hospitals, stay.City),
                    readOnly: false,
                    LookupFill(stay.Hospital?.ID, null));
                break;
            case ResidenceType.Other:
                AddLookup(fields, InvitationOtherSite, ApplicationProfileLocalization.Field("InvitationOtherSite"), "purple", "📍",
                    visible: true,
                    stay.OtherSite?.ID,
                    stay.OtherSite?.FullAddress ?? string.Empty,
                    SitesForInvitationCity(catalogs.OtherSites, stay.City),
                    readOnly: false,
                    LookupFill(stay.OtherSite?.ID, null));
                break;
            case ResidenceType.PrivateHouse:
                AddShortText(fields, InvitationPrivateHouse, ApplicationProfileLocalization.Field("InvitationPrivateHouse"), "purple", "📍",
                    visible: true,
                    stay.PrivateHouseAddress,
                    BusinessTripPrivateHouseAddressMaxLength,
                    TextFill(stay.PrivateHouseAddress, null));
                break;
        }
    }

    private static IReadOnlyList<ApplicationWorkspaceLookupOption> SitesForInvitationCity(
        IReadOnlyList<SiteCatalogOption> sites,
        City? city)
    {
        if (city == null || city.ID == Guid.Empty)
            return Array.Empty<ApplicationWorkspaceLookupOption>();

        return FilterSitesByCity(sites, city.ID, city.NameTm);
    }

    private static bool SetInvitationAddressType(
        IObjectSpace objectSpace,
        ApplicationProfileInstance application,
        string? value,
        out string? error)
    {
        var stay = EnsureInvitationAddress(objectSpace, application);
        if (string.IsNullOrWhiteSpace(value))
        {
            stay.Type = null;
            stay.ClearSitesExcept(null);
            error = null;
            return true;
        }

        if (!TryParseResidenceTypeOptionId(value, out var type))
        {
            error = "Choose a valid invitation address type.";
            return false;
        }

        stay.Type = type;
        stay.ClearSitesExcept(type);
        error = null;
        return true;
    }

    private static void ClearInvitationSitesIfCityMismatch(InvitationAddress stay, City? city)
    {
        var cityId = city?.ID ?? Guid.Empty;
        if (stay.Lodging?.City != null && stay.Lodging.City.ID != cityId)
            stay.Lodging = null;
        if (stay.Hotel?.City != null && stay.Hotel.City.ID != cityId)
            stay.Hotel = null;
        if (stay.Hospital?.City != null && stay.Hospital.City.ID != cityId)
            stay.Hospital = null;
        if (stay.OtherSite?.City != null && stay.OtherSite.City.ID != cityId)
            stay.OtherSite = null;
    }

    private static bool EnsureAndAssignSummaryAddress(
        IObjectSpace objectSpace,
        ApplicationProfileInstance application,
        int slot,
        string? value,
        out string? error)
    {
        error = null;
        if (string.IsNullOrWhiteSpace(value) || !Guid.TryParse(value, out var id) || id == Guid.Empty)
        {
            ApplicationProfileInstanceAddressResolver.SetInstanceSummaryAddress(application, slot, null);
            return true;
        }

        var existing = ResolveAddressOfResidence(objectSpace, id);
        if (existing == null)
        {
            error = "Address was not found.";
            return false;
        }

        ApplicationProfileInstanceAddressResolver.SetInstanceSummaryAddress(application, slot, existing);
        return true;
    }

    /// <summary>
    /// Catalog rows may be loaded AsNoTracking for pickers; GetObjectByKey alone can miss them
    /// depending on ObjectSpace state. Query then attach so Address1/2 FKs stick on create draft.
    /// </summary>
    private static AddressOfResidence? ResolveAddressOfResidence(IObjectSpace objectSpace, Guid id)
    {
        if (objectSpace == null || id == Guid.Empty)
            return null;

        var existing = objectSpace.GetObjectByKey<AddressOfResidence>(id);
        if (existing != null)
            return existing;

        var match = objectSpace.GetObjectsQuery<AddressOfResidence>()
            .FirstOrDefault(row => row.ID == id);
        if (match == null)
            return null;

        return objectSpace.GetObject(match) as AddressOfResidence ?? match;
    }

    private static InvitationAddress EnsureInvitationAddress(
        IObjectSpace objectSpace,
        ApplicationProfileInstance application)
    {
        if (application.InvitationAddress != null)
            return application.InvitationAddress;

        var stay = objectSpace.CreateObject<InvitationAddress>();
        stay.ApplicationProfileInstance = application;
        application.InvitationAddress = stay;
        return stay;
    }

    private static bool Visible(
        ApplicationProfile? profile,
        Func<ApplicationProfile, bool> require,
        Func<ApplicationProfileInstance, bool> cfgShow,
        ApplicationProfileInstance application) =>
        profile != null ? require(profile) : cfgShow(application);

    private static void AddLookup(
        List<ApplicationWorkspaceCaseHeaderField> fields,
        string key,
        string label,
        string tone,
        string glyph,
        bool visible,
        Guid? selectedId,
        string displayValue,
        IReadOnlyList<ApplicationWorkspaceLookupOption> options,
        bool readOnly,
        ApplicationWorkspaceCaseSummaryFillState fillState)
    {
        if (!visible)
            return;

        fields.Add(new ApplicationWorkspaceCaseHeaderField
        {
            Key = key,
            Label = label,
            Kind = ApplicationWorkspaceCaseHeaderFieldKind.Lookup,
            Tone = tone,
            Glyph = glyph,
            SelectedId = selectedId,
            Value = selectedId is Guid id && id != Guid.Empty ? id.ToString("D") : string.Empty,
            DisplayValue = string.IsNullOrWhiteSpace(displayValue) ? "—" : displayValue,
            Options = options,
            ReadOnly = readOnly,
            FillState = fillState,
        });
    }

    private static void AddSubmitToOrganizationField(
        List<ApplicationWorkspaceCaseHeaderField> fields,
        ApplicationProfileInstance application,
        ApplicationProfile? profile,
        Catalogs catalogs)
    {
        // Via create list only — not profile.Require* alone (Direct hides this field).
        if (!ApplicationProfileConfigurationResolver.ShowSubmitToOrganization(application))
            return;

        var value = ApplicationProfileSubmitToOrganizationHelper
            .EncodeValue(application);
        var label = ApplicationProfileSubmitToOrganizationHelper
            .FormatDestinationLabel(application);
        var selectedId = application.SubmitToApprovingMinistryId
            ?? application.SubmitToApprovingMinistry?.ID
            ?? application.SubmitToMigrationServiceId
            ?? application.SubmitToMigrationService?.ID;

        fields.Add(new ApplicationWorkspaceCaseHeaderField
        {
            Key = SubmitToOrganization,
            Label = ApplicationProfileLocalization.Field("SubmitToOrganization"),
            Kind = ApplicationWorkspaceCaseHeaderFieldKind.Lookup,
            Tone = "teal",
            Glyph = "🏛",
            SelectedId = selectedId,
            Value = value,
            DisplayValue = string.IsNullOrWhiteSpace(label) ? "—" : label!,
            Options = catalogs.SubmitToOrganizations,
            ReadOnly = false,
            FillState = LookupFill(selectedId, defaultId: null),
        });
    }

    private static void AddDate(
        List<ApplicationWorkspaceCaseHeaderField> fields,
        string key,
        string label,
        string tone,
        string glyph,
        bool visible,
        DateTime? date,
        ApplicationWorkspaceCaseSummaryFillState fillState)
    {
        if (!visible)
            return;

        fields.Add(new ApplicationWorkspaceCaseHeaderField
        {
            Key = key,
            Label = label,
            Kind = ApplicationWorkspaceCaseHeaderFieldKind.Date,
            Tone = tone,
            Glyph = glyph,
            Value = date.HasValue ? date.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) : string.Empty,
            DisplayValue = date.HasValue ? date.Value.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture) : "—",
            ReadOnly = false,
            FillState = fillState,
        });
    }

    /// <summary>
    /// Soft-suppress Case summary Address 1 Empty when People &amp; links already has a
    /// resolved AddressOfResidence (common on extend / legacy apps without case Address1).
    /// </summary>
    /// <summary>Case Address 1 free text, with dual-read from obsolete catalog FK.</summary>
    public static string ResolveAddress1DefaultText(ApplicationProfileInstance? application)
    {
        if (application == null)
            return string.Empty;
        var text = CaseAddressAutocomplete.NormalizeDisplay(application.Address1DefaultText);
        if (!string.IsNullOrEmpty(text))
            return text;
#pragma warning disable CS0618
        return AddressOfResidenceReportText.CityAndStreet(application.Address1);
#pragma warning restore CS0618
    }

    public static bool RosterHasLinkedAddressOfResidence(ApplicationProfileInstance? application)
    {
        if (application?.PersonResolvedLinks == null)
            return false;

        foreach (var link in application.PersonResolvedLinks)
        {
            if (link == null)
                continue;
            if (link.LinkKind != ApplicationProfileInstancePersonLinkKind.AddressOfResidence)
                continue;
            if (link.LinkedObjectId is Guid id && id != Guid.Empty)
                return true;
        }

        return false;
    }

    private static void AddAddressObject(
        List<ApplicationWorkspaceCaseHeaderField> fields,
        string key,
        string label,
        bool visible,
        AddressOfResidence? address,
        IReadOnlyList<ApplicationWorkspaceLookupOption> addressOptions,
        bool rosterSatisfiesRequiredSlot = false)
    {
        if (!visible)
            return;

        var display = AddressOfResidenceReportText.CityAndStreet(address);
        // Address 2 is optional completeness; Address 1 is required when shown empty
        // unless roster already linked an address (soft suppress).
        var requiredSlot = string.Equals(key, Address1, StringComparison.Ordinal);
        var fillState = address != null
            ? ApplicationWorkspaceCaseSummaryFillState.Officer
            : requiredSlot && !rosterSatisfiesRequiredSlot
                ? ApplicationWorkspaceCaseSummaryFillState.Empty
                : ApplicationWorkspaceCaseSummaryFillState.Default;

        var options = addressOptions ?? Array.Empty<ApplicationWorkspaceLookupOption>();
        if (address != null && options.All(option => option.Id != address.ID))
        {
            var selectedLabel = string.IsNullOrWhiteSpace(display) ? "—" : display;
            options = options
                .Prepend(new ApplicationWorkspaceLookupOption
                {
                    Id = address.ID,
                    DisplayName = selectedLabel,
                    SearchText = BuildDiacriticSearchHaystack(selectedLabel),
                })
                .ToList();
        }

        fields.Add(new ApplicationWorkspaceCaseHeaderField
        {
            Key = key,
            Label = ResolveAddressFieldLabel(key, label),
            Kind = ApplicationWorkspaceCaseHeaderFieldKind.AddressObject,
            Tone = "purple",
            Glyph = "📍",
            SelectedId = address?.ID,
            Value = address?.ID.ToString("D") ?? string.Empty,
            DisplayValue = string.IsNullOrWhiteSpace(display) ? "—" : display,
            Options = options,
            ReadOnly = false,
            FillState = fillState,
        });
    }

    private static string ResolveAddressFieldLabel(string key, string label)
    {
        if (!string.IsNullOrWhiteSpace(label)
            && !label.StartsWith("ApplicationProfile.Field.", StringComparison.Ordinal))
            return label;

        if (string.Equals(key, Address2, StringComparison.Ordinal))
            return "Address 2";
        return "Address 1";
    }

    /// <summary>Legacy catalog AddressObject — case summary Address 1/2 are free text now.</summary>
    public static bool IsAddressObjectField(string? key) => false;

    public static bool IsAddress1DefaultTextField(string? key) =>
        string.Equals(key, Address1, StringComparison.Ordinal);

    public static bool IsAddressDefaultTextField(string? key) =>
        IsAddress1DefaultTextField(key) || IsAddress2DefaultTextField(key);

    public static bool IsAddress2DefaultTextField(string? key) =>
        string.Equals(key, Address2, StringComparison.Ordinal);

    public static bool IsPurposeTextField(string? key) =>
        string.Equals(key, Purpose, StringComparison.Ordinal);

    public static bool IsContractorMinistryTextField(string? key) =>
        string.Equals(key, ContractorMinistry, StringComparison.Ordinal);

    public static int AddressSlotForKey(string? key) =>
        string.Equals(key, Address2, StringComparison.Ordinal) ? 2 : 1;

    /// <summary>
    /// Haystack for DxComboBox AutoSearch: folded ASCII + original so "turk" and "türk" both hit.
    /// </summary>
    public static string BuildDiacriticSearchHaystack(string? displayName)
    {
        var raw = (displayName ?? string.Empty).Trim();
        if (raw.Length == 0)
            return string.Empty;

        var folded = PersonSearchTextNormalizer.Fold(raw);
        if (string.IsNullOrEmpty(folded))
            return raw;

        return string.Equals(folded, raw, StringComparison.OrdinalIgnoreCase)
            ? folded
            : folded + " " + raw;
    }

    /// <summary>
    /// Folded display label used to collapse duplicate residence rows in pickers.
    /// </summary>
    public static string AddressOptionDedupKey(ApplicationWorkspaceLookupOption? option)
    {
        if (option == null)
            return string.Empty;
        var label = (option.DisplayName ?? string.Empty).Trim();
        if (label.Length == 0 || label == "—")
            return string.Empty;
        return PersonSearchTextNormalizer.Fold(label);
    }

    /// <summary>
    /// Keeps one option per folded display label. Prefer <paramref name="preferId"/> when set.
    /// </summary>
    public static IReadOnlyList<ApplicationWorkspaceLookupOption> DeduplicateAddressOptions(
        IEnumerable<ApplicationWorkspaceLookupOption>? options,
        Guid? preferId = null)
    {
        var list = options?.Where(option => option != null).ToList()
            ?? new List<ApplicationWorkspaceLookupOption>();
        if (list.Count <= 1)
            return list;

        var result = new List<ApplicationWorkspaceLookupOption>(list.Count);
        var seen = new HashSet<string>(StringComparer.Ordinal);

        void TryAdd(ApplicationWorkspaceLookupOption option)
        {
            var key = AddressOptionDedupKey(option);
            if (!seen.Add(key))
                return;
            result.Add(option);
        }

        if (preferId is Guid preferred && preferred != Guid.Empty)
        {
            var match = list.FirstOrDefault(option => option.Id == preferred);
            if (match != null)
                TryAdd(match);
        }

        foreach (var option in list)
            TryAdd(option);

        return result;
    }

    public static bool AddressOptionMatchesSearch(
        ApplicationWorkspaceLookupOption option,
        string rawSearch,
        string? foldedNeedle = null)
    {
        if (option == null)
            return false;
        if (string.IsNullOrWhiteSpace(rawSearch))
            return true;

        var needle = foldedNeedle ?? PersonSearchTextNormalizer.Fold(rawSearch);
        var display = option.DisplayName ?? string.Empty;
        var folded = PersonSearchTextNormalizer.Fold(display);
        if (!string.IsNullOrEmpty(needle) && folded.Contains(needle, StringComparison.Ordinal))
            return true;
        if (display.Contains(rawSearch, StringComparison.OrdinalIgnoreCase))
            return true;
        var haystack = option.SearchText ?? string.Empty;
        return !string.IsNullOrEmpty(needle)
            && haystack.Contains(needle, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Upsert case-summary Address 1/2 from the Linked Records address edit shape.
    /// </summary>
    public static bool TryUpsertSummaryAddress(
        IObjectSpace objectSpace,
        ApplicationProfileInstance application,
        string fieldKey,
        AddressOfResidenceEdit edit,
        out string? error)
    {
        error = null;
        if (objectSpace == null || application == null || edit == null)
        {
            error = "Address was not found.";
            return false;
        }

        var slot = AddressSlotForKey(fieldKey);
        var preferId = ApplicationProfileInstanceAddressResolver.GetInstanceSummaryAddress(application, slot)?.ID;
        if (!AddressOfResidenceCatalogHelper.TryUpsertFromEdit(
                objectSpace, edit, preferId, out var address, out error)
            || address == null)
            return false;

        ApplicationProfileInstanceAddressResolver.SetInstanceSummaryAddress(application, slot, address);
        return true;
    }

    private static void AddText(
        List<ApplicationWorkspaceCaseHeaderField> fields,
        string key,
        string label,
        string tone,
        string glyph,
        bool visible,
        string? text,
        ApplicationWorkspaceCaseSummaryFillState fillState)
    {
        if (!visible)
            return;

        var value = text?.Trim() ?? string.Empty;
        fields.Add(new ApplicationWorkspaceCaseHeaderField
        {
            Key = key,
            Label = label,
            Kind = ApplicationWorkspaceCaseHeaderFieldKind.Text,
            Tone = tone,
            Glyph = glyph,
            Value = value,
            DisplayValue = string.IsNullOrWhiteSpace(value) ? "—" : value,
            ReadOnly = false,
            FillState = fillState,
        });
    }

    private static void AddShortText(
        List<ApplicationWorkspaceCaseHeaderField> fields,
        string key,
        string label,
        string tone,
        string glyph,
        bool visible,
        string? text,
        int maxLength,
        ApplicationWorkspaceCaseSummaryFillState fillState)
    {
        if (!visible)
            return;

        var value = text?.Trim() ?? string.Empty;
        fields.Add(new ApplicationWorkspaceCaseHeaderField
        {
            Key = key,
            Label = label,
            Kind = ApplicationWorkspaceCaseHeaderFieldKind.ShortText,
            Tone = tone,
            Glyph = glyph,
            Value = value,
            DisplayValue = string.IsNullOrWhiteSpace(value) ? "—" : value,
            ReadOnly = false,
            MaxLength = maxLength,
            FillState = fillState,
        });
    }

    private static void AddCommaSeparatedMultiSelect(
        List<ApplicationWorkspaceCaseHeaderField> fields,
        string key,
        string label,
        string tone,
        string glyph,
        bool visible,
        string? storedValue,
        string displayValue,
        IReadOnlyList<string> catalogOptions,
        bool readOnly,
        ApplicationWorkspaceCaseSummaryFillState fillState)
    {
        if (!visible)
            return;

        fields.Add(new ApplicationWorkspaceCaseHeaderField
        {
            Key = key,
            Label = label,
            Kind = ApplicationWorkspaceCaseHeaderFieldKind.CommaSeparatedMultiSelect,
            Tone = tone,
            Glyph = glyph,
            Value = storedValue?.Trim() ?? string.Empty,
            DisplayValue = string.IsNullOrWhiteSpace(displayValue) ? "—" : displayValue,
            MultiSelectOptions = catalogOptions,
            ReadOnly = readOnly,
            FillState = fillState,
        });
    }

    private static bool SetLookup<T>(
        IObjectSpace objectSpace,
        string? value,
        Action<T?> assign,
        out string? error)
        where T : class
    {
        error = null;
        if (string.IsNullOrWhiteSpace(value) || !Guid.TryParse(value, out var id) || id == Guid.Empty)
        {
            assign(null);
            return true;
        }

        var item = objectSpace.GetObjectByKey<T>(id);
        if (item == null)
        {
            error = "The selected value is no longer available.";
            return false;
        }

        assign(item);
        return true;
    }

    private static Region? ResolveCityRegion(IObjectSpace objectSpace, City? city)
    {
        if (city == null)
            return null;
        if (city.Region != null)
            return city.Region;

        try
        {
            objectSpace.ReloadObject(city);
        }
        catch (Exception)
        {
            return city.Region;
        }

        return city.Region;
    }

    private static bool SetBorderZone(string? value, ApplicationProfileInstance application, out string? error)
    {
        error = null;
        if (string.IsNullOrWhiteSpace(value))
        {
            application.BorderZoneLocation = null;
            return true;
        }

        var trimmed = value.Trim();
        if (trimmed.Length > 500)
        {
            error = "Border zone selection is too long.";
            return false;
        }

        application.BorderZoneLocation = trimmed;
        return true;
    }

    private static bool SetWorkPermitLocation(string? value, ApplicationProfileInstance application, out string? error)
    {
        error = null;
        if (string.IsNullOrWhiteSpace(value))
        {
            application.MovementPermitLocation = null;
            return true;
        }

        var trimmed = value.Trim();
        if (trimmed.Length > 500)
        {
            error = "Work permit location selection is too long.";
            return false;
        }

        application.MovementPermitLocation = trimmed;
        return true;
    }

    private static string FormatBorderZoneDisplay(string? preferred, string? fallback)
    {
        if (!string.IsNullOrWhiteSpace(preferred) && !BorderZoneSelectionHelper.IsNoneValue(preferred))
            return preferred.Trim();
        if (!string.IsNullOrWhiteSpace(fallback) && !BorderZoneSelectionHelper.IsNoneValue(fallback))
            return fallback.Trim();
        return BorderZoneSelectionHelper.NoneValue;
    }

    private static ApplicationWorkspaceCaseSummaryFillState BorderZoneFill(string? stored, string? defaultStored)
    {
        var storedNone = string.IsNullOrWhiteSpace(stored) || BorderZoneSelectionHelper.IsNoneValue(stored);
        var defaultNone = string.IsNullOrWhiteSpace(defaultStored) || BorderZoneSelectionHelper.IsNoneValue(defaultStored);
        if (storedNone)
        {
            return defaultNone
                ? ApplicationWorkspaceCaseSummaryFillState.Default
                : ApplicationWorkspaceCaseSummaryFillState.Empty;
        }

        return MultiSelectFill(stored, defaultStored);
    }

    /// <summary>
    /// Case requested BZ / WP location defaults are optional — empty never blocks Create.
    /// </summary>
    private static ApplicationWorkspaceCaseSummaryFillState OptionalRequestedLocationFill(
        string? stored,
        string? defaultStored)
    {
        var selected = NormalizeMultiSelect(stored);
        if (selected.Count == 0)
            return ApplicationWorkspaceCaseSummaryFillState.Default;
        return MultiSelectFill(stored, defaultStored);
    }

    private static ApplicationWorkspaceCaseSummaryFillState ProcessNumberFill(
        ApplicationProfileInstance application,
        string processNumber)
    {
        if (!string.IsNullOrWhiteSpace(processNumber))
            return ApplicationWorkspaceCaseSummaryFillState.Officer;

        return ApplicationProcessNumberHelper.HasProcessStartedStep(application)
            ? ApplicationWorkspaceCaseSummaryFillState.Empty
            : ApplicationWorkspaceCaseSummaryFillState.Default;
    }

    private static ApplicationProfileInstance? ResolveTargetApplicationProfileInstance(
        ApplicationProfileInstance application,
        IObjectSpace? objectSpace,
        Guid? targetId)
    {
        var target = application.TargetApplicationProfileInstance;
        if (target != null)
            return target;
        if (objectSpace == null || targetId is not Guid id || id == Guid.Empty)
            return null;
        return objectSpace.GetObjectByKey<ApplicationProfileInstance>(id);
    }

    private static IReadOnlyList<ApplicationWorkspaceLookupOption> EnsureSelectedTargetOption(
        IReadOnlyList<ApplicationWorkspaceLookupOption> options,
        ApplicationProfileInstance? selected)
    {
        if (selected == null || selected.ID == Guid.Empty)
            return options;
        if (options.Any(o => o.Id == selected.ID))
            return options;

        var selectedOption = Catalogs.ToTargetApplicationLookupOption(selected);
        if (options.Count == 0)
            return [selectedOption];

        var list = new List<ApplicationWorkspaceLookupOption>(options.Count + 1) { selectedOption };
        list.AddRange(options);
        return list;
    }

    /// <summary>
    /// Officer-facing label: number · date · profile (never a GUID).
    /// </summary>
    private static string FormatTargetInstanceLabel(ApplicationProfileInstance? target)
    {
        if (target == null)
            return string.Empty;

        var number = !string.IsNullOrWhiteSpace(target.FullApplicationNumber)
            ? target.FullApplicationNumber.Trim()
            : target.ApplicationNumber?.Trim() ?? string.Empty;
        var date = target.ApplicationDate == default
            ? string.Empty
            : target.ApplicationDate.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture);
        var profileName = target.ApplicationProfile?.DisplayName
            ?? target.ApplicationProfile?.Name
            ?? string.Empty;

        return string.Join(
            " · ",
            new[] { number, date, profileName }.Where(s => !string.IsNullOrWhiteSpace(s)));
    }

    private static bool TrySetTargetApplicationProfileInstance(
        ApplicationProfileInstance application,
        IObjectSpace objectSpace,
        string? value,
        out string? error)
    {
        error = null;
        if (application.People?.Any(p => p != null && p.ID != Guid.Empty) == true
            && application.TargetApplicationProfileInstanceId.HasValue
            && application.TargetApplicationProfileInstanceId.Value != Guid.Empty)
        {
            error = "Target application cannot change after people are linked to this Seretmezlik case.";
            return false;
        }

        if (string.IsNullOrWhiteSpace(value))
        {
            application.TargetApplicationProfileInstance = null;
            application.TargetApplicationProfileInstanceId = null;
            ApplicationProfileInstanceSeretmezlikSourceProgress.Clear(application);
            return true;
        }

        if (!Guid.TryParse(value.Trim(), out var id) || id == Guid.Empty)
        {
            error = "Select a valid target application.";
            return false;
        }

        if (id == application.ID)
        {
            error = "A Seretmezlik case cannot target itself.";
            return false;
        }

        var target = objectSpace.GetObjectByKey<ApplicationProfileInstance>(id);
        if (target == null)
        {
            error = "Target application was not found.";
            return false;
        }

        if (ApplicationProfileConfigurationResolver.IsSeretmezlikInstance(target))
        {
            error = "Choose an issuance case, not another Seretmezlik case.";
            return false;
        }

        var previousTargetId = application.TargetApplicationProfileInstanceId
            ?? application.TargetApplicationProfileInstance?.ID;
        application.TargetApplicationProfileInstance = target;
        application.TargetApplicationProfileInstanceId = target.ID;
        if (previousTargetId != target.ID)
            ApplicationProfileInstanceSeretmezlikSourceProgress.Clear(application);
        return true;
    }

    private static IReadOnlyList<ApplicationWorkspaceLookupOption> LoadSourceProgressOptions(
        ApplicationProfileInstance application,
        IObjectSpace? objectSpace,
        ApplicationProfileInstance? target,
        ApplicationProfileInstanceProgress? selected)
    {
        IReadOnlyList<ApplicationProfileInstanceProgress> steps;
        var targetId = target?.ID
            ?? application.TargetApplicationProfileInstanceId
            ?? application.TargetApplicationProfileInstance?.ID;
        if (objectSpace != null && targetId is Guid id && id != Guid.Empty)
            steps = ApplicationProfileInstanceSeretmezlikSourceProgress.ListSelectable(objectSpace, id);
        else
            steps = ApplicationProfileInstanceSeretmezlikSourceProgress.ListSelectable(target);

        var options = steps
            .Select(ApplicationProfileInstanceSeretmezlikSourceProgress.ToLookupOption)
            .ToList();
        if (selected != null
            && selected.ID != Guid.Empty
            && options.All(option => option.Id != selected.ID))
        {
            options.Insert(0, ApplicationProfileInstanceSeretmezlikSourceProgress.ToLookupOption(selected));
        }

        return options;
    }

    private static bool SetDate(string? value, Action<DateTime?> assign, out string? error)
    {
        error = null;
        if (string.IsNullOrWhiteSpace(value))
        {
            assign(null);
            return true;
        }

        if (!DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
            && !DateTime.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out date))
        {
            error = "Enter a valid date.";
            return false;
        }

        assign(date.Date);
        return true;
    }

    private static bool SetText(string? value, int maxLength, Action<string?> assign, out string? error)
    {
        error = null;
        if (string.IsNullOrWhiteSpace(value))
        {
            assign(null);
            return true;
        }

        var trimmed = value.Trim();
        if (trimmed.Length > maxLength)
        {
            error = $"Text cannot exceed {maxLength} characters.";
            return false;
        }

        assign(trimmed);
        return true;
    }

    internal static bool TrySetInstanceNumber(ApplicationProfileInstance application, string? value, out string? error)
    {
        error = null;
        if (string.IsNullOrWhiteSpace(value))
        {
            error = "Enter an application number.";
            return false;
        }

        var trimmed = value.Trim();
        if (trimmed.Length > InstanceNumberMaxLength)
        {
            error = $"Application number cannot exceed {InstanceNumberMaxLength} characters.";
            return false;
        }

        ApplicationManualNumberParser.Parse(trimmed, out var full, out var prefix, out var number);
        application.FullApplicationNumber = full;
        if (!string.IsNullOrEmpty(prefix))
            application.AppNumberPrefix = prefix;
        if (!string.IsNullOrEmpty(number))
        {
            if (number.Length > 50)
            {
                error = "Application number sequence cannot exceed 50 characters.";
                return false;
            }

            application.ApplicationNumber = number;
        }
        else
        {
            if (full.Length > 50)
            {
                error = "Application number cannot exceed 50 characters.";
                return false;
            }

            application.ApplicationNumber = full;
        }

        application.IsManualEntry = true;
        return true;
    }

    internal static bool TrySetInstanceDate(ApplicationProfileInstance application, string? value, out string? error)
    {
        error = null;
        if (string.IsNullOrWhiteSpace(value))
        {
            error = "Enter an application date.";
            return false;
        }

        if (!SetDate(value, date =>
            {
                if (date == null)
                    return;
                application.ApplicationDate = date.Value;
                application.Year = date.Value.Year;
                application.Month = date.Value.Month;
            }, out error))
            return false;

        if (application.ApplicationDate == default)
        {
            error = "Enter an application date.";
            return false;
        }

        application.IsManualEntry = true;
        return true;
    }

    private static string FormatInstanceNumber(ApplicationProfileInstance application)
    {
        if (!string.IsNullOrWhiteSpace(application.FullApplicationNumber))
            return application.FullApplicationNumber.Trim();
        if (!string.IsNullOrWhiteSpace(application.ApplicationNumber))
            return application.ApplicationNumber.Trim();
        return string.Empty;
    }

    /// <summary>
    /// Department is optional on create and on the case. Address 1 and Address 2 block only
    /// cases created after those fields were required (<see cref="ApplicationProfileInstance.RequireLaterSummaryFields"/>).
    /// </summary>
    private static ApplicationWorkspaceCaseSummaryFillState LaterSummaryFill(
        ApplicationProfileInstance application,
        string key,
        ApplicationWorkspaceCaseSummaryFillState fill)
    {
        if (fill != ApplicationWorkspaceCaseSummaryFillState.Empty)
            return fill;

        if (string.Equals(key, Department, StringComparison.Ordinal))
            return ApplicationWorkspaceCaseSummaryFillState.Default;

        if (application.RequireLaterSummaryFields)
            return fill;

        if (string.Equals(key, Address1, StringComparison.Ordinal)
            || string.Equals(key, Address2, StringComparison.Ordinal))
            return ApplicationWorkspaceCaseSummaryFillState.Default;

        return fill;
    }

    private static ApplicationWorkspaceCaseSummaryFillState LookupFill(Guid? selectedId, Guid? defaultId)
    {
        var empty = selectedId == null || selectedId == Guid.Empty;
        var matches = !empty
            && defaultId is Guid id
            && id != Guid.Empty
            && selectedId == id;
        return ApplicationWorkspaceCaseSummaryFill.Resolve(empty, matches);
    }

    /// <summary>
    /// VISA2014 (and other IsManualEntry) rows have no origin geography. Empty From region/city
    /// must not count as Case summary readiness gaps or paint red tiles; officer-created
    /// (auto-numbered) instances still treat empty From* as required.
    /// </summary>
    private static ApplicationWorkspaceCaseSummaryFillState FromGeoLookupFill(
        ApplicationProfileInstance application,
        Guid? selectedId,
        Guid? defaultId)
    {
        var empty = selectedId == null || selectedId == Guid.Empty;
        if (empty && application.IsManualEntry)
            return ApplicationWorkspaceCaseSummaryFillState.Default;

        return LookupFill(selectedId, defaultId);
    }

    private static ApplicationWorkspaceCaseSummaryFillState DateFill(DateTime? date, DateTime? defaultDate)
    {
        var empty = date == null || date.Value == default;
        var matches = !empty
            && defaultDate is DateTime expected
            && expected != default
            && date.Value.Date == expected.Date;
        return ApplicationWorkspaceCaseSummaryFill.Resolve(empty, matches);
    }

    private static ApplicationWorkspaceCaseSummaryFillState TextFill(string? value, string? defaultValue)
    {
        var trimmed = value?.Trim() ?? string.Empty;
        var defaultTrimmed = defaultValue?.Trim() ?? string.Empty;
        return ApplicationWorkspaceCaseSummaryFill.Resolve(
            string.IsNullOrWhiteSpace(trimmed),
            !string.IsNullOrWhiteSpace(defaultTrimmed)
                && string.Equals(trimmed, defaultTrimmed, StringComparison.Ordinal));
    }

    private static ApplicationWorkspaceCaseSummaryFillState MultiSelectFill(string? stored, string? defaultStored)
    {
        var selected = NormalizeMultiSelect(stored);
        var defaults = NormalizeMultiSelect(defaultStored);
        return ApplicationWorkspaceCaseSummaryFill.Resolve(
            selected.Count == 0,
            selected.Count > 0
                && defaults.Count == selected.Count
                && selected.SequenceEqual(defaults, StringComparer.OrdinalIgnoreCase));
    }

    private static IReadOnlyList<string> NormalizeMultiSelect(string? stored)
    {
        if (string.IsNullOrWhiteSpace(stored) || CommaSeparatedSelectionHelper.IsNoneValue(stored))
            return [];

        return CommaSeparatedSelectionHelper.ParseSelected(stored)
            .Select(item => item.Trim())
            .Where(item => item.Length > 0)
            .OrderBy(item => item, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static Guid? DefaultId(Guid? navigationId, Guid? foreignKey)
    {
        if (navigationId is Guid id && id != Guid.Empty)
            return id;
        if (foreignKey is Guid fk && fk != Guid.Empty)
            return fk;
        return null;
    }

    private static bool Hidden(out string? error)
    {
        error = "That field is not required on this profile.";
        return false;
    }

    private static string LookupLabel(LookupBase? item)
    {
        if (item == null)
            return string.Empty;

        var localized = LookupLocalization.GetDisplayName(item);
        if (!string.IsNullOrWhiteSpace(localized))
            return localized;
        if (!string.IsNullOrWhiteSpace(item.NameTm))
            return item.NameTm;
#pragma warning disable CS0618
        if (!string.IsNullOrWhiteSpace(item.Name))
            return item.Name;
#pragma warning restore CS0618
        return string.IsNullOrWhiteSpace(item.Code) ? string.Empty : item.Code;
    }

    private static string FormatBusinessTripAddress(BusinessTripAddress? address)
    {
        if (address == null)
            return string.Empty;
        if (!string.IsNullOrWhiteSpace(address.FullAddress))
            return address.FullAddress.Trim();
        return LookupLabel(address.City);
    }

    private static Guid ResidenceTypeOptionId(ResidenceType type) =>
        // Must not use 0-only Guid for Lodging (enum 0) — LookupFill treats Guid.Empty as empty.
        Guid.Parse($"00000000-0000-0000-b7a1-{(int)type:D12}");

    private static bool TryParseResidenceTypeOptionId(string? value, out ResidenceType type)
    {
        type = default;
        if (!Guid.TryParse(value, out var id))
            return false;
        foreach (ResidenceType candidate in Enum.GetValues(typeof(ResidenceType)))
        {
            if (ResidenceTypeOptionId(candidate) == id)
            {
                type = candidate;
                return true;
            }
        }

        return false;
    }

    private static bool SetBusinessTripAddressType(
        ApplicationProfileInstance application,
        string? value,
        out string? error)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            application.BusinessTripAddressType = null;
            BusinessTripDestinationHelper.ClearSitesExcept(application, keep: null);
#pragma warning disable CS0618
            application.BusinessTripAddress = null;
#pragma warning restore CS0618
            error = null;
            return true;
        }

        if (!TryParseResidenceTypeOptionId(value, out var type))
        {
            error = "Choose a valid business trip address type.";
            return false;
        }

        application.BusinessTripAddressType = type;
        BusinessTripDestinationHelper.ClearSitesExcept(application, type);
#pragma warning disable CS0618
        application.BusinessTripAddress = null;
#pragma warning restore CS0618
        error = null;
        return true;
    }

    internal static IReadOnlyList<ApplicationWorkspaceLookupOption> CitiesForSelectedRegion(
        IReadOnlyList<ApplicationProfileWizardLookupItem> cities,
        IReadOnlyList<ApplicationProfileWizardLookupItem> regions,
        Guid? regionId)
    {
        if (cities == null || cities.Count == 0)
            return Array.Empty<ApplicationWorkspaceLookupOption>();

        return ApplicationProfileWizardLookupData.CitiesForRegion(cities, regions, regionId)
            .Select(item => new ApplicationWorkspaceLookupOption
            {
                Id = item.Id,
                DisplayName = item.DisplayName,
            })
            .ToList();
    }

    internal static IReadOnlyList<ApplicationWorkspaceLookupOption> FilterSitesByCity(
        IReadOnlyList<SiteCatalogOption> sites,
        Guid? cityId,
        string? cityName = null)
    {
        IEnumerable<SiteCatalogOption> query = sites;
        var hasCityId = cityId is Guid id && id != Guid.Empty;
        var hasCityName = !string.IsNullOrWhiteSpace(cityName);
        if (hasCityId || hasCityName)
        {
            query = sites.Where(site =>
                (hasCityId && site.CityId == cityId)
                || (hasCityName && LookupCatalogMatchHelper.KeysEqual(site.CityName, cityName)));
        }

        return query
            .Select(s => new ApplicationWorkspaceLookupOption { Id = s.Id, DisplayName = s.DisplayName })
            .Where(s => !string.IsNullOrWhiteSpace(s.DisplayName))
            .OrderBy(s => s.DisplayName, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }

    internal sealed record SiteCatalogOption(Guid Id, string DisplayName, Guid? CityId, string? CityName = null);

    private static void ClearTripSitesIfCityMismatch(ApplicationProfileInstance application, City? toCity)
    {
        if (toCity == null)
            return;

        if (application.BusinessTripLodging?.City != null
            && application.BusinessTripLodging.City.ID != toCity.ID)
            application.BusinessTripLodging = null;
        if (application.BusinessTripHotel?.City != null
            && application.BusinessTripHotel.City.ID != toCity.ID)
            application.BusinessTripHotel = null;
        if (application.BusinessTripHospital?.City != null
            && application.BusinessTripHospital.City.ID != toCity.ID)
            application.BusinessTripHospital = null;
        if (application.BusinessTripOtherSite?.City != null
            && application.BusinessTripOtherSite.City.ID != toCity.ID)
            application.BusinessTripOtherSite = null;
    }

    private sealed class Catalogs
    {
        public static Catalogs Empty { get; } = new();

        public IReadOnlyList<ApplicationWorkspaceLookupOption> VisaTypes { get; init; } = [];
        public IReadOnlyList<ApplicationWorkspaceLookupOption> VisaCategories { get; init; } = [];
        public IReadOnlyList<ApplicationWorkspaceLookupOption> VisaPeriods { get; init; } = [];
        public IReadOnlyList<ApplicationWorkspaceLookupOption> MigrationServices { get; init; } = [];
        public IReadOnlyList<ApplicationWorkspaceLookupOption> ProjectContracts { get; init; } = [];
        public IReadOnlyList<ApplicationWorkspaceLookupOption> Departments { get; init; } = [];
        public IReadOnlyList<ApplicationWorkspaceLookupOption> Urgencies { get; init; } = [];
        public IReadOnlyList<ApplicationProfileWizardLookupItem> Cities { get; init; } = [];
        public IReadOnlyList<ApplicationProfileWizardLookupItem> RegionCatalog { get; init; } = [];
        public IReadOnlyList<ApplicationWorkspaceLookupOption> Regions { get; init; } = [];
        public IReadOnlyList<ApplicationWorkspaceLookupOption> ResidenceTypes { get; init; } = [];
        public IReadOnlyList<SiteCatalogOption> Lodgings { get; init; } = [];
        public IReadOnlyList<SiteCatalogOption> Hotels { get; init; } = [];
        public IReadOnlyList<SiteCatalogOption> Hospitals { get; init; } = [];
        public IReadOnlyList<SiteCatalogOption> OtherSites { get; init; } = [];
        public IReadOnlyList<ApplicationWorkspaceLookupOption> BusinessTripAddresses { get; init; } = [];
        public IReadOnlyList<ApplicationWorkspaceLookupOption> CheckPoints { get; init; } = [];
        public IReadOnlyList<ApplicationWorkspaceLookupOption> AlternativeAddresses { get; init; } = [];
        public IReadOnlyList<ApplicationWorkspaceLookupOption> AddressesOfResidence { get; init; } = [];
        public IReadOnlyList<ApplicationWorkspaceLookupOption> TargetApplicationProfileInstances { get; init; } = [];
        public IReadOnlyList<ApplicationWorkspaceLookupOption> SubmitToOrganizations { get; init; } = [];
        public IReadOnlyList<string> BorderZoneNames { get; init; } = [];
        public IReadOnlyList<string> WorkPermittedLocationNames { get; init; } = [];

        public static Catalogs Load(IObjectSpace objectSpace, ApplicationProfileInstance? application = null)
        {
            var regions = ApplicationProfileWizardLookupData.LoadRegions(objectSpace);
            return new()
            {
                VisaTypes = LoadItems<VisaType>(objectSpace),
                VisaCategories = LoadItems<VisaCategory>(objectSpace),
                VisaPeriods = LoadItems<VisaPeriod>(objectSpace),
                MigrationServices = LoadItems<MigrationService>(objectSpace),
                ProjectContracts = LoadItems<ProjectContract>(objectSpace),
                Departments = LoadItems<Department>(objectSpace),
                Urgencies = LoadItems<Urgency>(objectSpace),
                Cities = ApplicationProfileWizardLookupData.LoadCities(objectSpace),
                RegionCatalog = regions,
                Regions = ToLookupOptions(regions),
                ResidenceTypes = LoadResidenceTypes(),
                Lodgings = LoadLodgings(objectSpace),
                Hotels = LoadHotels(objectSpace),
                Hospitals = LoadHospitals(objectSpace),
                OtherSites = LoadOtherSites(objectSpace),
#pragma warning disable CS0618
                BusinessTripAddresses = LoadBusinessTripAddresses(objectSpace),
#pragma warning restore CS0618
                CheckPoints = LoadItems<CheckPoint>(objectSpace),
                AlternativeAddresses = LoadAlternativeAddresses(objectSpace),
                AddressesOfResidence = LoadAddressesOfResidence(objectSpace, application),
                TargetApplicationProfileInstances = LoadTargetApplicationProfileInstances(objectSpace),
                SubmitToOrganizations = LoadSubmitToOrganizationOptions(objectSpace),
                BorderZoneNames = Array.Empty<string>(),
                WorkPermittedLocationNames = Array.Empty<string>(),
            };
        }

        /// <summary>
        /// Case-summary / wizard address picker: recent residences (shared + person-linked),
        /// collapsed by folded display label so duplicate streets appear once.
        /// </summary>
        private static IReadOnlyList<ApplicationWorkspaceLookupOption> LoadAddressesOfResidence(IObjectSpace objectSpace, ApplicationProfileInstance? application)
        {
            var mapped = objectSpace.GetObjectsQuery<AddressOfResidence>()
                .AsNoTracking()
                .Include(row => row.Region)
                .Include(row => row.City)
                .Include(row => row.Lodging)
                .Include(row => row.Hotel)
                .Include(row => row.Hospital)
                .Include(row => row.OtherSite)
                .OrderByDescending(row => row.ID)
                .Take(1500)
                .AsEnumerable()
                .Select(row =>
                {
                    var label = AddressOfResidenceReportText.CityAndStreet(row);
                    if (string.IsNullOrWhiteSpace(label))
                        label = row.DisplayAddress;
                    if (string.IsNullOrWhiteSpace(label))
                        label = "—";
                    return new ApplicationWorkspaceLookupOption
                    {
                        Id = row.ID,
                        DisplayName = label,
                        SearchText = BuildDiacriticSearchHaystack(label),
                    };
                });

            Guid? preferId = application?.Address1?.ID;
            return DeduplicateAddressOptions(mapped, preferId);
        }

        private static IReadOnlyList<ApplicationWorkspaceLookupOption> LoadTargetApplicationProfileInstances(
            IObjectSpace objectSpace)
        {
            return objectSpace.GetObjectsQuery<ApplicationProfileInstance>()
                .Include(i => i.ApplicationProfile)
                .Include(i => i.People)
                .Where(i => i.ApplicationProfile == null
                    || !i.ApplicationProfile.RequireTargetApplicationProfileInstance)
                .OrderByDescending(i => i.ApplicationDate)
                .Take(500)
                .ToList()
                .Select(ToTargetApplicationLookupOption)
                .Where(o => !string.IsNullOrWhiteSpace(o.DisplayName))
                .ToList();
        }

        internal static ApplicationWorkspaceLookupOption ToTargetApplicationLookupOption(
            ApplicationProfileInstance instance)
        {
            var display = FormatTargetInstanceLabel(instance);
            var peopleNames = (instance.People ?? Enumerable.Empty<Person>())
                .Where(p => p != null && !string.IsNullOrWhiteSpace(p.FullName))
                .Select(p => p.FullName!.Trim())
                .Distinct(StringComparer.CurrentCultureIgnoreCase)
                .OrderBy(n => n, StringComparer.CurrentCultureIgnoreCase)
                .ToList();
            var detail = peopleNames.Count == 0
                ? string.Empty
                : string.Join(", ", peopleNames);
            var number = !string.IsNullOrWhiteSpace(instance.FullApplicationNumber)
                ? instance.FullApplicationNumber.Trim()
                : instance.ApplicationNumber?.Trim() ?? string.Empty;
            var date = instance.ApplicationDate == default
                ? string.Empty
                : instance.ApplicationDate.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture);
            var search = string.Join(
                ' ',
                new[] { number, date, display, detail }.Where(s => !string.IsNullOrWhiteSpace(s)));

            return new ApplicationWorkspaceLookupOption
            {
                Id = instance.ID,
                DisplayName = display,
                Detail = detail,
                SearchText = search,
            };
        }

        private static IReadOnlyList<ApplicationWorkspaceLookupOption> ToLookupOptions(
            IReadOnlyList<ApplicationProfileWizardLookupItem> items) =>
            items.Select(item => new ApplicationWorkspaceLookupOption
            {
                Id = item.Id,
                DisplayName = item.DisplayName,
            }).ToList();

        private static IReadOnlyList<ApplicationWorkspaceLookupOption> LoadResidenceTypes() =>
            Enum.GetValues(typeof(ResidenceType))
                .Cast<ResidenceType>()
                .Select(t => new ApplicationWorkspaceLookupOption
                {
                    Id = ResidenceTypeOptionId(t),
                    DisplayName = ResidenceTypeLabel(t),
                })
                .ToList();

        private static IReadOnlyList<ApplicationWorkspaceLookupOption> LoadAlternativeAddresses(IObjectSpace objectSpace) =>
            objectSpace.GetObjectsQuery<AlternativeAddressesForInvitation>()
                .ToList()
                .Where(item => !string.IsNullOrWhiteSpace(item.AddressLine))
                .OrderBy(item => item.AddressLine, StringComparer.CurrentCultureIgnoreCase)
                .Select(item => new ApplicationWorkspaceLookupOption
                {
                    Id = item.ID,
                    DisplayName = item.AddressLine.Trim(),
                })
                .ToList();

        private static IReadOnlyList<ApplicationWorkspaceLookupOption> LoadItems<T>(IObjectSpace objectSpace)
            where T : LookupBase
        {
            return objectSpace.GetObjects(typeof(T))
                .Cast<T>()
                .Select(item => new ApplicationWorkspaceLookupOption
                {
                    Id = item.ID,
                    DisplayName = LookupLabel(item),
                })
                .Where(item => !string.IsNullOrWhiteSpace(item.DisplayName))
                .OrderBy(item => item.DisplayName, StringComparer.CurrentCultureIgnoreCase)
                .ToList();
        }

        /// <summary>Submit-to-organization: ApprovingMinistry and MigrationService cards.</summary>
        private static IReadOnlyList<ApplicationWorkspaceLookupOption> LoadSubmitToOrganizationOptions(
            IObjectSpace objectSpace) =>
            ApplicationProfileSubmitToOrganizationHelper.ListLookupOptions(objectSpace);

        private static IReadOnlyList<SiteCatalogOption> LoadLodgings(IObjectSpace objectSpace) =>
            LoadSites(
                QueryWithCity<Lodging>(objectSpace),
                item => item.FullAddress,
                item => item.City,
                "lodging.json",
                "FullAddress");

        private static IReadOnlyList<SiteCatalogOption> LoadHotels(IObjectSpace objectSpace) =>
            LoadSites(
                QueryWithCity<Hotel>(objectSpace),
                item => item.Name,
                item => item.City,
                "hotel.json",
                "Name");

        private static IReadOnlyList<SiteCatalogOption> LoadHospitals(IObjectSpace objectSpace) =>
            LoadSites(
                QueryWithCity<Hospital>(objectSpace),
                item => item.Name,
                item => item.City,
                "hospital.json",
                "Name");

        private static IReadOnlyList<SiteCatalogOption> LoadOtherSites(IObjectSpace objectSpace) =>
            LoadSites(
                QueryWithCity<OtherSite>(objectSpace),
                item => item.FullAddress,
                item => item.City,
                "other-site.json",
                "FullAddress");

        private static List<T> QueryWithCity<T>(IObjectSpace objectSpace)
            where T : class
        {
            if (objectSpace is EFCoreObjectSpace { DbContext: { } dbContext })
                return dbContext.Set<T>().Include("City").ToList();

            return objectSpace.GetObjects(typeof(T)).Cast<T>().ToList();
        }

        private static IReadOnlyList<SiteCatalogOption> LoadSites<T>(
            IEnumerable<T> items,
            Func<T, string?> title,
            Func<T, City?> city,
            string catalogFile,
            string catalogTitleKey)
            where T : BaseObject
        {
            var cityByTitle = LoadCatalogCityByTitle(catalogFile, catalogTitleKey);
            return items
                .Select(item =>
                {
                    var display = title(item)?.Trim() ?? string.Empty;
                    var cityName = city(item)?.NameTm
                        ?? (cityByTitle.TryGetValue(
                            LookupCatalogMatchHelper.NormalizeKey(display),
                            out var catalogCity)
                            ? catalogCity
                            : null);
                    return new SiteCatalogOption(
                        item.ID,
                        display,
                        city(item)?.ID,
                        cityName);
                })
                .Where(item => !string.IsNullOrWhiteSpace(item.DisplayName))
                .ToList();
        }

        private static IReadOnlyDictionary<string, string> LoadCatalogCityByTitle(
            string catalogFile,
            string titleKey)
        {
            var map = new Dictionary<string, string>(StringComparer.Ordinal);
            var file = LookupCatalogResourceLoader.LoadCatalogFile(catalogFile);
            if (file?.Rows == null)
                return map;

            foreach (var row in file.Rows)
            {
                if (!TryReadCatalogString(row, titleKey, out var siteTitle)
                    && !(titleKey == "FullAddress" && TryReadCatalogString(row, "Name", out siteTitle)))
                    continue;
                if (!TryReadCatalogString(row, "City", out var cityName))
                    continue;

                var key = LookupCatalogMatchHelper.NormalizeKey(siteTitle);
                if (key.Length == 0)
                    continue;

                map[key] = cityName;
            }

            return map;
        }

        private static bool TryReadCatalogString(
            Dictionary<string, System.Text.Json.JsonElement> row,
            string key,
            out string value)
        {
            value = string.Empty;
            if (!row.TryGetValue(key, out var element))
                return false;

            var text = element.ValueKind == System.Text.Json.JsonValueKind.String
                ? element.GetString()
                : element.ToString();
            if (string.IsNullOrWhiteSpace(text))
                return false;

            value = text.Trim();
            return true;
        }

#pragma warning disable CS0618
        private static IReadOnlyList<ApplicationWorkspaceLookupOption> LoadBusinessTripAddresses(IObjectSpace objectSpace)
        {
            return objectSpace.GetObjects(typeof(BusinessTripAddress))
                .Cast<BusinessTripAddress>()
                .Select(item => new ApplicationWorkspaceLookupOption
                {
                    Id = item.ID,
                    DisplayName = FormatBusinessTripAddress(item),
                })
                .Where(item => !string.IsNullOrWhiteSpace(item.DisplayName))
                .OrderBy(item => item.DisplayName, StringComparer.CurrentCultureIgnoreCase)
                .ToList();
        }
#pragma warning restore CS0618
    }
}
