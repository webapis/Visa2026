using Visa2026.Module.Services.WordReports;
using Xunit;

namespace Visa2026.Module.Tests.Services;

public class ApplicationReportPackageCatalogSortHelperTests
{
    [Fact]
    public void Newest_first_orders_by_CreatedOnUtc_descending()
    {
        var a = Entry("B", new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));
        var b = Entry("A", new DateTime(2026, 9, 1, 0, 0, 0, DateTimeKind.Utc));
        var sorted = ApplicationReportPackageCatalogSortHelper.Sort(
            [a, b],
            ApplicationReportPackageCatalogSort.NewestFirst);

        Assert.Equal(["A", "B"], sorted.Select(e => e.DisplayName).ToArray());
    }

    [Fact]
    public void Name_asc_is_case_insensitive()
    {
        var a = Entry("beta", new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));
        var b = Entry("Alpha", new DateTime(2026, 9, 1, 0, 0, 0, DateTimeKind.Utc));
        var sorted = ApplicationReportPackageCatalogSortHelper.Sort(
            [a, b],
            ApplicationReportPackageCatalogSort.NameAsc);

        Assert.Equal(["Alpha", "beta"], sorted.Select(e => e.DisplayName).ToArray());
    }

    [Fact]
    public void Fresh_clone_names_pin_above_the_chosen_sort()
    {
        var olderClone = Entry("List_Cloned", new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));
        var newest = Entry("Newest", new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc));
        var sorted = ApplicationReportPackageCatalogSortHelper.PinFreshClones(
            ApplicationReportPackageCatalogSortHelper.Sort(
                [newest, olderClone],
                ApplicationReportPackageCatalogSort.NewestFirst));

        Assert.Equal(["List_Cloned", "Newest"], sorted.Select(e => e.DisplayName).ToArray());
    }

    [Fact]
    public void WithFreshCloneName_appends_marker_once()
    {
        Assert.Equal("List_Cloned", ApplicationReportPackageCatalogSortHelper.WithFreshCloneName("List"));
        Assert.Equal("List_cloned", ApplicationReportPackageCatalogSortHelper.WithFreshCloneName("List_cloned"));
        Assert.False(ApplicationReportPackageCatalogSortHelper.IsFreshCloneName("List"));
        Assert.True(ApplicationReportPackageCatalogSortHelper.IsFreshCloneName("List_Cloned_2"));
    }

    private static ApplicationWordReportPackageCatalogEntry Entry(string name, DateTime created) =>
        new()
        {
            EntryKey = name,
            DisplayName = name,
            Kind = ApplicationWordReportPackageEntryKind.UserWord,
            Readiness = ApplicationWordReportPackageReadinessLevel.Ready,
            CreatedOnUtc = created,
        };
}