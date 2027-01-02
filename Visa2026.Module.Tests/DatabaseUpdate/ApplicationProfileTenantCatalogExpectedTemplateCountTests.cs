using Visa2026.Module.BusinessObjects;
using Visa2026.Module.DatabaseUpdate.LookupCatalogs;
using Xunit;

namespace Visa2026.Module.Tests.DatabaseUpdate;

public class ApplicationProfileTenantCatalogExpectedTemplateCountTests
{
    [Fact]
    public void Calik_catalog_sets_the_known_expected_template_counts()
    {
        Assert.True(ApplicationProfileTenantCatalogLoader.TryLoadRows(out var rows));
        Assert.Equal(1, Assert.Single(rows, row => row.Code == "seretmezlik").ExpectedTemplateCount);
        Assert.Equal(4, Assert.Single(rows, row => row.Code == "get_invitation").ExpectedTemplateCount);
        Assert.Equal(8, Assert.Single(rows, row => row.Code == "get_invitation_wp").ExpectedTemplateCount);
        foreach (var code in new[]
                 {
                     "cancel_invitation",
                     "cancel_invitation_wp",
                     "cancel_borderzone",
                     "cancel_application",
                     "cancel_visa",
                     "cancel_visa_wp",
                     "cancel_workpermit",
                     "change_invitation",
                 })
        {
            Assert.Equal(2, Assert.Single(rows, row => row.Code == code).ExpectedTemplateCount);
        }

        Assert.All(
            rows.Where(row =>
                row.Code is not (
                    "seretmezlik"
                    or "get_invitation"
                    or "get_invitation_wp"
                    or "cancel_invitation"
                    or "cancel_invitation_wp"
                    or "cancel_borderzone"
                    or "cancel_application"
                    or "cancel_visa"
                    or "cancel_visa_wp"
                    or "cancel_workpermit"
                    or "change_invitation")),
            row => Assert.Null(row.ExpectedTemplateCount));
    }

    [Fact]
    public void FromProfile_keeps_expected_template_count()
    {
        var profile = new ApplicationProfile
        {
            Code = "seretmezlik",
            Name = "Seretmezlik",
            ExpectedTemplateCount = 1,
        };

        var row = ApplicationProfileTenantCatalogRow.FromProfile(profile, "App_Seretmezlik", string.Empty);

        Assert.Equal(1, row.ExpectedTemplateCount);
    }
}