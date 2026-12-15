using System;
using Visa2026.Module.BusinessObjects;
using Visa2026.Module.Services.PreviewSlot;
using Xunit;

namespace Visa2026.Module.Tests.Services;

public class IssuedExtensionDefaultsHelperTests
{
    [Fact]
    public void TryAddVisaPeriod_AddsMonthsForAyUnit()
    {
        var period = new VisaPeriod { PdfForm__Code = "AY", PdfForm_Count = 6, LocalizationKey = "Month6" };
        Assert.True(IssuedExtensionDefaultsHelper.TryAddVisaPeriod(new DateTime(2024, 11, 4), period, out var end));
        Assert.Equal(new DateTime(2025, 5, 4), end);
    }

    [Fact]
    public void TryAddVisaPeriod_AddsDaysForGunUnit()
    {
        var period = new VisaPeriod { PdfForm__Code = "GUN", PdfForm_Count = 30, LocalizationKey = "Day30" };
        Assert.True(IssuedExtensionDefaultsHelper.TryAddVisaPeriod(new DateTime(2026, 1, 1), period, out var end));
        Assert.Equal(new DateTime(2026, 1, 31), end);
    }

    [Fact]
    public void TryAddVisaPeriod_AddsYearsForYylUnit()
    {
        var period = new VisaPeriod { PdfForm__Code = "YYL", PdfForm_Count = 1, LocalizationKey = "Year1" };
        Assert.True(IssuedExtensionDefaultsHelper.TryAddVisaPeriod(new DateTime(2026, 3, 15), period, out var end));
        Assert.Equal(new DateTime(2027, 3, 15), end);
    }

    [Fact]
    public void TrySubtractVisaPeriod_AlisbahCopy_SixMonthsEnds10May2027_Starts11Nov2026()
    {
        var period = new VisaPeriod { PdfForm__Code = "AY", PdfForm_Count = 6, LocalizationKey = "Month6" };
        Assert.True(IssuedExtensionDefaultsHelper.TrySubtractVisaPeriod(new DateTime(2027, 5, 10), period, out var start));
        Assert.Equal(new DateTime(2026, 11, 11), start);
    }

    [Fact]
    public void TrySubtractVisaPeriod_SixMonths_IncludesEndDayAcrossMonthBoundary()
    {
        var period = new VisaPeriod { PdfForm__Code = "AY", PdfForm_Count = 6, LocalizationKey = "Month6" };
        Assert.True(IssuedExtensionDefaultsHelper.TrySubtractVisaPeriod(new DateTime(2027, 7, 31), period, out var start));
        Assert.Equal(new DateTime(2027, 2, 1), start);
    }

