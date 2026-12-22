using System.Linq;
using Visa2026.Module.DatabaseUpdate;
using Visa2026.Module.DatabaseUpdate.LookupCatalogs;
using Xunit;

namespace Visa2026.Module.Tests.DatabaseUpdate;

public class ApplicationProfileTenantCatalogGetInvitationWpTests
{
    [Fact]
    public void Calik_get_invitation_wp_hides_existing_work_permit_item()
    {
        Assert.True(ApplicationProfileTenantCatalogLoader.TryLoadRows(out var rows));
        var row = rows.Single(r => r.Code == "get_invitation_wp");
        Assert.Equal("App_Inv_And_WP", row.ApplicationTypeName);
        Assert.True(row.ProduceWorkPermit);
        Assert.True(row.ProduceInvitation);
        Assert.True(row.RequireWorkPermitLocation);
        Assert.False(row.RequirePersonWorkPermitItem);
        Assert.False(row.RequirePersonVisa);
        Assert.False(row.RequirePersonInvitationItem);
    }

    [Fact]
    public void Schema_heal_clears_get_invitation_wp_work_permit_item_flag()
    {
        Assert.Contains(
            ApplicationProfileSchemaSql.ClearGetInvitationWpPersonWorkPermitItemPostgres,
            ApplicationProfileSchemaSql.EnsureTemplateCatalogColumnsPostgresStatements);
        Assert.Contains("get_invitation_wp", ApplicationProfileSchemaSql.ClearGetInvitationWpPersonWorkPermitItemPostgres);
        Assert.Contains("RequirePersonWorkPermitItem", ApplicationProfileSchemaSql.ClearGetInvitationWpPersonWorkPermitItemPostgres);
    }
}