using System;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using DevExpress.ExpressApp.Model;
using DevExpress.Persistent.Base;

namespace Visa2026.Module.BusinessObjects;

/// <summary>
/// Report Dashboard: aktiv personeller from vw_rd_visa_aktiv_personeller.
/// One person row from Active Visa. PROJECT is the department.
/// </summary>
[DefaultClassOptions]
[NavigationItem(false)]
[DefaultProperty(nameof(PersonName))]
[ModelDefault("Caption", "aktiv personeller")]
[ModelDefault("AllowEdit", "False")]
[ModelDefault("AllowNew", "False")]
[ModelDefault("AllowDelete", "False")]
public class VwRdVisaAktivPersoneller
{
    [Key]
    [Browsable(false)]
    public virtual Guid ID { get; set; }

    [Browsable(false)]
    public virtual Guid? PersonOid { get; set; }

    [ForeignKey(nameof(PersonOid))]
    [Browsable(false)]
    public virtual Person Person { get; set; }

    [Browsable(false)]
    public virtual Guid? VisaOid { get; set; }

    [ModelDefault("Caption", "PROJECT")]
    public virtual string DepartmentLabel { get; set; }

    [ModelDefault("Caption", "Firması")]
    public virtual string SubcontractorLabel { get; set; }

    [ModelDefault("Caption", "Adı Soyadı")]
    public virtual string PersonName { get; set; }

    [Browsable(false)]
    public virtual DateTime? DateOfBirth { get; set; }

    [NotMapped]
    [ModelDefault("Caption", "Doğum Tarihi")]
    public string BirthDateLabel => FormatDay(DateOfBirth);

    [ModelDefault("Caption", "Mevcut Pasaport No")]
    public virtual string PassportNumber { get; set; }

    [Browsable(false)]
    public virtual DateTime? PassportExpirationDate { get; set; }

    [NotMapped]
    [ModelDefault("Caption", "Pasaport döneminin bitiş tarihi")]
    public string PassportEndLabel => FormatDay(PassportExpirationDate);

    [ModelDefault("Caption", "Mesleki Görevleri")]
    public virtual string PositionLabel { get; set; }

    [Browsable(false)]
    public virtual DateTime? VisaStartDate { get; set; }

    [Browsable(false)]
    public virtual DateTime? VisaEndDate { get; set; }

    /// <summary>Visa period from the issuing Application Profile Instance when present.</summary>
    [ModelDefault("Caption", "Başvurulan vize süresi")]
    public virtual string VisaPeriodLabel { get; set; }

    /// <summary>
    /// Prefer issuing-instance VisaPeriod; when that is missing, fall back to whole months from visa start→end (<c>N-ay</c>).
    /// </summary>
    [NotMapped]
    [Browsable(false)]
    [ModelDefault("Caption", "Başvurulan vize süresi")]
    public string VisaDurationLabel =>
        !string.IsNullOrWhiteSpace(VisaPeriodLabel)
            ? FormatCompactVisaPeriodLabel(VisaPeriodLabel)
            : FormatVisaDurationMonths(VisaStartDate, VisaEndDate);

    [Browsable(false)]
    public virtual DateTime? WorkPermitEndDate { get; set; }

    [NotMapped]
    [ModelDefault("Caption", "Çalışma İzni bittiği tarih")]
    public string WorkPermitEndLabel => FormatDay(WorkPermitEndDate);

    [ModelDefault("Caption", "Vize Numarası")]
    public virtual string VisaNumber { get; set; }

    [NotMapped]
    [ModelDefault("Caption", "Vizenin bitiş tarihi")]
    public string VisaEndLabel => FormatDay(VisaEndDate);

    [NotMapped]
    [ModelDefault("Caption", "Vize bitmesine kalan süre")]
    public string VisaDaysRemainingLabel =>
        VwRdWorkPermitCalismaIzniListesi.FormatVisaDaysRemaining(VisaEndDate);

    [Browsable(false)]
    public virtual string AddressRegionTm { get; set; }

    [Browsable(false)]
    public virtual string AddressCityTm { get; set; }

    [Browsable(false)]
    public virtual string AddressStreet { get; set; }

    [NotMapped]
    [ModelDefault("Caption", "Mevcut Adresi")]
    public string AddressLabel =>
        AddressOfResidenceReportText.CityAndStreet(AddressRegionTm, AddressCityTm, AddressStreet);

    [NotMapped]
    [ModelDefault("Caption", "NOT")]
    public string NotesLabel => string.Empty;

