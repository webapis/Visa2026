using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using DevExpress.ExpressApp;
using Visa2026.Module.BusinessObjects;
using Visa2026.Module.Services.ApplicationPersonRoster;

namespace Visa2026.Module.Services.UserReports;

/// <summary>Shared data shaping for Word and Excel user report merge.</summary>
public static class UserReportMergeDataHelper
{
    public static IList<ApplicationRosterMergeLine> GetActiveApplicationItems(ApplicationProfileInstance application) =>
        ApplicationRosterHelper.GetMergeLineItems(application);

    /// <summary>
    /// Loads roster lines for merge from skip-navigation People + ResolvedLinks
    /// into <see cref="ApplicationRosterMergeLine"/> projections.
    /// </summary>
    public static IList<ApplicationRosterMergeLine> GetActiveApplicationItems(IObjectSpace objectSpace, ApplicationProfileInstance application)
    {
        if (objectSpace == null)
            throw new ArgumentNullException(nameof(objectSpace));
        if (application == null)
            throw new ArgumentNullException(nameof(application));

        return ApplicationRosterHelper.GetMergeLineItems(objectSpace, application);
    }

    public static Dictionary<string, object> BuildApplicationHeaderDictionary(ApplicationProfileInstance application)
    {
        var data = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase)
        {
            ["FullApplicationNumber"] = application.FullApplicationNumber ?? string.Empty,
            ["ApplicationDateText"] = application.ApplicationDateText ?? string.Empty,
            ["CompanyName"] = application.Application_Company_Name ?? string.Empty,
            ["Application_Company_RegistrationDateText"] = application.Application_Company_RegistrationDateText ?? string.Empty,
            ["MigrationService_NameTm"] = application.MigrationService_NameTm ?? string.Empty,
            ["TotalPersonCount"] = application.TotalPersonCount,
            ["TotalPersonCountText"] = application.TotalPersonCountText ?? string.Empty,
            ["CancelVisaCount"] = application.CancelVisaCount,
            ["CancelVisaCountText"] = application.CancelVisaCountText ?? string.Empty,
            ["CancelWPCount"] = application.CancelWPCount,
            ["CancelWPCountText"] = application.CancelWPCountText ?? string.Empty,
            ["CancelInvCount"] = application.CancelInvCount,
            ["CancelInvCountText"] = application.CancelInvCountText ?? string.Empty,
            ["Urgency_NameTm"] = application.Urgency_NameTm ?? string.Empty,
            ["VisaPeriod_NameTm"] = application.VisaPeriod_NameTm ?? string.Empty,
            ["VisaCategory_NameTm"] = application.VisaCategory_NameTm ?? string.Empty,
            ["FamilyMember_Relationship_NameTm"] = application.FamilyMember_Relationship_NameTm ?? string.Empty,
            ["SponsoringEmployee_FullName"] = application.SponsoringEmployee_FullName ?? string.Empty,
            ["SponsoringEmployee_PositionTm"] = application.SponsoringEmployee_PositionTm ?? string.Empty,
            ["FamilyMember_SponsorPhraseTm"] = application.FamilyMember_SponsorPhraseTm ?? string.Empty,
            // Sanaw footer (ACPOS / ACFNM) sits below {{#ds.rows}}. Excel merge fills those
            // cells from this dictionary, not from Placeholders / row copy.
            ["Application_CompanyHead_PositionTm"] = application.Application_CompanyHead_PositionTm ?? string.Empty,
            ["Application_CompanyHead_FullName"] = application.Application_CompanyHead_FullName ?? string.Empty,
            ["CompanyHead_FullName"] = application.CompanyHead_FullName ?? string.Empty,
            ["CompanyHead_PositionTm"] = application.CompanyHead_PositionTm ?? string.Empty,
            ["Invitation_Number"] = application.Invitation_Number ?? string.Empty,
            ["Invitation_StartDateText"] = application.Invitation_StartDateText ?? string.Empty,
            ["Invitation_ExpirationDateText"] = application.Invitation_ExpirationDateText ?? string.Empty,
            ["BusinessTripStartDateText"] = application.BusinessTripStartDateText ?? string.Empty,
            ["BusinessTripEndDateText"] = application.BusinessTripEndDateText ?? string.Empty,
            ["BusinessTripDurationDays"] = application.BusinessTripDurationDays ?? 0,
            ["BusinessTripDurationDaysText"] = application.BusinessTripDurationDaysText ?? string.Empty,
            ["FromRegionName_Genitive"] = application.FromRegionName_Genitive ?? string.Empty,
            ["FromCityName_Ablative"] = application.FromCityName_Ablative ?? string.Empty,
            ["ToRegionName_Genitive"] = application.ToRegionName_Genitive ?? string.Empty,
            ["ToCityName_Dative"] = application.ToCityName_Dative ?? string.Empty,
            ["Purpose"] = application.Purpose ?? string.Empty,
            ["InvitationAddress_FullAddress"] = application.InvitationAddress_FullAddress ?? string.Empty,
        };
        UserReportPlaceholderAliasRegistry.EnrichDictionary(data);
        return data;
    }

    /// <summary>Row keys aligned with <c>Sanaw_ckl.docx</c> / <c>Sanaw_uzt.docx</c> (14-column sanawy).</summary>
    public static Dictionary<string, object> BuildSanawyRowDictionary(ApplicationRosterMergeLine item, int rowNo) =>
        WithAliasKeys(new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase)
        {
            ["RowNo"] = rowNo,
            ["RowNumber"] = rowNo,
            ["Person_LastName"] = item.Person_LastName ?? string.Empty,
            ["Person_FirstName"] = item.Person_FirstName ?? string.Empty,
            ["Person_MiddleName"] = item.Person_MiddleName ?? string.Empty,
            ["Person_DateOfBirthText"] = item.Person_DateOfBirthText ?? string.Empty,
            ["Person_CountryOfBirthTm"] = item.Person_CountryOfBirthTm ?? string.Empty,
            ["Person_BirthPlace"] = item.Person_BirthPlace ?? string.Empty,
            ["Person_GenderTm"] = item.Person_GenderTm ?? string.Empty,
            ["Person_MaritalStatusTm"] = item.Person_MaritalStatusTm ?? string.Empty,
            ["Person_NationalityCode"] = item.Person_NationalityCode ?? string.Empty,
            ["Person_NationalityTm"] = item.Person_NationalityTm ?? string.Empty,
            ["Passport_Number"] = item.Passport_Number ?? string.Empty,
            ["Passport_TypeTm"] = item.Passport_TypeTm ?? string.Empty,
            ["Passport_Authority"] = item.Passport_Authority ?? string.Empty,
            ["Passport_CountryCode"] = item.Passport_CountryCode ?? string.Empty,
            ["Passport_CountryTm"] = item.Passport_CountryTm ?? string.Empty,
            ["Passport_IssueDateText"] = item.Passport_IssueDateText ?? string.Empty,
            ["Passport_ExpirationDateText"] = item.Passport_ExpirationDateText ?? string.Empty,
            ["PreviousPassport_Number"] = item.PreviousPassport_Number ?? string.Empty,
            ["PreviousPassport_TypeTm"] = item.PreviousPassport_TypeTm ?? string.Empty,
            ["PreviousPassport_Authority"] = item.PreviousPassport_Authority ?? string.Empty,
            ["PreviousPassport_CountryCode"] = item.PreviousPassport_CountryCode ?? string.Empty,
            ["PreviousPassport_CountryTm"] = item.PreviousPassport_CountryTm ?? string.Empty,
            ["PreviousPassport_IssueDateText"] = item.PreviousPassport_IssueDateText ?? string.Empty,
            ["PreviousPassport_ExpirationDateText"] = item.PreviousPassport_ExpirationDateText ?? string.Empty,
            ["Education_LevelTm"] = item.Education_LevelTm ?? string.Empty,
            ["Education_InstitutionName"] = item.Education_InstitutionName ?? string.Empty,
            ["Education_CountryCode"] = item.Education_CountryCode ?? string.Empty,
            ["Education_GraduationYear"] = item.Education_GraduationYear ?? string.Empty,
            ["Education_SpecialtyTm"] = item.Education_SpecialtyTm ?? string.Empty,
            ["Education_LevelAndInstitutionTm"] = item.Education_LevelAndInstitutionTm ?? string.Empty,
            ["FM_EducationLevelAndInstitutionTm"] = item.FM_EducationLevelAndInstitutionTm ?? string.Empty,
            ["FM_SpecialtyTm"] = item.FM_SpecialtyTm ?? string.Empty,
            ["FM_WezipesiTm"] = item.FM_WezipesiTm ?? string.Empty,
            ["Position_PositionTm"] = item.Position_PositionTm ?? string.Empty,
            ["Application_VisaPeriod_NameTm"] = item.Application_VisaPeriod_NameTm ?? string.Empty,
            ["Application_VisaCategory_NameTm"] = item.Application_VisaCategory_NameTm ?? string.Empty,
            ["Address_FullAddress"] = item.Address_FullAddress ?? string.Empty,
            ["InvitationAddress_FullAddress"] = item.InvitationAddress_FullAddress ?? string.Empty,
            ["BusinessTripAddress_FullAddress"] = item.BusinessTripAddress_FullAddress ?? string.Empty,
            ["Visa_NumberAndType"] = item.Visa_NumberAndType ?? string.Empty,
            ["Visa_Number"] = item.Visa_Number ?? string.Empty,
            ["Visa_IssueDateText"] = item.Visa_IssueDateText ?? string.Empty,
            ["Visa_StartDateText"] = item.Visa_StartDateText ?? string.Empty,
            ["Visa_ExpirationDateText"] = item.Visa_ExpirationDateText ?? string.Empty,
            ["Visa_CategoryTm"] = item.Visa_CategoryTm ?? string.Empty,
            ["Visa_TypeTm"] = item.Visa_TypeTm ?? string.Empty,
            ["Person_ForeignAddress"] = item.Person_ForeignAddress ?? string.Empty,
            ["Person_ForeignAddressCountryCode"] = item.Person_ForeignAddressCountryCode ?? string.Empty,
            ["Person_PreviousWorkplacesInTurkmenistan"] = item.Person_PreviousWorkplacesInTurkmenistan ?? string.Empty,
            ["Person_VisaApplicationFamilyMembersText"] = item.Person_VisaApplicationFamilyMembersText ?? string.Empty,
            ["Application_BorderZoneLocation_NameTm"] = item.Application_BorderZoneLocation_NameTm ?? string.Empty,
            ["Application_WorkPermitLocation_NameTm"] = item.Application_WorkPermitLocation_NameTm ?? string.Empty,
            ["RequestedWorkPermitLocation"] = item.RequestedWorkPermitLocation ?? string.Empty,
            ["WorkPermit_Number"] = item.WorkPermit_Number ?? string.Empty,
            ["WorkPermit_ASNumber"] = item.WorkPermit_ASNumber ?? string.Empty,
            ["WorkPermit_StartDateText"] = item.WorkPermit_StartDateText ?? string.Empty,
            ["WorkPermit_ExpirationDateText"] = item.WorkPermit_ExpirationDateText ?? string.Empty,
            ["WorkPermit_WorkPermittedLocations"] = item.WorkPermit_WorkPermittedLocations ?? string.Empty,
            ["Item_BorderZoneLocation_NameTm"] = item.Item_BorderZoneLocation_NameTm ?? string.Empty,
            ["BorderZoneLocation_NameTm"] = item.BorderZoneLocation_NameTm ?? string.Empty,
        });

    public static List<Dictionary<string, object>> BuildSanawyStyleRows(
        ApplicationProfileInstance application,
        IList<ApplicationRosterMergeLine>? applicationItems = null)
    {
        var items = applicationItems != null && applicationItems.Count > 0
            ? applicationItems.Where(i => i != null).ToList()
            : GetActiveApplicationItems(application);
        var rows = new List<Dictionary<string, object>>(items.Count);
        for (int i = 0; i < items.Count; i++)
            rows.Add(BuildSanawyRowDictionary(items[i], i + 1));
        return rows;
    }

    /// <summary>True when template row tokens match <c>Forma_16.docx</c> / registration certificate.</summary>
    public static bool TemplateUsesRegistrationForm16RowPlaceholders(
        UserReportTemplate? template,
        IEnumerable<UserReportPlaceholder>? placeholders) =>
        IsForma16UserReportTemplate(template)
        || (placeholders != null && placeholders.Any(p =>
            p.IsValid
            && RowTokenReferences(p.PlaceholderKey, "Registration_GelmeginMaksadyTm")))
        || (placeholders != null
            && placeholders.Any(p => p.IsValid && RowTokenReferences(p.PlaceholderKey, "Visa_IssueDateText"))
            && placeholders.Any(p => p.IsValid && RowTokenReferences(p.PlaceholderKey, "Person_FullName")));

    public static bool IsForma16UserReportTemplate(UserReportTemplate? template) =>
        template != null
        && (string.Equals(template.TemplateName, "Forma 16", StringComparison.OrdinalIgnoreCase)
            || (template.TemplateFile?.FileName?.Contains("Forma_16", StringComparison.OrdinalIgnoreCase) ?? false));

    public static bool IsSahsyKagyzUserReportTemplate(UserReportTemplate? template) =>
        template != null
        && (LooksLikeSahsyKagyzName(template.TemplateName)
            || LooksLikeSahsyKagyzName(template.TemplateFile?.FileName));

    /// <summary>
    /// Seed <c>Sahsy kagyz</c> / <c>sahsy_kagyz.docx</c> and officer copies such as
    /// <c>SAHSY KAGYZ_117</c>.
    /// </summary>
    public static bool LooksLikeSahsyKagyzName(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return false;

        var folded = name.Replace('_', ' ').Replace('-', ' ');
        return folded.Contains("sahsy", StringComparison.OrdinalIgnoreCase)
            && folded.Contains("kagyz", StringComparison.OrdinalIgnoreCase);
    }

    public static bool TemplateUsesSahsyKagyzRowPlaceholders(
        UserReportTemplate? template,
        IEnumerable<UserReportPlaceholder>? placeholders) =>
        IsSahsyKagyzUserReportTemplate(template)
        || (placeholders != null && placeholders.Any(p =>
            p.IsValid
            && (RowTokenReferences(p.PlaceholderKey, "SahsyKagyz_FamilyStatusText")
                || RowTokenReferences(p.PlaceholderKey, "Person_VisaApplicationFamilyMembersText")
                || RowTokenReferences(p.PlaceholderKey, "Education_CountryCode"))));

    public static bool IsWizaYatyrylmakSanawUserReportTemplate(UserReportTemplate? template) =>
        template != null
        && (string.Equals(template.TemplateName, "Wiza ýatyrmak sanaw", StringComparison.OrdinalIgnoreCase)
            || (template.TemplateFile?.FileName?.Contains("wiza_yatyrylmak_sanaw", StringComparison.OrdinalIgnoreCase) ?? false));

    public static bool TemplateUsesWizaYatyrylmakSanawRowPlaceholders(
        UserReportTemplate? template,
        IEnumerable<UserReportPlaceholder>? placeholders) =>
        IsWizaYatyrylmakSanawUserReportTemplate(template)
        || (placeholders != null && placeholders.Any(p =>
            p.IsValid
            && (RowTokenReferences(p.PlaceholderKey, "CancelVisa_NumberBlock")
                || RowTokenReferences(p.PlaceholderKey, "CancelWorkPermit_NumberBlock")
                || RowTokenReferences(p.PlaceholderKey, "CancelInvitation_NumberBlock")
                || RowTokenReferences(p.PlaceholderKey, "CancelWorkPermit_PeriodBlock")
                || RowTokenReferences(p.PlaceholderKey, "CVNB")
                || RowTokenReferences(p.PlaceholderKey, "CWPB")
                || (p.PlaceholderKey.StartsWith(".", StringComparison.Ordinal)
                    && (p.PlaceholderKey.Contains("CancelVisa_NumberBlock", StringComparison.OrdinalIgnoreCase)
                        || p.PlaceholderKey.Contains("CancelWorkPermit_NumberBlock", StringComparison.OrdinalIgnoreCase)
                        || p.PlaceholderKey.Contains("CancelInvitation_NumberBlock", StringComparison.OrdinalIgnoreCase)
                        || p.PlaceholderKey.Contains("CancelWorkPermit_PeriodBlock", StringComparison.OrdinalIgnoreCase)
                        || p.PlaceholderKey.Contains("CVNB", StringComparison.OrdinalIgnoreCase)
                        || p.PlaceholderKey.Contains("CWPB", StringComparison.OrdinalIgnoreCase))))));

    private static bool RowTokenReferences(string placeholderKey, string propertyName) =>
        !string.IsNullOrEmpty(placeholderKey)
        && (placeholderKey.Contains($"rows.{propertyName}", StringComparison.OrdinalIgnoreCase)
            || (placeholderKey.StartsWith(".", StringComparison.Ordinal)
                && placeholderKey.Contains(propertyName, StringComparison.OrdinalIgnoreCase)));

    public static List<Dictionary<string, object>> BuildRegistrationForm16StyleRows(
        ApplicationProfileInstance application,
        IList<ApplicationRosterMergeLine>? applicationItems = null)
    {
        var items = applicationItems != null && applicationItems.Count > 0
            ? applicationItems.Where(i => i != null).ToList()
            : GetActiveApplicationItems(application);
        var rows = new List<Dictionary<string, object>>(items.Count);
        for (int i = 0; i < items.Count; i++)
            rows.Add(BuildRegistrationForm16RowDictionary(items[i], i + 1));
        return rows;
    }

    public static List<Dictionary<string, object>> BuildSahsyKagyzStyleRows(
        ApplicationProfileInstance application,
        IList<ApplicationRosterMergeLine>? applicationItems = null)
    {
        var items = applicationItems != null && applicationItems.Count > 0
            ? applicationItems.Where(i => i != null).ToList()
            : GetActiveApplicationItems(application);
        var rows = new List<Dictionary<string, object>>(items.Count);
        for (int i = 0; i < items.Count; i++)
            rows.Add(BuildSahsyKagyzRowDictionary(items[i], i + 1));
        return rows;
    }

    public static List<Dictionary<string, object>> BuildWizaYatyrylmakSanawStyleRows(
        ApplicationProfileInstance application,
        IList<ApplicationRosterMergeLine>? applicationItems = null)
    {
        var items = applicationItems != null && applicationItems.Count > 0
            ? applicationItems.Where(i => i != null).ToList()
            : GetActiveApplicationItems(application);
        var rows = new List<Dictionary<string, object>>(items.Count);
        for (int i = 0; i < items.Count; i++)
            rows.Add(BuildWizaYatyrylmakSanawRowDictionary(items[i], i + 1));
        return rows;
    }

    /// <summary>Row keys for <c>Excel/wiza_yatyrylmak_sanaw.xlsx</c> (and Word if used): App_Cancel_Visa list; stacked CurrentVisa + NextVisa per row.</summary>
    public static Dictionary<string, object> BuildWizaYatyrylmakSanawExcelRowDictionary(ApplicationRosterMergeLine item, int rowNumber)
    {
        var row = new Dictionary<string, object>(BuildWizaYatyrylmakSanawRowDictionary(item, rowNumber), StringComparer.OrdinalIgnoreCase)
        {
            ["RowNumber"] = rowNumber,
        };
        return WithAliasKeys(row);
    }

    /// <summary>Row keys for <c>wiza_yatyrylmak_sanaw</c> merge (Word <c>{{ds.rows.*}}</c> or Excel <c>{{.*}}</c>).</summary>
    public static Dictionary<string, object> BuildWizaYatyrylmakSanawRowDictionary(ApplicationRosterMergeLine item, int rowNo) =>
        WithAliasKeys(new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase)
        {
            ["RowNo"] = rowNo,
            ["RowNumber"] = rowNo,
            ["Person_LastName"] = item.Person_LastName ?? string.Empty,
            ["Person_FirstName"] = item.Person_FirstName ?? string.Empty,
            ["Person_DateOfBirthText"] = item.Person_DateOfBirthText ?? string.Empty,
            ["Person_BirthPlace"] = item.Person_BirthPlace ?? string.Empty,
            ["Person_CountryOfBirthTm"] = item.Person_CountryOfBirthTm ?? string.Empty,
            ["Person_GenderTm"] = item.Person_GenderTm ?? string.Empty,
            ["Person_NationalityCode"] = item.Person_NationalityCode ?? string.Empty,
            ["Passport_Number"] = item.Passport_Number ?? string.Empty,
            ["Passport_TypeTm"] = item.Passport_TypeTm ?? string.Empty,
            ["Passport_Authority"] = item.Passport_Authority ?? string.Empty,
            ["Passport_CountryCode"] = item.Passport_CountryCode ?? string.Empty,
            ["Passport_CountryTm"] = item.Passport_CountryTm ?? string.Empty,
            ["Passport_ExpirationDateText"] = item.Passport_ExpirationDateText ?? string.Empty,
            ["Registration_GelmeginMaksadyTm"] = item.Registration_GelmeginMaksadyTm ?? string.Empty,
            ["Education_LevelAndInstitutionTm"] = item.Education_LevelAndInstitutionTm ?? string.Empty,
            ["CancelVisa_NumberBlock"] = item.CancelVisa_NumberBlock ?? string.Empty,
            ["CancelVisa_StartDateBlock"] = item.CancelVisa_StartDateBlock ?? string.Empty,
            ["CancelVisa_ExpirationDateBlock"] = item.CancelVisa_ExpirationDateBlock ?? string.Empty,
            ["CancelWorkPermit_NumberBlock"] = item.CancelWorkPermit_NumberBlock ?? string.Empty,
            ["CancelWorkPermit_ASNumberBlock"] = item.CancelWorkPermit_ASNumberBlock ?? string.Empty,
            ["CancelWorkPermit_StartDateBlock"] = item.CancelWorkPermit_StartDateBlock ?? string.Empty,
            ["CancelWorkPermit_ExpirationDateBlock"] = item.CancelWorkPermit_ExpirationDateBlock ?? string.Empty,
            ["CancelWorkPermit_PeriodBlock"] = item.CancelWorkPermit_PeriodBlock ?? string.Empty,
            ["CancelWorkPermit_LocationsBlock"] = item.CancelWorkPermit_LocationsBlock ?? string.Empty,
            ["CancelInvitation_NumberBlock"] = item.CancelInvitation_NumberBlock ?? string.Empty,
            ["CancelInvitation_IssuedDateBlock"] = item.CancelInvitation_IssuedDateBlock ?? string.Empty,
            ["CancelInvitation_ExpirationDateBlock"] = item.CancelInvitation_ExpirationDateBlock ?? string.Empty,
        });

    /// <summary>Row keys for <c>sahsy_kagyz.docx</c> (ŞAHSY KAGYZY, ItemRows + photo).</summary>
    public static Dictionary<string, object> BuildSahsyKagyzRowDictionary(ApplicationRosterMergeLine item, int rowNumber) =>
        WithAliasKeys(new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase)
        {
            ["RowNumber"] = rowNumber,
            ["Person_FullName"] = item.Person_FullName ?? string.Empty,
            ["Person_DateOfBirthText"] = item.Person_DateOfBirthText ?? string.Empty,
            ["Person_CountryOfBirthCode"] = item.Person_CountryOfBirthCode ?? string.Empty,
            ["Person_BirthPlace"] = item.Person_BirthPlace ?? string.Empty,
            ["Person_NationalityCode"] = item.Person_NationalityCode ?? string.Empty,
            ["Passport_Number"] = item.Passport_Number ?? string.Empty,
            ["Passport_TypeTm"] = item.Passport_TypeTm ?? string.Empty,
            ["Passport_Authority"] = item.Passport_Authority ?? string.Empty,
            ["Passport_CountryCode"] = item.Passport_CountryCode ?? string.Empty,
            ["Passport_CountryTm"] = item.Passport_CountryTm ?? string.Empty,
            ["Passport_IssueDateText"] = item.Passport_IssueDateText ?? string.Empty,
            ["Passport_ExpirationDateText"] = item.Passport_ExpirationDateText ?? string.Empty,
            ["Passport_PersonalNumber"] = item.Passport_PersonalNumber ?? string.Empty,
            ["Education_LevelTm"] = item.Education_LevelTm ?? string.Empty,
            ["Education_CountryCode"] = item.Education_CountryCode ?? string.Empty,
            ["Education_InstitutionName"] = item.Education_InstitutionName ?? string.Empty,
            ["Education_GraduationYear"] = item.Education_GraduationYear ?? string.Empty,
            ["Education_SpecialtyTm"] = item.Education_SpecialtyTm ?? string.Empty,
            ["Position_PositionTm"] = item.Position_PositionTm ?? string.Empty,
            ["Person_PreviousWorkplacesInTurkmenistan"] = item.Person_PreviousWorkplacesInTurkmenistan ?? string.Empty,
            ["Person_VisaApplicationFamilyMembersText"] = item.Person_VisaApplicationFamilyMembersText ?? string.Empty,
            ["SahsyKagyz_FamilyStatusText"] = item.SahsyKagyz_FamilyStatusText ?? string.Empty,
            ["Person_ForeignAddressWithCountry"] = item.Person_ForeignAddressWithCountry ?? string.Empty,
            ["Application_SponsorName"] = item.Application_SponsorName ?? string.Empty,
            ["Application_CompanyHead_PositionTm"] = item.Application_CompanyHead_PositionTm ?? string.Empty,
            ["Application_CompanyHead_FullName"] = item.Application_CompanyHead_FullName ?? string.Empty,
            ["Person_Photo"] = item.Person_Photo ?? Array.Empty<byte>(),
        });

    /// <summary>Row keys for <c>Forma_16.docx</c> (registration certificate, ItemRows).</summary>
    public static Dictionary<string, object> BuildRegistrationForm16RowDictionary(ApplicationRosterMergeLine item, int rowNumber) =>
        WithAliasKeys(new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase)
        {
            ["RowNumber"] = rowNumber,
            ["Person_FullName"] = item.Person_FullName ?? string.Empty,
            ["Person_NationalityCode"] = item.Person_NationalityCode ?? string.Empty,
            ["Person_DateOfBirthText"] = item.Person_DateOfBirthText ?? string.Empty,
            ["Passport_Number"] = item.Passport_Number ?? string.Empty,
            ["Passport_TypeTm"] = item.Passport_TypeTm ?? string.Empty,
            ["Passport_Authority"] = item.Passport_Authority ?? string.Empty,
            ["Passport_CountryCode"] = item.Passport_CountryCode ?? string.Empty,
            ["Passport_CountryTm"] = item.Passport_CountryTm ?? string.Empty,
            ["Passport_ExpirationDateText"] = item.Passport_ExpirationDateText ?? string.Empty,
            ["Passport_IssueDateText"] = item.Passport_IssueDateText ?? string.Empty,
            ["Person_CountryOfBirthCode"] = item.Person_CountryOfBirthCode ?? string.Empty,
            ["Person_CountryOfBirthTm"] = item.Person_CountryOfBirthTm ?? string.Empty,
            ["Person_BirthPlace"] = item.Person_BirthPlace ?? string.Empty,
            ["Person_GenderTm"] = item.Person_GenderTm ?? string.Empty,
            ["Person_MiddleName"] = item.Person_MiddleName ?? string.Empty,
            ["Person_MaritalStatusTm"] = item.Person_MaritalStatusTm ?? string.Empty,
            ["Person_NationalityTm"] = item.Person_NationalityTm ?? string.Empty,
            ["Person_ForeignAddressCountryCode"] = item.Person_ForeignAddressCountryCode ?? string.Empty,
            ["Person_ForeignAddress"] = item.Person_ForeignAddress ?? string.Empty,
            ["Travel_PurposeOfTravelTm"] = item.Travel_PurposeOfTravelTm ?? string.Empty,
            ["Registration_GelmeginMaksadyTm"] = item.Registration_GelmeginMaksadyTm ?? string.Empty,
            ["Person_IsEmployee"] = item.Person_IsEmployee,
            ["Person_RelationshipTm"] = item.Person_RelationshipTm ?? string.Empty,
            ["Person_SponsoringEmployeeFullName"] = item.Person_SponsoringEmployeeFullName ?? string.Empty,
            ["Person_SponsoringEmployeePositionTm"] = item.Person_SponsoringEmployeePositionTm ?? string.Empty,
            ["Address_FullAddress"] = item.Address_FullAddress ?? string.Empty,
            ["InvitationAddress_FullAddress"] = item.InvitationAddress_FullAddress ?? string.Empty,
            ["Visa_CategoryTm"] = item.Visa_CategoryTm ?? string.Empty,
            ["Visa_TypeTm"] = item.Visa_TypeTm ?? string.Empty,
            ["Visa_Number"] = item.Visa_Number ?? string.Empty,
            ["Visa_IssuedPlaceTm"] = item.Visa_IssuedPlaceTm ?? string.Empty,
            ["Visa_IssueDateText"] = item.Visa_IssueDateText ?? string.Empty,
            ["Visa_StartDateText"] = item.Visa_StartDateText ?? string.Empty,
            ["Visa_ExpirationDateText"] = item.Visa_ExpirationDateText ?? string.Empty,
            ["Travel_DateText"] = item.Travel_DateText ?? string.Empty,
            ["Travel_CheckPointTm"] = item.Travel_CheckPointTm ?? string.Empty,
            ["TravelHistory_Kind"] = item.TravelHistory_Kind ?? string.Empty,
            ["TravelHistory_DateText"] = item.TravelHistory_DateText ?? string.Empty,
            ["TravelHistory_CheckPointTm"] = item.TravelHistory_CheckPointTm ?? string.Empty,
            ["TravelHistory_PlaceTm"] = item.TravelHistory_PlaceTm ?? string.Empty,
            ["TravelHistory_TravelType"] = item.TravelHistory_TravelType ?? string.Empty,
            ["TravelHistory_CountryTm"] = item.TravelHistory_CountryTm ?? string.Empty,
            ["TravelHistory_RegionTm"] = item.TravelHistory_RegionTm ?? string.Empty,
            ["TravelHistory_CityTm"] = item.TravelHistory_CityTm ?? string.Empty,
            ["TravelHistory_Notes"] = item.TravelHistory_Notes ?? string.Empty,
            ["Application_SponsorName"] = item.Application_SponsorName ?? string.Empty,
            ["Application_CompanyAddress"] = item.Application_CompanyAddress ?? string.Empty,
            ["Application_MigrationServiceCode"] = item.Application_MigrationServiceCode ?? string.Empty,
            ["Application_RegistrationDateText"] = item.Application_RegistrationDateText ?? string.Empty,
            ["Application_DateText"] = item.Application_DateText ?? string.Empty,
            ["Application_FullNumber"] = item.Application_FullNumber ?? string.Empty,
            ["Person_Photo"] = item.Person_Photo ?? Array.Empty<byte>(),
        });

    /// <summary>True when template row tokens use sanawy / ministry list shape (<c>Person_LastName</c>, <c>RowNo</c>).</summary>
    public static bool TemplateUsesPersonListRowPlaceholders(IEnumerable<UserReportPlaceholder>? placeholders) =>
        placeholders != null
        && placeholders.Any(p =>
            p.IsValid
            && p.PlaceholderKey.Contains("rows.", StringComparison.OrdinalIgnoreCase)
            && (p.PlaceholderKey.Contains("Person_LastName", StringComparison.OrdinalIgnoreCase)
                || p.PlaceholderKey.Contains("RowNo", StringComparison.OrdinalIgnoreCase)));

    /// <summary>Word sanawy list seeds (<c>Sanaw_uzt.docx</c>, <c>Sanaw_ckl.docx</c>).</summary>
    public static bool IsSanawUserReportTemplate(UserReportTemplate? template)
    {
        if (template == null)
            return false;

        if (!string.IsNullOrWhiteSpace(template.TemplateName)
            && template.TemplateName.Contains("Sanaw", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        var fileName = template.TemplateFile?.FileName;
        if (string.IsNullOrEmpty(fileName)
            || fileName.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        return fileName.Contains("Sanaw", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Ministry sanawy Word lists (<c>Sanaw_uzt.docx</c>, <c>Sanaw_ckl.docx</c>): one document with all selected
    /// application lines in <c>{{#ds.rows}}</c>, not one file per person (unlike Contract).
    /// </summary>
    public static bool UsesSingleDocumentItemList(UserReportTemplate? template) =>
        template != null
        && template.GetEffectiveOutputFormat() == TemplateOutputFormat.Word
        && ShouldUseSanawyStyleRows(template, template.Placeholders);

    /// <summary>True when Extract stored <c>#ds.rows</c> / <c>#rows</c> so merge can iterate the roster.</summary>
    public static bool TemplateHasRowsLoop(UserReportTemplate? template)
    {
        if (template?.Placeholders == null)
            return false;

        foreach (var placeholder in template.Placeholders)
        {
            var key = placeholder.PlaceholderKey?.Trim() ?? string.Empty;
            if (key.Length == 0)
                continue;

            var name = StripDocxModelPrefix(key.TrimStart('#', '/'));
            if (name.Equals("rows", StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }

    /// <summary>
    /// Official letters (Yuztutma and similar) bind only application header tokens.
    /// Resminamalar must emit one Word file even when selected people make the context
    /// roster-scoped and <see cref="UserReportTemplate.RootBoType"/> is still ApplicationItem.
    /// </summary>
    public static bool IsApplicationHeaderOnlyWordTemplate(UserReportTemplate? template)
    {
        if (template == null || template.GetEffectiveOutputFormat() != TemplateOutputFormat.Word)
            return false;

        var placeholders = template.Placeholders;
        if (placeholders == null || placeholders.Count == 0)
            return false;

        var sawBinding = false;
        foreach (var placeholder in placeholders)
        {
            var key = placeholder.PlaceholderKey?.Trim() ?? string.Empty;
            if (key.Length == 0)
                continue;
            if (key.Contains("IMAGE:", StringComparison.OrdinalIgnoreCase))
                continue;

            sawBinding = true;
            if (placeholder.IsCollection || placeholder.IsRowProperty)
                return false;
            if (key.Contains("{{.", StringComparison.Ordinal)
                || key.StartsWith(".", StringComparison.Ordinal)
                || key.Contains("#ds.rows", StringComparison.OrdinalIgnoreCase)
                || key.Contains("#rows", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
        }

        return sawBinding;
    }

    /// <summary>Row list for a single-line ItemRows template (Contract, Forma 16, sahsy_kagyz, etc.).</summary>
    public static List<Dictionary<string, object>> BuildSingleItemRowsForTemplate(
        ApplicationRosterMergeLine item,
        UserReportTemplate template,
        int rowNo = 1)
    {
        if (ShouldUseSanawyStyleRows(template, template.Placeholders))
            return [BuildSanawyRowDictionary(item, rowNo)];

        if (TemplateUsesRegistrationForm16RowPlaceholders(template, template.Placeholders)
            || IsForma16UserReportTemplate(template))
            return [BuildRegistrationForm16RowDictionary(item, rowNo)];

        if (TemplateUsesSahsyKagyzRowPlaceholders(template, template.Placeholders)
            || IsSahsyKagyzUserReportTemplate(template))
            return [BuildSahsyKagyzRowDictionary(item, rowNo)];

        if (TemplateUsesWizaYatyrylmakSanawRowPlaceholders(template, template.Placeholders)
            || IsWizaYatyrylmakSanawUserReportTemplate(template))
            return [BuildWizaYatyrylmakSanawRowDictionary(item, rowNo)];

        return
        [
            new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase)
            {
                ["Person_FullName"] = item.Person_FullName ?? string.Empty,
                ["Person_DateOfBirthText"] = item.Person_DateOfBirthText ?? string.Empty,
                ["Position_PositionTm"] = item.Position_PositionTm ?? string.Empty,
                ["Passport_Number"] = item.Passport_Number ?? string.Empty,
                ["Passport_TypeTm"] = item.Passport_TypeTm ?? string.Empty,
                ["Passport_Authority"] = item.Passport_Authority ?? string.Empty,
                ["Passport_CountryCode"] = item.Passport_CountryCode ?? string.Empty,
                ["Passport_CountryTm"] = item.Passport_CountryTm ?? string.Empty,
                ["Application_SponsorName"] = item.Application_SponsorName ?? string.Empty,
                ["Application_SponsorSignatory"] = item.Application_SponsorSignatory ?? string.Empty,
                ["Application_CompanyAddress"] = item.Application_CompanyAddress ?? string.Empty,
                ["Application_CompanyRegistryAddressLine"] = item.Application_CompanyRegistryAddressLine ?? string.Empty,
                ["CompanyHead_FullName"] = item.CompanyHead_FullName ?? string.Empty,
                ["CompanyHead_PassportLine"] = item.CompanyHead_PassportLine ?? string.Empty,
                ["CompanyHead_PassportExpirationDateText"] = item.CompanyHead_PassportExpirationDateText ?? string.Empty,
                ["Representative_FullName"] = item.Representative_FullName ?? string.Empty,
                ["Representative_PassportLine"] = item.Representative_PassportLine ?? string.Empty,
                ["Contract_StartDateText"] = item.Contract_StartDateText ?? string.Empty,
                ["Contract_ExpirationDateText"] = item.Contract_ExpirationDateText ?? string.Empty,
                ["Contract_PeriodFallbackText"] = item.Contract_PeriodFallbackText ?? string.Empty,
                ["Contract_SalaryText"] = item.Contract_SalaryText ?? string.Empty,
                ["Salary_CurrencyCode"] = item.Salary_CurrencyCode ?? string.Empty,
            }
        ];
    }

    /// <summary>
    /// True when merge must use <see cref="BuildSanawyStyleRows"/> (not labor-contract rows).
    /// </summary>
    public static bool ShouldUseSanawyStyleRows(
        UserReportTemplate? template,
        IEnumerable<UserReportPlaceholder>? placeholders,
        IEnumerable<string>? scannedTokens = null)
    {
        if (TemplateUsesRegistrationForm16RowPlaceholders(template, placeholders)
            || TemplateUsesSahsyKagyzRowPlaceholders(template, placeholders)
            || TemplateUsesWizaYatyrylmakSanawRowPlaceholders(template, placeholders))
        {
            return false;
        }

        if (IsSanawUserReportTemplate(template)
            || TemplateUsesPersonListRowPlaceholders(placeholders))
        {
            return true;
        }

        return scannedTokens != null && ScannedTokensIndicateSanawyRows(scannedTokens);
    }

    public static bool ScannedTokensIndicateSanawyRows(IEnumerable<string> tokens) =>
        tokens.Any(ScannedTokenIndicatesSanawyRow);

    private static bool ScannedTokenIndicatesSanawyRow(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
            return false;

        var token = raw.TrimStart('#').TrimStart('/').Trim();
        if (token.StartsWith("ds.", StringComparison.OrdinalIgnoreCase) && token.Length > 3)
            token = token.Substring(3);

        return token.Contains("rows.Person_LastName", StringComparison.OrdinalIgnoreCase)
            || token.Contains("rows.RowNo", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>True when template row tokens use <c>{{.Person_LastName}}</c> / list columns (Excel ministry seeds).</summary>
    public static bool TemplateUsesDotRowPlaceholders(IEnumerable<string> placeholders) =>
        placeholders.Any(p =>
            p.StartsWith(".", StringComparison.Ordinal)
            && (p.Contains("Person_LastName", StringComparison.OrdinalIgnoreCase)
                || p.Contains("RowNumber", StringComparison.OrdinalIgnoreCase)));

    /// <summary>
    /// Row keys for Excel list templates (<c>433_gurlusyk_uzt.xlsx</c>, <c>433-ek_uzt.xlsx</c>) and Word sanawy lists.
    /// Supports both <c>{{.Property}}</c> and <c>{{ds.rows.Property}}</c>.
    /// </summary>
    public static Dictionary<string, object> BuildExcelItemListRowDictionary(ApplicationRosterMergeLine item, int rowNumber)
    {
        var row = new Dictionary<string, object>(BuildSanawyRowDictionary(item, rowNumber), StringComparer.OrdinalIgnoreCase)
        {
            ["RowNumber"] = rowNumber,
            ["Education_LevelAndInstitutionTm"] = item.Education_LevelAndInstitutionTm ?? string.Empty,
            ["Visa_DurationFrequencyBlock"] = item.Visa_DurationFrequencyBlock ?? string.Empty,
            ["WorkDuty_Description"] = item.WorkDuty_Description ?? string.Empty,
            ["Application_SponsorName"] = item.Application_SponsorName ?? string.Empty,
            ["Application_DateText"] = item.Application_DateText ?? string.Empty,
            ["Application_FullNumber"] = item.Application_FullNumber ?? string.Empty,
            ["Person_ForeignAddressWithCountry"] = item.Person_ForeignAddressWithCountry ?? string.Empty,
            ["Person_ForeignAddressCountryCode"] = item.Person_ForeignAddressCountryCode ?? string.Empty,
            ["Visa_Number"] = item.Visa_Number ?? string.Empty,
            ["Visa_IssueDateText"] = item.Visa_IssueDateText ?? string.Empty,
            ["Visa_StartDateText"] = item.Visa_StartDateText ?? string.Empty,
            ["Visa_ExpirationDateText"] = item.Visa_ExpirationDateText ?? string.Empty,
            ["Visa_CategoryTm"] = item.Visa_CategoryTm ?? string.Empty,
            ["Visa_TypeTm"] = item.Visa_TypeTm ?? string.Empty,
            ["Registration_GelmeginMaksadyTm"] = item.Registration_GelmeginMaksadyTm ?? string.Empty,
            ["WorkPermit_WorkPermittedLocations"] = item.WorkPermit_WorkPermittedLocations ?? string.Empty,
            ["CancelVisa_NumberBlock"] = item.CancelVisa_NumberBlock ?? string.Empty,
            ["CancelVisa_StartDateBlock"] = item.CancelVisa_StartDateBlock ?? string.Empty,
            ["CancelVisa_ExpirationDateBlock"] = item.CancelVisa_ExpirationDateBlock ?? string.Empty,
            ["CancelWorkPermit_NumberBlock"] = item.CancelWorkPermit_NumberBlock ?? string.Empty,
            ["CancelWorkPermit_ASNumberBlock"] = item.CancelWorkPermit_ASNumberBlock ?? string.Empty,
            ["CancelWorkPermit_StartDateBlock"] = item.CancelWorkPermit_StartDateBlock ?? string.Empty,
            ["CancelWorkPermit_ExpirationDateBlock"] = item.CancelWorkPermit_ExpirationDateBlock ?? string.Empty,
            ["CancelWorkPermit_PeriodBlock"] = item.CancelWorkPermit_PeriodBlock ?? string.Empty,
            ["CancelWorkPermit_LocationsBlock"] = item.CancelWorkPermit_LocationsBlock ?? string.Empty,
            ["CancelInvitation_NumberBlock"] = item.CancelInvitation_NumberBlock ?? string.Empty,
            ["CancelInvitation_IssuedDateBlock"] = item.CancelInvitation_IssuedDateBlock ?? string.Empty,
            ["CancelInvitation_ExpirationDateBlock"] = item.CancelInvitation_ExpirationDateBlock ?? string.Empty,
            ["TravelHistory_Kind"] = item.TravelHistory_Kind ?? string.Empty,
            ["TravelHistory_DateText"] = item.TravelHistory_DateText ?? string.Empty,
            ["TravelHistory_CheckPointTm"] = item.TravelHistory_CheckPointTm ?? string.Empty,
            ["TravelHistory_PlaceTm"] = item.TravelHistory_PlaceTm ?? string.Empty,
            ["TravelHistory_TravelType"] = item.TravelHistory_TravelType ?? string.Empty,
            ["TravelHistory_CountryTm"] = item.TravelHistory_CountryTm ?? string.Empty,
            ["TravelHistory_RegionTm"] = item.TravelHistory_RegionTm ?? string.Empty,
            ["TravelHistory_CityTm"] = item.TravelHistory_CityTm ?? string.Empty,
            ["TravelHistory_Notes"] = item.TravelHistory_Notes ?? string.Empty,
        };

        return WithAliasKeys(row);
    }

    public static Dictionary<string, object> WithAliasKeys(Dictionary<string, object> row)
    {
        UserReportPlaceholderAliasRegistry.EnrichDictionary(row);
        return row;
    }

    /// <summary>Row keys aligned with labor-contract Word templates and Contract.docx.</summary>
    public static Dictionary<string, object> BuildItemRowDictionary(ApplicationRosterMergeLine item, int rowNumber) =>
        WithAliasKeys(new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase)
        {
            ["RowNumber"] = rowNumber,
            ["Person_FullName"] = item.Person_FullName ?? string.Empty,
            ["Position_PositionTm"] = item.Position_PositionTm ?? string.Empty,
            ["Passport_Number"] = item.Passport_Number ?? string.Empty,
            ["Passport_TypeTm"] = item.Passport_TypeTm ?? string.Empty,
            ["Passport_Authority"] = item.Passport_Authority ?? string.Empty,
            ["Passport_CountryCode"] = item.Passport_CountryCode ?? string.Empty,
            ["Passport_CountryTm"] = item.Passport_CountryTm ?? string.Empty,
            ["Visa_Number"] = item.Visa_Number ?? string.Empty,
            ["Visa_ExpirationDateText"] = item.Visa_ExpirationDateText ?? string.Empty,
            ["WorkPermit_Number"] = item.WorkPermit_Number ?? string.Empty,
            ["WorkPermit_ExpirationDateText"] = item.WorkPermit_ExpirationDateText ?? string.Empty,
            ["Application_SponsorName"] = item.Application_SponsorName ?? string.Empty,
            ["Application_SponsorSignatory"] = item.Application_SponsorSignatory ?? string.Empty,
            ["Application_CompanyAddress"] = item.Application_CompanyAddress ?? string.Empty,
            ["Contract_StartDateText"] = item.Contract_StartDateText ?? string.Empty,
            ["Contract_ExpirationDateText"] = item.Contract_ExpirationDateText ?? string.Empty,
            ["Contract_PeriodFallbackText"] = item.Contract_PeriodFallbackText ?? string.Empty,
            ["Contract_SalaryText"] = item.Contract_SalaryText ?? string.Empty,
            ["Salary_CurrencyCode"] = item.Salary_CurrencyCode ?? string.Empty,
        });

    /// <summary>
    /// Letter templates from yellow marks often emit <c>{{.PFN}}</c> without <c>{{#ds.rows}}</c>.
    /// DocxTemplater then looks up those keys on <c>ds</c> and merge returns nothing.
    /// Copy first-roster (or instance) values onto the root model when no row loop is present.
    /// </summary>
    public static void PromoteLooseRowTokensOntoRoot(
        IReadOnlyList<string> extractedTokens,
        IDictionary<string, object> data,
        object? rootObject,
        IList<ApplicationRosterMergeLine>? applicationItems)
    {
        ArgumentNullException.ThrowIfNull(extractedTokens);
        ArgumentNullException.ThrowIfNull(data);

        if (HasRowOrItemLoop(extractedTokens))
            return;

        var firstRow = ResolveFirstRowSource(rootObject, applicationItems);
        if (firstRow == null && rootObject == null)
            return;

        foreach (var raw in extractedTokens)
        {
            if (string.IsNullOrWhiteSpace(raw) || !raw.StartsWith('.'))
                continue;

            var key = StripDocxModelPrefix(raw.TrimStart('.'));
            if (key.Length == 0 || key.Contains('.'))
                continue;

            var canonical = UserReportPlaceholderAliasRegistry.ResolveCanonicalPropertyPath(key);
            var value = GetPropertyValue(firstRow, canonical)
                ?? GetPropertyValue(rootObject, canonical);
            var coerced = UserReportPlaceholderBindingHelper.CoerceMergeValue(value, canonical);
            data[key] = coerced;
            if (!string.Equals(key, canonical, StringComparison.OrdinalIgnoreCase))
                data[canonical] = coerced;
        }

        UserReportPlaceholderAliasRegistry.EnrichDictionary(data);
    }

    private static bool HasRowOrItemLoop(IReadOnlyList<string> extractedTokens)
    {
        foreach (var raw in extractedTokens)
        {
            if (string.IsNullOrWhiteSpace(raw))
                continue;
            var name = StripDocxModelPrefix(raw.TrimStart('#', '/'));
            if (name.Equals("rows", StringComparison.OrdinalIgnoreCase)
                || name.Equals("ApplicationItems", StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }

    private static object? ResolveFirstRowSource(
        object? rootObject,
        IList<ApplicationRosterMergeLine>? applicationItems)
    {
        if (applicationItems is { Count: > 0 })
            return applicationItems[0];
        if (rootObject is ApplicationRosterMergeLine line)
            return line;
        if (rootObject is ApplicationProfileInstance instance)
        {
            var items = GetActiveApplicationItems(instance);
            return items.Count > 0 ? items[0] : instance;
        }

        return rootObject;
    }

    /// <summary>
    /// Adds the <c>{{.CODE}}</c> values a row dictionary does not carry, read from the person line at the same
    /// position. Values the row builder already set stay as they are.
    /// </summary>
    public static void FillMissingRowTokens(
        IReadOnlyList<Dictionary<string, object>> rows,
        IEnumerable<ApplicationRosterMergeLine> applicationItems,
        IEnumerable<string> documentTokens)
    {
        var items = applicationItems.Where(i => i != null).ToList();
        if (rows.Count == 0 || rows.Count != items.Count)
            return;

        var codes = documentTokens
            .Where(t => t.StartsWith(".", StringComparison.Ordinal))
            .Select(t => UserReportPlaceholderBindingHelper.StripFormatterSuffix(t.TrimStart('.')))
            .Where(c => !string.IsNullOrWhiteSpace(c) && !UserReportPlaceholderBindingHelper.IsImageInjectorToken(c))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        for (var i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            foreach (var code in codes)
            {
                if (row.ContainsKey(code))
                    continue;

                var path = UserReportPlaceholderAliasRegistry.ResolveCanonicalPropertyPath(code);
                if (row.TryGetValue(path, out var known))
                {
                    row[code] = known;
                    continue;
                }

                var isRowNumber = path.Equals("RowNumber", StringComparison.OrdinalIgnoreCase)
                    || path.Equals("RowNo", StringComparison.OrdinalIgnoreCase);
                row[code] = isRowNumber
                    ? i + 1
                    : UserReportPlaceholderBindingHelper.CoerceMergeValue(GetPropertyValue(items[i], path), path);
            }
        }
    }

    public static string StripDocxModelPrefix(string pathFromTemplate)
    {
        if (string.IsNullOrWhiteSpace(pathFromTemplate))
            return pathFromTemplate ?? string.Empty;

        var p = pathFromTemplate.Trim();
        if (p.StartsWith("ds.", StringComparison.OrdinalIgnoreCase) && p.Length > 3)
            return p.Substring(3);

        return p;
    }

    /// <summary>
    /// Letter <c>{{ds.AFNUM}}</c> / <c>MSRV</c> / <c>TPCNT</c> live on the application.
    /// ApplicationItem-root merge otherwise looks them up on the roster line and writes blanks.
    /// </summary>
    public static object? GetPropertyValueFromItemOrApplication(object? obj, string propertyPath)
    {
        var value = GetPropertyValue(obj, propertyPath);
        if (!IsMissingMergeValue(value))
            return value;

        if (obj is ApplicationRosterMergeLine { ApplicationProfileInstance: { } application })
            return GetPropertyValue(application, propertyPath);

        return value;
    }

    internal static bool IsMissingMergeValue(object? value) =>
        value is null || value is string text && string.IsNullOrWhiteSpace(text);

    public static object? GetPropertyValue(object? obj, string propertyPath)
    {
        if (obj == null || string.IsNullOrEmpty(propertyPath))
            return null;

        var path = UserReportPlaceholderAliasRegistry.ResolveCanonicalPropertyPath(propertyPath);
        var parts = path.Split('.');
        object? current = obj;

        foreach (var part in parts)
        {
            if (current == null)
                return null;

            var property = current.GetType().GetProperty(part, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
            if (property == null)
                return null;

            current = property.GetValue(current);
        }

        return current;
    }
}
