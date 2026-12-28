using System.Linq;
using Visa2026.Module.BusinessObjects;
using Visa2026.Module.DatabaseUpdate;
using Visa2026.Module.DatabaseUpdate.LookupCatalogs;
using Visa2026.Module.Services;
using Xunit;

namespace Visa2026.Module.Tests.DatabaseUpdate;

public class ApplicationProfileTenantCatalogPassportChangeTests
{
    [Fact]
    public void Calik_pasport_change_hides_requested_locations_on_case_and_linked_records()
    {
        Assert.True(ApplicationProfileTenantCatalogLoader.TryLoadRows(out var rows));
        var row = rows.Single(r => r.Code == "pasport_change");
        Assert.False(row.RequireBorderZone);
        Assert.False(row.RequireWorkPermitLocation);

        var application = new ApplicationProfileInstance
        {
            ApplicationProfile = new ApplicationProfile
            {
                Code = row.Code,
                ProduceVisa = row.ProduceVisa,
                ProduceWorkPermit = row.ProduceWorkPermit,
                ProduceBorderZone = row.ProduceBorderZone,
                ProduceWorkLocation = row.ProduceWorkLocation,
                RequireBorderZone = row.RequireBorderZone,
                RequireWorkPermitLocation = row.RequireWorkPermitLocation,
            },
        };

        Assert.False(ApplicationProfileConfigurationResolver.ShowCaseRequestedBorderZone(application));
        Assert.False(ApplicationProfileConfigurationResolver.ShowCaseRequestedWorkPermitLocation(application));
        Assert.False(CaseVisaBorderZoneLocationCopy.ShowInLinkReview(application));
        Assert.False(CaseBorderZoneLocationCopy.ShowInLinkReview(application));
        Assert.False(CaseWorkPermitLocationCopy.ShowInLinkReview(application));
    }

    [Fact]
    public void Schema_heal_clears_pasport_change_requested_locations()
    {
        Assert.Contains(
            ApplicationProfileSchemaSql.ClearPassportChangeRequestedLocationsPostgres,
            ApplicationProfileSchemaSql.EnsureTemplateCatalogColumnsPostgresStatements);
        Assert.Contains("'pasport_change'", ApplicationProfileSchemaSql.ClearPassportChangeRequestedLocationsPostgres);
    }
}