    [Browsable(false)]
    public virtual string ProjectName { get; set; }

    [Browsable(false)]
    public virtual string ProjectNameRaw { get; set; }

    [Browsable(false)]
    public virtual string ProjectNameTm { get; set; }

    [Browsable(false)]
    public virtual int PersonRoleCode { get; set; }

    [Browsable(false)]
    public virtual string StatusLabel { get; set; }

    [Browsable(false)]
    public virtual string StatusCssClass { get; set; }

    [Browsable(false)]
    public virtual bool IsArchived { get; set; }

    private static string FormatDay(DateTime? date)
    {
        if (date is not { } value || value.Year <= 1900)
            return string.Empty;
        return value.ToString("dd.MM.yyyy");
    }

    /// <summary>
    /// Compact catalog VisaPeriod text to <c>N-ay</c>:
    /// <c>6 (alty) aý</c> → <c>6-ay</c>, <c>30 (otuz) gün</c> → <c>1-ay</c>, <c>1 (bir) ýyl</c> → <c>12-ay</c>.
    /// <c>5-ay</c> / <c>5 aý</c> rounds up to <c>6-ay</c>. Non-numeric labels stay as-is.
    /// </summary>
    public static string FormatCompactVisaPeriodLabel(string? label)
    {
        if (string.IsNullOrWhiteSpace(label))
            return string.Empty;
        var text = label.Trim();
        if (System.Text.RegularExpressions.Regex.IsMatch(text, @"^\d+-ay$"))
            return RoundFiveMonthVisaPeriodLabel(text);

        var numMatch = System.Text.RegularExpressions.Regex.Match(text, @"^(\d+)");
        if (!numMatch.Success)
            return text;
        var n = int.Parse(numMatch.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture);

        if (text.Contains("ýyl", StringComparison.OrdinalIgnoreCase)
            || System.Text.RegularExpressions.Regex.IsMatch(text, @"\byyl\b", System.Text.RegularExpressions.RegexOptions.IgnoreCase)
            || System.Text.RegularExpressions.Regex.IsMatch(text, @"\byear\b", System.Text.RegularExpressions.RegexOptions.IgnoreCase))
        {
            return FormatMonthsAsVisaPeriodLabel(n * 12);
        }

        if (text.Contains("gün", StringComparison.OrdinalIgnoreCase)
            || System.Text.RegularExpressions.Regex.IsMatch(text, @"\bgun\b", System.Text.RegularExpressions.RegexOptions.IgnoreCase)
            || System.Text.RegularExpressions.Regex.IsMatch(text, @"\bday\b", System.Text.RegularExpressions.RegexOptions.IgnoreCase))
        {
            var months = (int)Math.Round(n / 30.0, MidpointRounding.AwayFromZero);
            return FormatMonthsAsVisaPeriodLabel(months);
        }

        if (text.Contains("aý", StringComparison.OrdinalIgnoreCase)
            || System.Text.RegularExpressions.Regex.IsMatch(text, @"(^|[^A-Za-z])ay([^A-Za-z]|$)", System.Text.RegularExpressions.RegexOptions.IgnoreCase)
            || System.Text.RegularExpressions.Regex.IsMatch(text, @"\bmonth\b", System.Text.RegularExpressions.RegexOptions.IgnoreCase))
        {
            return FormatMonthsAsVisaPeriodLabel(n);
        }

        return text;
    }

    /// <summary>Whole months from visa start→end as <c>N-ay</c>; blank when either date is missing. <c>5-ay</c> → <c>6-ay</c>.</summary>
    public static string FormatVisaDurationMonths(DateTime? start, DateTime? end)
    {
        if (start is not { } startDate || startDate.Year <= 1900)
            return string.Empty;
        if (end is not { } endDate || endDate.Year <= 1900)
            return string.Empty;
        var days = Math.Max(0, (endDate.Date - startDate.Date).Days);
        var months = (int)Math.Round(days / 30.0, MidpointRounding.AwayFromZero);
        return FormatMonthsAsVisaPeriodLabel(months);
    }

    /// <summary>Officer display: five months rounds up to six.</summary>
    public static string FormatMonthsAsVisaPeriodLabel(int months) =>
        RoundFiveMonthVisaPeriodLabel(
            months.ToString(System.Globalization.CultureInfo.InvariantCulture) + "-ay");

    private static string RoundFiveMonthVisaPeriodLabel(string label) =>
        string.Equals(label, "5-ay", StringComparison.Ordinal) ? "6-ay" : label;
}
