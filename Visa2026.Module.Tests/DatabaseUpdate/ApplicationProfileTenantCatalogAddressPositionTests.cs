using System;
using System.Linq;
using Visa2026.Module.BusinessObjects;
using Visa2026.Module.DatabaseUpdate;
using Visa2026.Module.DatabaseUpdate.LookupCatalogs;
using Visa2026.Module.Services;
using Visa2026.Module.Services.ApplicationPersonRoster;
using Visa2026.Module.Services.ApplicationWorkspace;
using Xunit;

namespace Visa2026.Module.Tests.DatabaseUpdate;

public class ApplicationProfileTenantCatalogAddressPositionTests
{
    [Fact]
    public void Calik_catalog_requires_address1_not_legacy_invitation_stay()
    {
        Assert.True(ApplicationProfileTenantCatalogLoader.TryLoadRows(out var rows));
        Assert.NotEmpty(rows);

        foreach (var row in rows)
        {
            Assert.True(row.RequirePersonPosition, row.Code);
            Assert.False(row.RequireInvitationAddress, row.Code);
            Assert.False(row.RequireInvitationPlace, row.Code);

            var isChangeInvitation =
                string.Equals(row.ProfileCatalogKey, "App_Change_Inv", StringComparison.OrdinalIgnoreCase)
                || string.Equals(row.Code, "change_invitation", StringComparison.OrdinalIgnoreCase);
            var isCancellation = string.Equals(row.ActionFamily, "Cancellation", StringComparison.OrdinalIgnoreCase);
            if (isChangeInvitation || isCancellation)
                Assert.False(row.RequireAddress1, row.Code);
            var isCancelVisa = string.Equals(row.Code, "cancel_visa", StringComparison.OrdinalIgnoreCase);
            if (isCancellation)
                Assert.True(row.RequirePersonAddressOfResidence == isCancelVisa, row.Code);

            ApplicationProfileCalikPersonLastCountSeeds.Apply(row);

            if (isCancellation)
                Assert.True(row.RequirePersonAddressOfResidence == isCancelVisa, row.Code);

            var collectsStay = ApplicationProfileInvitationAddressPolicy.CollectsInvitationStay(
                row.ProfileCatalogKey, row.Code);
            if (collectsStay)
                Assert.True(row.RequireAddress1, row.Code);
            else
                Assert.False(row.RequireAddress1, row.Code);
        }
    }

    [Fact]
    public void Calik_cancel_visa_shows_saved_address1_on_linked_records_only()
    {
        Assert.True(ApplicationProfileTenantCatalogLoader.TryLoadRows(out var rows));
        var row = rows.Single(r => r.Code == "cancel_visa");
        ApplicationProfileCalikPersonLastCountSeeds.Apply(row);

        var application = new ApplicationProfileInstance
        {
            ID = Guid.NewGuid(),
            ApplicationProfile = new ApplicationProfile
            {
                Code = row.Code,
                ActionFamily = ApplicationProfileActionFamily.Cancellation,
                CancelVisas = row.CancelVisas,
                RequireAddress1 = row.RequireAddress1,
                RequireAddress2 = row.RequireAddress2,
                SyncPersonSavedDetails = row.SyncPersonSavedDetails,
#pragma warning disable CS0618
                RequirePersonAddressOfResidence = row.RequirePersonAddressOfResidence,
                PersonAddressOfResidenceMaxCount = row.PersonAddressOfResidenceMaxCount,
#pragma warning restore CS0618
            },
        };
        var person = new Person { ID = Guid.NewGuid(), Address1Text = "Ashgabat, Garashsyzlyk 1" };

        Assert.False(ApplicationProfileConfigurationResolver.ShowAddress1(application));
        Assert.True(ApplicationWorkspaceLinkedRecordsCatalog.IsConfigured(
            application, ApplicationProfileInstancePersonLinkKind.AddressOfResidence));
        var line = Assert.Single(PersonLinkReview.AddressSlotLines(null!, application, person, "Address"));
        Assert.Equal("Ashgabat, Garashsyzlyk 1", line.TextValue);
        Assert.True(ApplicationProfilePersonSavedDetailsSync.ApplyAddress1(application, person, "Mary, Street 5"));
        Assert.Equal("Mary, Street 5", person.Address1Text);
    }

    [Fact]
    public void Schema_heal_keeps_cancel_visa_linked_person_address()
    {
        Assert.Contains(
            ApplicationProfileSchemaSql.ClearCancellationPersonAddressPostgres,
            ApplicationProfileSchemaSql.EnsureTemplateCatalogColumnsPostgresStatements);
        Assert.Contains("<> 'cancel_visa'", ApplicationProfileSchemaSql.ClearCancellationPersonAddressPostgres);
    }

    [Fact]
    public void Mapper_turns_on_address1_for_invitation_stay_not_legacy_fields()
    {
        var issuance = new ApplicationProfile();
        ApplicationProfileFromApplicationTypeMapper.Apply(issuance, new ApplicationType());
        Assert.True(issuance.RequirePersonPosition);

        var invitation = new ApplicationProfile();
        ApplicationProfileFromApplicationTypeMapper.Apply(invitation, new ApplicationType { Name = "App_Inv" });
        Assert.True(invitation.RequireAddress1);
#pragma warning disable CS0618
        Assert.False(invitation.RequireInvitationAddress);
        Assert.False(invitation.RequireInvitationPlace);
#pragma warning restore CS0618

        var changeInvitation = new ApplicationProfile();
        ApplicationProfileFromApplicationTypeMapper.Apply(
            changeInvitation,
            new ApplicationType { Name = "App_Change_Inv", Code = "change_invitation" });
#pragma warning disable CS0618
        Assert.False(changeInvitation.RequireInvitationAddress);
        Assert.False(changeInvitation.RequireInvitationPlace);
#pragma warning restore CS0618
        Assert.True(changeInvitation.RequirePersonPosition);

        var cancellation = new ApplicationProfile();
        ApplicationProfileFromApplicationTypeMapper.Apply(
            cancellation,
            new ApplicationType { Name = "App_Cancel_Visa", ShowVisaIsCancelled = true });
        Assert.Equal(ApplicationProfileActionFamily.Cancellation, cancellation.ActionFamily);
#pragma warning disable CS0618
        Assert.False(cancellation.RequirePersonAddressOfResidence);
#pragma warning restore CS0618
        Assert.True(cancellation.RequirePersonPosition);
    }
}