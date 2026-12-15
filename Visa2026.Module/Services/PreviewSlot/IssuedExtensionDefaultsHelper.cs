using System;
using System.Linq;
using DevExpress.ExpressApp;
using Visa2026.Module.BusinessObjects;

namespace Visa2026.Module.Services.PreviewSlot;

/// <summary>
/// Prefill helpers for issued Visa / WorkPermit dates.
/// Extension cases use the linked document plus the case <see cref="VisaPeriod"/>.
/// An invitation-sourced visa on a case that also produces a work permit ends on
/// <see cref="Invitation.WorkPermitEndDate"/>. Other invitation visas use
/// <see cref="TryComputeInvitationVisaEnd"/> from the visa start plus Wiza möhleti.
/// </summary>
public static class IssuedExtensionDefaultsHelper
{
    public const string UnitMonths = "AY";
    public const string UnitDays = "GUN";
    public const string UnitYears = "YYL";

    /// <summary>
    /// Adds case visa-period duration to <paramref name="start"/> using
    /// <see cref="VisaPeriod.PdfForm__Code"/> (<c>AY</c>/<c>GUN</c>/<c>YYL</c>) and <see cref="VisaPeriod.PdfForm_Count"/>.
    /// </summary>
    public static bool TryAddVisaPeriod(DateTime start, VisaPeriod? period, out DateTime end)
    {
        end = default;
        if (period == null || period.PdfForm_Count <= 0)
            return false;

        var count = period.PdfForm_Count;
        var unit = ResolveUnit(period);
        if (unit == null)
            return false;

        var s = start.Date;
        end = unit switch
        {
            UnitMonths => s.AddMonths(count),
            UnitDays => s.AddDays(count),
            UnitYears => s.AddYears(count),
            _ => default,
        };
        return end != default;
    }

    /// <summary>
    /// Visa end for an invitation-sourced visa.
    /// When the case also produces a work permit, the end is <paramref name="workPermitEnd"/> on the invitation.
    /// </summary>
    public static bool TryResolveInvitationSourcedVisaEnd(
        bool producesWorkPermit,
        DateTime? workPermitEnd,
        DateTime periodStart,
        int count,
        string? unit,
        out DateTime end)
    {
        end = default;
        if (producesWorkPermit)
        {
            if (workPermitEnd is not DateTime wp || wp == default)
                return false;

            end = wp.Date;
            return end != default;
        }

        return TryComputeInvitationVisaEnd(periodStart, count, unit, out end);
    }

    /// <summary>
    /// Last day an invitation-sourced visa is valid from <paramref name="periodStart"/> (visa start).
    /// A month is 30 days and the start day is day 1.
    /// Example: start 05.11.2026, period 30 gün → end 04.12.2026.
    /// </summary>
    public static bool TryComputeInvitationVisaEnd(DateTime periodStart, VisaPeriod? period, out DateTime end)
    {
        end = default;
        if (period == null || periodStart == default)
            return false;

        return TryComputeInvitationVisaEnd(periodStart, period.PdfForm_Count, ResolveUnit(period), out end);
    }

    /// <summary>
    /// Same rule as <see cref="TryComputeInvitationVisaEnd(DateTime, VisaPeriod?, out DateTime)"/>
    /// when the dialog already has the resolved unit (<c>AY</c>, <c>GUN</c>, or <c>YYL</c>).
    /// </summary>
    public static bool TryComputeInvitationVisaEnd(DateTime periodStart, int count, string? unit, out DateTime end)
    {
        end = default;
        if (count <= 0 || periodStart == default || string.IsNullOrWhiteSpace(unit))
            return false;

        var start = periodStart.Date;
        var computed = unit.Trim().ToUpperInvariant() switch
        {
            UnitMonths => start.AddDays(count * 30 - 1),
            UnitDays => start.AddDays(count - 1),
            UnitYears => start.AddYears(count).AddDays(-1),
            _ => default,
        };
        if (computed == default || computed.Date <= start)
            return false;

        end = computed.Date;
        return true;
    }

    /// <summary>Resolved period unit <c>AY</c>, <c>GUN</c>, or <c>YYL</c>, or null when the period cannot be added.</summary>
    public static string? ResolveVisaPeriodUnit(VisaPeriod period) =>
        ResolveVisaPeriodUnit(period.PdfForm_Count, period.PdfForm__Code, period.LocalizationKey);

