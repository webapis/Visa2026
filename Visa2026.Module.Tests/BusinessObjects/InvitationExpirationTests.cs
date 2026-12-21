using Visa2026.Module.BusinessObjects;
using Xunit;

namespace Visa2026.Module.Tests.BusinessObjects;

public class InvitationExpirationTests
{
    [Theory]
    [InlineData(2026, 12, 21, 2027, 3, 20)] // ministry letter sample
    [InlineData(2026, 10, 17, 2027, 1, 16)]
    [InlineData(2026, 9, 1, 2026, 11, 30)]
    [InlineData(2026, 11, 30, 2027, 2, 27)] // month-end clamps, then minus one day
    public void ExpirationFromIssued_IsThreeMonthsMinusOneDay(
        int iy, int im, int id, int ey, int em, int ed)
    {
        Assert.Equal(new DateTime(ey, em, ed), Invitation.ExpirationFromIssued(new DateTime(iy, im, id)));
    }

    [Fact]
    public void OnCreated_SetsIssuedTodayAndExpirationThreeMonthsMinusOneDay()
    {
        var invitation = new Invitation();

        invitation.OnCreated();

        Assert.Equal(DateTime.Today, invitation.IssuedDate.Date);
        Assert.Equal(Invitation.ExpirationFromIssued(DateTime.Today), invitation.ExpirationDate);
    }
}
