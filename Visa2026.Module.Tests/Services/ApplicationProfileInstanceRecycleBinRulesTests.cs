using System;
using Visa2026.Module.Services.ApplicationWorkspace;
using Xunit;

namespace Visa2026.Module.Tests.Services;

public class ApplicationProfileInstanceRecycleBinRulesTests
{
    private static readonly DateTime DeletedOn = new(2026, 1, 1, 8, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void CanPurge_StaysClosedUntilSevenDaysHavePassed()
    {
        Assert.False(ApplicationProfileInstanceRecycleBin.CanPurge(null, DeletedOn.AddDays(8)));
        Assert.False(ApplicationProfileInstanceRecycleBin.CanPurge(DeletedOn, DeletedOn.AddDays(7).AddTicks(-1)));
        Assert.True(ApplicationProfileInstanceRecycleBin.CanPurge(DeletedOn, DeletedOn.AddDays(7)));
        Assert.True(ApplicationProfileInstanceRecycleBin.CanPurge(DeletedOn, DeletedOn.AddDays(9)));
    }

    [Theory]
    [InlineData(0, 7)]
    [InlineData(2, 5)]
    [InlineData(6, 1)]
    [InlineData(7, 0)]
    [InlineData(9, 0)]
    public void DaysUntilPurge_CountsDownFromSeven(int elapsedDays, int expected) =>
        Assert.Equal(
            expected,
            ApplicationProfileInstanceRecycleBin.DaysUntilPurge(DeletedOn, DeletedOn.AddDays(elapsedDays)));
}