    /// <summary>Resolved period unit from catalog fields, without a tracked <see cref="VisaPeriod"/>.</summary>
    public static string? ResolveVisaPeriodUnit(int count, string? pdfFormCode, string? localizationKey)
    {
        var code = pdfFormCode?.Trim().ToUpperInvariant();
        if (code is UnitMonths or UnitDays or UnitYears)
            return code;

        var key = localizationKey?.Trim() ?? string.Empty;
        if (key.StartsWith("Month", StringComparison.OrdinalIgnoreCase))
            return UnitMonths;
        if (key.StartsWith("Day", StringComparison.OrdinalIgnoreCase))
            return UnitDays;
        if (key.StartsWith("Year", StringComparison.OrdinalIgnoreCase))
            return UnitYears;

        // Legacy contract merge treated PdfForm_Count as months when unit was blank.
        if (count > 0 && string.IsNullOrWhiteSpace(code))
            return UnitMonths;

        return null;
    }

    /// <summary>
    /// Work permit on a case that also produces an invitation.
    /// End is the invitation's work-permit end date.
    /// Start is that end minus the visa period. The end day is included, so 10.05.2027 and 6 months starts 11.11.2026.
    /// </summary>
    public static bool TryComputeWorkPermitDatesFromInvitation(
        DateTime? workPermitEnd,
        VisaPeriod? period,
        out DateTime start,
        out DateTime end,
        out string note)
    {
        start = default;
        end = default;
        note = string.Empty;

        if (workPermitEnd is not DateTime endDate || endDate == default)
        {
            note = "Enter the work permit end date on the invitation.";
            return false;
        }

        end = endDate.Date;
        if (!TrySubtractVisaPeriod(end, period, out start))
        {
            note = $"Work permit end {end:dd.MM.yyyy} is on the invitation. Visa period is missing — enter Start.";
            return true;
        }

        note = $"End is the work permit end date on the invitation ({end:dd.MM.yyyy}). Start is that date minus the visa period.";
        return true;
    }

    /// <summary>
    /// First day of a visa period that ends on <paramref name="end"/>.
    /// The end day is included. Alisbah Ahmet Anıl: end 10.05.2027, 6 months, start 11.11.2026.
    /// </summary>
    public static bool TrySubtractVisaPeriod(DateTime end, VisaPeriod? period, out DateTime start)
    {
        start = default;
        if (period == null || period.PdfForm_Count <= 0 || end == default)
            return false;

        var count = period.PdfForm_Count;
        var unit = ResolveUnit(period);
        if (unit == null)
            return false;

        var e = end.Date;
        start = unit switch
        {
            UnitMonths => e.AddMonths(-count).AddDays(1),
            UnitDays => e.AddDays(1 - count),
            UnitYears => e.AddYears(-count).AddDays(1),
            _ => default,
        };
        return start != default && start.Date <= e;
    }

    /// <summary>
    /// Start = linked end + 1 day (clamped to issue/today if earlier).
    /// End = linked end + case period when still after Start; otherwise clamped Start + period.
    /// </summary>
    public static bool TryComputeExtensionDates(
        DateTime? linkedEnd,
        DateTime issueOrToday,
        VisaPeriod? period,
        out DateTime start,
        out DateTime? end,
        out string note)
    {
        start = default;
        end = null;
        note = string.Empty;

        if (linkedEnd is not DateTime linked || linked == default)
        {
            note = "No linked document end date — enter Start and End.";
            return false;
        }

        var linkedDate = linked.Date;
        var issue = issueOrToday.Date;
        var dayAfterLinkedEnd = linkedDate.AddDays(1);
        start = dayAfterLinkedEnd < issue ? issue : dayAfterLinkedEnd;

        if (!TryAddVisaPeriod(linkedDate, period, out var fromLinked))
        {
            note = $"Start day after linked end {linkedDate:dd MMM yyyy}; case period missing or not computable — enter End.";
            return true;
        }

        if (fromLinked.Date > start.Date)
        {
            end = fromLinked.Date;
        }
        else if (TryAddVisaPeriod(start, period, out var fromClamped) && fromClamped.Date > start.Date)
        {
            end = fromClamped.Date;
        }

        note = end.HasValue
            ? $"Start day after linked end {linkedDate:dd MMM yyyy}; End = linked end + case period."
            : $"Start day after linked end {linkedDate:dd MMM yyyy}; enter End.";
        return true;
    }

