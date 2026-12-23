using System;
using System.Linq;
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

    [Fact]
    public void FilterAndSort_NewestDeletedFirst_PutsMissingTimestampsLast()
    {
        var older = Row("YU-1901", "Visa", DeletedOn, "Ali");
        var newer = Row("YU-1907", "Invitation", DeletedOn.AddHours(3), "Serdar");
        var missing = Row("YU-1899", "Visa", null, "Merjen");

        var ordered = ApplicationProfileInstanceRecycleBin.FilterAndSort(
            new[] { older, missing, newer },
            query: null,
            ApplicationProfileInstanceRecycleBin.ListSort.DeletedNewest);

        Assert.Equal(new[] { "YU-1907", "YU-1901", "YU-1899" }, ordered.Select(row => row.Number));
    }

    [Fact]
    public void FilterAndSort_SearchMatchesNumberProfileOrPerson()
    {
        var rows = new[]
        {
            Row("YU-1901", "Wiza almak", DeletedOn, "Ali Geldiyew"),
            Row("YU-1907", "Çakylyk Almak", DeletedOn.AddHours(1), "Serdar Özdemir"),
        };

        Assert.Equal(
            new[] { "YU-1907" },
            ApplicationProfileInstanceRecycleBin.FilterAndSort(
                rows, "1907", ApplicationProfileInstanceRecycleBin.ListSort.DeletedNewest)
                .Select(row => row.Number));
        Assert.Equal(
            new[] { "YU-1901" },
            ApplicationProfileInstanceRecycleBin.FilterAndSort(
                rows, "wiza", ApplicationProfileInstanceRecycleBin.ListSort.DeletedNewest)
                .Select(row => row.Number));
        Assert.Equal(
            new[] { "YU-1907" },
            ApplicationProfileInstanceRecycleBin.FilterAndSort(
                rows, "özdemir", ApplicationProfileInstanceRecycleBin.ListSort.DeletedNewest)
                .Select(row => row.Number));
        Assert.Empty(
            ApplicationProfileInstanceRecycleBin.FilterAndSort(
                rows, "missing", ApplicationProfileInstanceRecycleBin.ListSort.DeletedNewest));
    }

    [Fact]
    public void FilterAndSort_CanSortByOldestDeletedAndNumber()
    {
        var rows = new[]
        {
            Row("YU-1907", "Invitation", DeletedOn.AddHours(3), "Serdar"),
            Row("YU-1901", "Visa", DeletedOn, "Ali"),
        };

        Assert.Equal(
            new[] { "YU-1901", "YU-1907" },
            ApplicationProfileInstanceRecycleBin.FilterAndSort(
                rows, null, ApplicationProfileInstanceRecycleBin.ListSort.DeletedOldest)
                .Select(row => row.Number));
        Assert.Equal(
            new[] { "YU-1901", "YU-1907" },
            ApplicationProfileInstanceRecycleBin.FilterAndSort(
                rows, null, ApplicationProfileInstanceRecycleBin.ListSort.NumberAscending)
                .Select(row => row.Number));
        Assert.Equal(
            new[] { "YU-1907", "YU-1901" },
            ApplicationProfileInstanceRecycleBin.FilterAndSort(
                rows, null, ApplicationProfileInstanceRecycleBin.ListSort.NumberDescending)
                .Select(row => row.Number));
    }

    private static ApplicationProfileInstanceRecycleBin.Row Row(
        string number,
        string profile,
        DateTime? deletedOnUtc,
        string person) =>
        new(Guid.NewGuid(), number, profile, deletedOnUtc, new[] { person });
}
