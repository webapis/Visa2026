using Visa2026.Module.BusinessObjects;

namespace Visa2026.Module.Services;

/// <summary>
/// Display text for Employee addresses / Family member addresses.
/// Columns follow the aktiv personeller subreport (family lists follow aktiv aile üyeleri).
/// </summary>
public static class PersonAddressListColumns
{
    public static string Project(Person? person) =>
        LookupTm(person?.ProjectContract);

    public static string Firmasi(Person? person) =>
        LookupTm(person?.Subcontractor);

    public static string PassportNumber(Person? person)
    {
        var current = PersonCurrentItems.GetCurrentPassport(person)?.PassportNumber?.Trim();
        if (!string.IsNullOrEmpty(current))
            return current;
        return PersonCurrentItems.GetCurrentVisa(person)?.Passport?.PassportNumber?.Trim() ?? string.Empty;
    }

    public static string PassportEnd(Person? person) =>
        FormatDay(PersonCurrentItems.GetCurrentPassport(person)?.ExpirationDate);

    /// <summary>Address and travel lists: passport number, then end date on the next line.</summary>
    public static string PassportSummary(Person? person) =>
        JoinNumberAndDate(PassportNumber(person), PassportEnd(person));

    public static string Position(Person? person)
    {
        if (person == null)
            return string.Empty;

        var title = LookupTm(PositionHistory(person)?.Position);
        if (person.PersonRole != PersonRecordRole.FamilyMember)
            return title;

        return JoinParts(person.SponsoringEmployee?.FullName, title, LookupTm(person.Relationship));
    }

    public static string VisaDuration(Person? person)
    {
        var visa = PersonCurrentItems.GetCurrentVisa(person);
        if (visa == null)
            return string.Empty;

        var period = LookupTm(visa.IssuingApplicationProfileInstance?.VisaPeriod);
        if (!string.IsNullOrWhiteSpace(period))
            return VwRdVisaAktivPersoneller.FormatCompactVisaPeriodLabel(period);

        return VwRdVisaAktivPersoneller.FormatVisaDurationMonths(visa.StartDate, visa.ExpirationDate);
    }

    public static string WorkPermitNumber(Person? person) =>
        PersonCurrentItems.GetCurrentWorkPermitItem(person)?.WorkPermitNumber?.Trim() ?? string.Empty;

    public static string WorkPermitEnd(Person? person) =>
        FormatDay(PersonCurrentItems.GetCurrentWorkPermitItem(person)?.ExpirationDate);

    /// <summary>Address and travel lists: work-permit number, then end date on the next line.</summary>
    public static string WorkPermitSummary(Person? person) =>
        JoinNumberAndDate(WorkPermitNumber(person), WorkPermitEnd(person));

    public static string VisaNumber(Person? person) =>
        PersonCurrentItems.GetCurrentVisa(person)?.VisaNumber?.Trim() ?? string.Empty;

    public static string VisaEnd(Person? person) =>
        FormatDay(PersonCurrentItems.GetCurrentVisa(person)?.ExpirationDate);

    /// <summary>Address and travel lists: visa number, then expiration date on the next line.</summary>
    public static string VisaSummary(Person? person) =>
        JoinNumberAndDate(VisaNumber(person), VisaEnd(person));

    public static string VisaDaysRemaining(Person? person) =>
        VwRdWorkPermitCalismaIzniListesi.FormatVisaDaysRemaining(
            PersonCurrentItems.GetCurrentVisa(person)?.ExpirationDate);

    public static string Residence(Person? person) =>
        person == null ? string.Empty : PersonCurrentItems.FormatEmployeeListResidenceAddress(person);

    private static EmployeePositionHistory? PositionHistory(Person? person)
    {
        if (person == null)
            return null;
        var owner = person.PersonRole == PersonRecordRole.FamilyMember && person.SponsoringEmployee != null
            ? person.SponsoringEmployee
            : person;
        return PersonCurrentItems.GetCurrentPositionHistory(owner);
    }

    private static string LookupTm(LookupBase? lookup)
    {
        if (lookup == null)
            return string.Empty;
        if (!string.IsNullOrWhiteSpace(lookup.NameTm))
            return lookup.NameTm.Trim();
#pragma warning disable CS0618
        return lookup.Name?.Trim() ?? string.Empty;
#pragma warning restore CS0618
    }

    private static string FormatDay(DateTime? date)
    {
        if (date is not { } value || value.Year <= 1900)
            return string.Empty;
        return value.ToString("dd.MM.yyyy");
    }

    private static string JoinParts(params string?[] parts)
    {
        var values = parts.Where(part => !string.IsNullOrWhiteSpace(part)).Select(part => part!.Trim()).ToArray();
        return values.Length == 0 ? string.Empty : string.Join(" · ", values);
    }

    private static string JoinNumberAndDate(string? number, string? date)
    {
        var n = number?.Trim() ?? string.Empty;
        var d = date?.Trim() ?? string.Empty;
        if (n.Length == 0)
            return d;
        if (d.Length == 0)
            return n;
        return n + ",\n" + d;
    }
}