    /// <summary>
    /// Wiza we Iş Rugsatnamasyny Uzaltmak (<c>extend_visa_wp</c> / <c>App_Visa_and_WP_Ext</c>).
    /// </summary>
    public static bool IsVisaAndWorkPermitExtension(ApplicationProfileInstance? instance)
    {
        var code = instance?.ApplicationProfile?.Code?.Trim();
        if (string.Equals(code, "extend_visa_wp", StringComparison.OrdinalIgnoreCase))
            return true;

#pragma warning disable CS0618 // ApplicationType.Name is the seed key (App_Visa_and_WP_Ext).
        var typeName = instance?.ApplicationType?.Name?.Trim();
#pragma warning restore CS0618
        return string.Equals(typeName, "App_Visa_and_WP_Ext", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// New work permit on a visa-and-work-permit extension. No invitation.
    /// Start = linked work-permit item end + 1 day (not moved forward to today).
    /// End = that start plus the case <see cref="VisaPeriod"/>, and the start day counts.
    /// Yunus Emre Yıldız: linked item ends 31.01.2027, 6 months, start 01.02.2027, end 31.07.2027.
    /// </summary>
    public static bool TryComputeVisaAndWorkPermitExtensionWorkPermitDates(
        DateTime? linkedEnd,
        VisaPeriod? period,
        out DateTime start,
        out DateTime? end,
        out string note)
    {
        start = default;
        end = null;
        note = string.Empty;

        if (linkedEnd is not DateTime linked || linked == default)
        {
            note = "No linked work permit end date — enter Start and End.";
            return false;
        }

        var linkedDate = linked.Date;
        start = linkedDate.AddDays(1);
        if (!TryAddInclusiveVisaPeriod(start, period, out var fromStart))
        {
            note = $"Start day after linked work permit end {linkedDate:dd MMM yyyy}; case visa period missing — enter End.";
            return true;
        }

        end = fromStart.Date;
        note = $"Start day after linked work permit end {linkedDate:dd MMM yyyy}; End = that start + case visa period.";
        return true;
    }

    /// <summary>
    /// Last day of a visa period that starts on <paramref name="start"/>.
    /// The start day counts. Six months from 01.02.2027 ends 31.07.2027.
    /// </summary>
    public static bool TryAddInclusiveVisaPeriod(DateTime start, VisaPeriod? period, out DateTime end)
    {
        end = default;
        if (!TryAddVisaPeriod(start, period, out var exclusive) || exclusive.Date <= start.Date)
            return false;

        end = exclusive.Date.AddDays(-1);
        return end.Date >= start.Date;
    }

    public static Visa? TryResolveLinkedVisa(
        IObjectSpace objectSpace,
        ApplicationProfileInstance? instance,
        Person? person)
    {
        if (objectSpace == null || person == null)
            return null;

        if (TryGetResolvedLinkedId(instance, person.ID, ApplicationProfileInstancePersonLinkKind.Visa, out var linkedId))
        {
            var fromLink = objectSpace.GetObjectByKey<Visa>(linkedId);
            if (fromLink != null)
                return fromLink;
        }

        return PersonCurrentItems.GetCurrentVisa(person);
    }

    public static WorkPermitItem? TryResolveLinkedWorkPermitItem(
        IObjectSpace objectSpace,
        ApplicationProfileInstance? instance,
        Person? person)
    {
        if (person == null)
            return null;

        if (objectSpace != null
            && TryGetResolvedLinkedId(instance, person.ID, ApplicationProfileInstancePersonLinkKind.WorkPermitItem, out var linkedId))
        {
            var fromLink = objectSpace.GetObjectByKey<WorkPermitItem>(linkedId);
            if (fromLink != null)
                return fromLink;
        }

        return PersonCurrentItems.GetCurrentWorkPermitItem(person);
    }

    public static string ResolveWorkPermitLocations(WorkPermitItem? linked, string? caseDefaultLocations)
    {
        var fromLinked = linked?.WorkPermittedLocations?.Trim();
        if (!string.IsNullOrWhiteSpace(fromLinked))
            return fromLinked;

        return caseDefaultLocations?.Trim() ?? string.Empty;
    }

    private static bool TryGetResolvedLinkedId(
        ApplicationProfileInstance? instance,
        Guid personId,
        ApplicationProfileInstancePersonLinkKind kind,
        out Guid linkedId)
    {
        linkedId = Guid.Empty;
        if (instance?.PersonResolvedLinks == null || personId == Guid.Empty)
            return false;

        var link = instance.PersonResolvedLinks
            .Where(l => l != null
                && l.PersonId == personId
                && l.LinkKind == kind
                && l.LinkedObjectId is Guid id
                && id != Guid.Empty)
            .OrderByDescending(l => l.LinkedObjectId)
            .FirstOrDefault();

        if (link?.LinkedObjectId is not Guid id || id == Guid.Empty)
            return false;

        linkedId = id;
        return true;
    }

    private static string? ResolveUnit(VisaPeriod period) =>
        ResolveVisaPeriodUnit(period.PdfForm_Count, period.PdfForm__Code, period.LocalizationKey);
}