    [Fact]
    public void TryComputeWorkPermitDatesFromInvitation_MatchesAlisbahCopy()
    {
        var period = new VisaPeriod { PdfForm__Code = "AY", PdfForm_Count = 6, LocalizationKey = "Month6" };
        Assert.True(IssuedExtensionDefaultsHelper.TryComputeWorkPermitDatesFromInvitation(
            new DateTime(2027, 5, 10),
            period,
            out var start,
            out var end,
            out var note));
        Assert.Equal(new DateTime(2026, 11, 11), start);
        Assert.Equal(new DateTime(2027, 5, 10), end);
        Assert.Contains("invitation", note, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void TryComputeWorkPermitDatesFromInvitation_MissingEnd_AsksForTheInvitationDate()
    {
        var period = new VisaPeriod { PdfForm__Code = "AY", PdfForm_Count = 6, LocalizationKey = "Month6" };
        Assert.False(IssuedExtensionDefaultsHelper.TryComputeWorkPermitDatesFromInvitation(
            null,
            period,
            out _,
            out _,
            out var note));
        Assert.Contains("invitation", note, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void TryAddVisaPeriod_RejectsPerWorkPermitZeroCount()
    {
        var period = new VisaPeriod { PdfForm_Count = 0, LocalizationKey = "PerWorkPermit" };
        Assert.False(IssuedExtensionDefaultsHelper.TryAddVisaPeriod(new DateTime(2026, 1, 1), period, out _));
    }

    [Fact]
    public void TryResolveInvitationSourcedVisaEnd_UsesInvitationWorkPermitEnd()
    {
        var start = new DateTime(2026, 12, 15);
        Assert.True(IssuedExtensionDefaultsHelper.TryResolveInvitationSourcedVisaEnd(
            producesWorkPermit: true,
            workPermitEnd: new DateTime(2027, 5, 10),
            start,
            6,
            IssuedExtensionDefaultsHelper.UnitMonths,
            out var end));
        Assert.Equal(new DateTime(2027, 5, 10), end);

        Assert.False(IssuedExtensionDefaultsHelper.TryResolveInvitationSourcedVisaEnd(
            producesWorkPermit: true,
            workPermitEnd: null,
            start,
            6,
            IssuedExtensionDefaultsHelper.UnitMonths,
            out _));
    }

    [Fact]
    public void TryComputeInvitationVisaEnd_SixMonths_UsesThirtyDayMonthsFromStart()
    {
        // Start 12.11.2026, period 6 months (30-day months, start day counts) → 10.05.2027.
        var period = new VisaPeriod { PdfForm__Code = "AY", PdfForm_Count = 6, LocalizationKey = "Month6" };
        Assert.True(IssuedExtensionDefaultsHelper.TryComputeInvitationVisaEnd(
            new DateTime(2026, 11, 12), period, out var end));
        Assert.Equal(new DateTime(2027, 5, 10), end);
    }

    [Fact]
    public void TryComputeInvitationVisaEnd_ThirtyDays_MatchesOfficerSample()
    {
        // Start 05.11.2026, Wiza möhleti 30 gün → end 04.12.2026.
        Assert.True(IssuedExtensionDefaultsHelper.TryComputeInvitationVisaEnd(
            new DateTime(2026, 11, 5), 30, IssuedExtensionDefaultsHelper.UnitDays, out var end));
        Assert.Equal(new DateTime(2026, 12, 4), end);
    }

    [Fact]
    public void TryComputeInvitationVisaEnd_DaysMonthsYears_StopTheDayBeforeTheAnniversary()
    {
        Assert.True(IssuedExtensionDefaultsHelper.TryComputeInvitationVisaEnd(
            new DateTime(2026, 1, 1), 30, IssuedExtensionDefaultsHelper.UnitDays, out var days));
        Assert.Equal(new DateTime(2026, 1, 30), days);

        Assert.True(IssuedExtensionDefaultsHelper.TryComputeInvitationVisaEnd(
            new DateTime(2026, 11, 5), 1, IssuedExtensionDefaultsHelper.UnitMonths, out var month));
        Assert.Equal(new DateTime(2026, 12, 4), month);

        Assert.True(IssuedExtensionDefaultsHelper.TryComputeInvitationVisaEnd(
            new DateTime(2026, 3, 15), 1, IssuedExtensionDefaultsHelper.UnitYears, out var years));
        Assert.Equal(new DateTime(2027, 3, 14), years);
    }

    [Fact]
    public void TryComputeInvitationVisaEnd_RejectsMissingPeriod()
    {
        Assert.False(IssuedExtensionDefaultsHelper.TryComputeInvitationVisaEnd(
            new DateTime(2026, 11, 18), period: null, out _));
        Assert.False(IssuedExtensionDefaultsHelper.TryComputeInvitationVisaEnd(
            new DateTime(2026, 11, 18), 0, IssuedExtensionDefaultsHelper.UnitMonths, out _));
    }

    [Fact]
    public void TryAddVisaPeriod_FallsBackToMonthsFromLocalizationKey()
    {
        var period = new VisaPeriod { PdfForm_Count = 3, LocalizationKey = "Month3" };
        Assert.True(IssuedExtensionDefaultsHelper.TryAddVisaPeriod(new DateTime(2026, 1, 10), period, out var end));
        Assert.Equal(new DateTime(2026, 4, 10), end);
    }

    [Fact]
    public void TryComputeExtensionDates_UsesDayAfterLinkedEnd_EndFromLinkedPlusPeriod()
    {
        var period = new VisaPeriod { PdfForm__Code = "AY", PdfForm_Count = 6 };
        var linkedEnd = new DateTime(2024, 11, 4);
        var issue = new DateTime(2024, 11, 1);

        Assert.True(IssuedExtensionDefaultsHelper.TryComputeExtensionDates(
            linkedEnd, issue, period, out var start, out var end, out var note));

        Assert.Equal(new DateTime(2024, 11, 5), start);
        Assert.Equal(new DateTime(2025, 5, 4), end);
        Assert.Contains("linked end", note, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void TryComputeExtensionDates_ClampsStartToIssue_KeepsEndFromLinked()
    {
        var period = new VisaPeriod { PdfForm__Code = "AY", PdfForm_Count = 6 };
        var linkedEnd = new DateTime(2024, 10, 1);
        var issue = new DateTime(2024, 11, 1);

        Assert.True(IssuedExtensionDefaultsHelper.TryComputeExtensionDates(
            linkedEnd, issue, period, out var start, out var end, out _));

        // day after linked end (02 Oct) is still before issue → clamp start; end stays linked+period
        Assert.Equal(issue, start);
        Assert.Equal(new DateTime(2025, 4, 1), end);
    }

    [Fact]
    public void TryComputeVisaAndWorkPermitExtensionWorkPermitDates_StartIsDayAfter_EndIsStartPlusMonths()
    {
        var period = new VisaPeriod { PdfForm__Code = "AY", PdfForm_Count = 6, LocalizationKey = "Month6" };
        var linkedEnd = new DateTime(2024, 11, 4);

        Assert.True(IssuedExtensionDefaultsHelper.TryComputeVisaAndWorkPermitExtensionWorkPermitDates(
            linkedEnd, period, out var start, out var end, out var note));

        Assert.Equal(new DateTime(2024, 11, 5), start);
        Assert.Equal(new DateTime(2025, 5, 4), end);
        Assert.Contains("case visa period", note, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void TryComputeVisaAndWorkPermitExtensionWorkPermitDates_YunusEmreYildiz_SixMonthsIncludesStartDay()
    {
        var period = new VisaPeriod { PdfForm__Code = "AY", PdfForm_Count = 6, LocalizationKey = "Month6" };
        var linkedEnd = new DateTime(2027, 1, 31);

        Assert.True(IssuedExtensionDefaultsHelper.TryComputeVisaAndWorkPermitExtensionWorkPermitDates(
            linkedEnd, period, out var start, out var end, out _));

        Assert.Equal(new DateTime(2027, 2, 1), start);
        Assert.Equal(new DateTime(2027, 7, 31), end);
    }

    [Fact]
    public void TryComputeVisaAndWorkPermitExtensionWorkPermitDates_DoesNotClampStartToToday()
    {
        var period = new VisaPeriod { PdfForm__Code = "AY", PdfForm_Count = 1, LocalizationKey = "Month1" };
        var linkedEnd = new DateTime(2020, 1, 31);

        Assert.True(IssuedExtensionDefaultsHelper.TryComputeVisaAndWorkPermitExtensionWorkPermitDates(
            linkedEnd, period, out var start, out var end, out _));

        Assert.Equal(new DateTime(2020, 2, 1), start);
        Assert.Equal(new DateTime(2020, 2, 29), end);
    }

    [Fact]
    public void TryComputeVisaAndWorkPermitExtensionWorkPermitDates_WhenNoLinkedEnd_Fails()
    {
        Assert.False(IssuedExtensionDefaultsHelper.TryComputeVisaAndWorkPermitExtensionWorkPermitDates(
            null, new VisaPeriod { PdfForm__Code = "AY", PdfForm_Count = 6 },
            out _, out _, out var note));
        Assert.Contains("No linked work permit", note, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void IsVisaAndWorkPermitExtension_MatchesProfileCode()
    {
        var instance = new ApplicationProfileInstance
        {
            ApplicationProfile = new ApplicationProfile { Code = "extend_visa_wp" },
        };
        Assert.True(IssuedExtensionDefaultsHelper.IsVisaAndWorkPermitExtension(instance));
        Assert.False(IssuedExtensionDefaultsHelper.IsVisaAndWorkPermitExtension(
            new ApplicationProfileInstance
            {
                ApplicationProfile = new ApplicationProfile { Code = "workpermit_extension" },
            }));
    }

    [Fact]
    public void TryComputeExtensionDates_WhenNoLinkedEnd_FailsWithNote()
    {
        Assert.False(IssuedExtensionDefaultsHelper.TryComputeExtensionDates(
            null, DateTime.Today, new VisaPeriod { PdfForm__Code = "AY", PdfForm_Count = 6 },
            out _, out _, out var note));
        Assert.Contains("No linked", note, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ResolveWorkPermitLocations_PrefersLinkedThenCase()
    {
        var linked = new WorkPermitItem { WorkPermittedLocations = "Mary etraby" };
        Assert.Equal("Mary etraby", IssuedExtensionDefaultsHelper.ResolveWorkPermitLocations(linked, "Ahal"));
        Assert.Equal("Ahal", IssuedExtensionDefaultsHelper.ResolveWorkPermitLocations(
            new WorkPermitItem { WorkPermittedLocations = "  " }, "Ahal"));
        Assert.Equal("Ahal", IssuedExtensionDefaultsHelper.ResolveWorkPermitLocations(null, "Ahal"));
    }
}