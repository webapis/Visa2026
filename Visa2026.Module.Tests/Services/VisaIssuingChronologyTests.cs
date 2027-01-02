using Visa2026.Module.Services;
using Xunit;

namespace Visa2026.Module.Tests.Services;

public class VisaIssuingChronologyTests
{
    private static readonly DateTime CaseDate = new(2026, 3, 2);

    [Fact]
    public void SameDay_InvitationVisaAndCase_IsValid()
    {
        Assert.True(VisaIssuingChronology.IsValid(CaseDate, CaseDate, CaseDate));
    }

    [Fact]
    public void SameDay_VisaOnlyCase_IsValid()
    {
        Assert.True(VisaIssuingChronology.IsValid(CaseDate, CaseDate, invitationIssuedDate: null));
    }

    [Fact]
    public void LaterDays_StayValid()
    {
        Assert.True(VisaIssuingChronology.IsValid(CaseDate.AddDays(2), CaseDate, CaseDate.AddDays(1)));
        Assert.True(VisaIssuingChronology.IsValid(CaseDate.AddDays(1), CaseDate, invitationIssuedDate: null));
    }

    [Fact]
    public void VisaIssuedBeforeCaseDate_IsRejected()
    {
        Assert.False(VisaIssuingChronology.IsValid(CaseDate.AddDays(-1), CaseDate, invitationIssuedDate: null));
    }

    [Fact]
    public void VisaIssuedBeforeInvitation_IsRejected()
    {
        Assert.False(VisaIssuingChronology.IsValid(CaseDate, CaseDate, CaseDate.AddDays(1)));
    }

    [Fact]
    public void InvitationIssuedBeforeCaseDate_IsRejected()
    {
        Assert.False(VisaIssuingChronology.IsValid(CaseDate, CaseDate, CaseDate.AddDays(-1)));
    }

    [Fact]
    public void IsOnOrAfter_AllowsSameDay()
    {
        Assert.True(VisaIssuingChronology.IsOnOrAfter(CaseDate, CaseDate));
        Assert.False(VisaIssuingChronology.IsOnOrAfter(CaseDate.AddDays(-1), CaseDate));
    }
}