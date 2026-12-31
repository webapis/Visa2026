using System;
using System.Collections.ObjectModel;
using System.Linq;
using Visa2026.Module.BusinessObjects;
using Visa2026.Module.DatabaseUpdate.LookupCatalogs;
using Visa2026.Module.Services;
using Visa2026.Module.Services.ApplicationPersonRoster;
using Xunit;

namespace Visa2026.Module.Tests.Services;

public class ApplicationProfilePersonSavedDetailsSyncTests
{
    private static ApplicationProfileInstance Instance(bool sync, bool requireAddress1 = true, string? defaultText = null)
    {
        var profile = new ApplicationProfile
        {
            RequireAddress1 = requireAddress1,
            SyncPersonSavedDetails = sync,
#pragma warning disable CS0618
            // Legacy person-address flag defaults on; off here so "no Address 1 slot" is really off.
            RequirePersonAddressOfResidence = requireAddress1,
#pragma warning restore CS0618
        };
        return new ApplicationProfileInstance
        {
            ID = Guid.NewGuid(),
            ApplicationProfile = profile,
            Address1DefaultText = defaultText,
            PersonAddress2Notes = new ObservableCollection<ApplicationProfileInstancePersonAddress2Note>(),
            PersonResolvedLinks = new ObservableCollection<ApplicationProfileInstancePersonResolvedLink>(),
        };
    }

    [Fact]
    public void IsEnabled_NeedsFlagAndAddress1Slot()
    {
        Assert.True(ApplicationProfilePersonSavedDetailsSync.IsAddress1Enabled(Instance(sync: true)));
        Assert.False(ApplicationProfilePersonSavedDetailsSync.IsAddress1Enabled(Instance(sync: false)));
        Assert.False(ApplicationProfilePersonSavedDetailsSync.IsAddress1Enabled(Instance(sync: true, requireAddress1: false)));
        Assert.False(ApplicationProfilePersonSavedDetailsSync.IsAddress1Enabled((ApplicationProfileInstance?)null));
    }

    [Fact]
    public void Autofill_UsesPersonAddress_ThenProfileDefault_WhenSyncOn()
    {
        var application = Instance(sync: true, defaultText: "Profile default");
        var person = new Person { ID = Guid.NewGuid(), Address1Text = "Ashgabat, Garashsyzlyk 1" };

        var line = PersonLinkReview.Address1TextNoteLine(null!, application, person, "Address 1");
        Assert.Equal("Ashgabat, Garashsyzlyk 1", line.TextValue);

        person.Address1Text = null;
        line = PersonLinkReview.Address1TextNoteLine(null!, application, person, "Address 1");
        Assert.Equal("Profile default", line.TextValue);
    }

    [Fact]
    public void Autofill_IgnoresPersonAddress_WhenSyncOff()
    {
        var application = Instance(sync: false, defaultText: "Profile default");
        var person = new Person { ID = Guid.NewGuid(), Address1Text = "Ashgabat, Garashsyzlyk 1" };

        var line = PersonLinkReview.Address1TextNoteLine(null!, application, person, "Address 1");
        Assert.Equal("Profile default", line.TextValue);
    }

    [Fact]
    public void Autofill_PrefersCaseNote_OverPersonAddress()
    {
        var application = Instance(sync: true);
        var person = new Person { ID = Guid.NewGuid(), Address1Text = "Person address" };
        application.PersonAddress2Notes.Add(new ApplicationProfileInstancePersonAddress2Note
        {
            PersonId = person.ID,
            Address1Text = "Case address",
        });

        var line = PersonLinkReview.Address1TextNoteLine(null!, application, person, "Address 1");
        Assert.Equal("Case address", line.TextValue);
    }

    [Fact]
    public void ApplyToPerson_StoresNormalizedAddress_WhenSyncOn()
    {
        var application = Instance(sync: true);
        var person = new Person();

        Assert.True(ApplicationProfilePersonSavedDetailsSync.ApplyAddress1(application, person, "  Ashgabat,   Street 5 "));
        Assert.Equal("Ashgabat, Street 5", person.Address1Text);

        Assert.False(ApplicationProfilePersonSavedDetailsSync.ApplyAddress1(application, person, "Ashgabat, Street 5"));
    }

    [Fact]
    public void ApplyToPerson_KeepsPersonAddress_WhenDialogCleared()
    {
        var application = Instance(sync: true);
        var person = new Person { Address1Text = "Saved address" };

        Assert.False(ApplicationProfilePersonSavedDetailsSync.ApplyAddress1(application, person, string.Empty));
        Assert.False(ApplicationProfilePersonSavedDetailsSync.ApplyAddress1(application, person, null));
        Assert.Equal("Saved address", person.Address1Text);
    }

    [Fact]
    public void ApplyToPerson_DoesNothing_WhenSyncOff()
    {
        var application = Instance(sync: false);
        var person = new Person();

        Assert.False(ApplicationProfilePersonSavedDetailsSync.ApplyAddress1(application, person, "Somewhere"));
        Assert.Null(person.Address1Text);
    }

    [Theory]
    [InlineData(ApplicationProfileInstancePersonRequestedLocationKind.WorkPermit)]
    [InlineData(ApplicationProfileInstancePersonRequestedLocationKind.BorderZone)]
    public void Location_StoresOnPerson_AndResolvesForAutofill_WhenSyncOn(
        ApplicationProfileInstancePersonRequestedLocationKind kind)
    {
        var application = Instance(sync: true);
        var person = new Person();

        Assert.Null(ApplicationProfilePersonSavedDetailsSync.ResolveLocation(application, person, kind));
        Assert.True(ApplicationProfilePersonSavedDetailsSync.ApplyLocation(application, person, kind, " Lebap, Mary "));
        Assert.Equal("Lebap, Mary", ApplicationProfilePersonSavedDetailsSync.ResolveLocation(application, person, kind));
        Assert.False(ApplicationProfilePersonSavedDetailsSync.ApplyLocation(application, person, kind, "Lebap, Mary"));
    }

    [Fact]
    public void Location_KindsAreStoredSeparately()
    {
        var application = Instance(sync: true);
        var person = new Person();

        ApplicationProfilePersonSavedDetailsSync.ApplyLocation(
            application, person, ApplicationProfileInstancePersonRequestedLocationKind.WorkPermit, "Ashgabat");
        ApplicationProfilePersonSavedDetailsSync.ApplyLocation(
            application, person, ApplicationProfileInstancePersonRequestedLocationKind.BorderZone, "Serhetabat");

        Assert.Equal("Ashgabat", person.WorkPermitLocationText);
        Assert.Equal("Serhetabat", person.BorderZoneLocationText);
    }

    [Fact]
    public void Location_KeepsPersonValue_WhenDialogCleared_OrSyncOff()
    {
        var on = Instance(sync: true);
        var person = new Person { WorkPermitLocationText = "Saved" };
        var kind = ApplicationProfileInstancePersonRequestedLocationKind.WorkPermit;

        Assert.False(ApplicationProfilePersonSavedDetailsSync.ApplyLocation(on, person, kind, null));
        Assert.False(ApplicationProfilePersonSavedDetailsSync.ApplyLocation(on, person, kind, "—"));
        Assert.Equal("Saved", person.WorkPermitLocationText);

        var off = Instance(sync: false);
        Assert.False(ApplicationProfilePersonSavedDetailsSync.ApplyLocation(off, person, kind, "Other"));
        Assert.Null(ApplicationProfilePersonSavedDetailsSync.ResolveLocation(off, person, kind));
        Assert.Equal("Saved", person.WorkPermitLocationText);
    }

    [Fact]
    public void Location_Sync_DoesNotNeedAnAddressSlot()
    {
        var application = Instance(sync: true, requireAddress1: false);
        var person = new Person();

        Assert.True(ApplicationProfilePersonSavedDetailsSync.ApplyLocation(
            application, person, ApplicationProfileInstancePersonRequestedLocationKind.BorderZone, "Serhetabat"));
    }

    [Fact]
    public void TenantCatalog_EnablesSync_OnlyForVisaExtensionCancelVisaAndChangeInvitationProfiles()
    {
        Assert.True(ApplicationProfileTenantCatalogLoader.TryLoadRows(out var rows));
        var on = rows.Where(r => r.SyncPersonSavedDetails).Select(r => r.Code).OrderBy(c => c).ToArray();
        Assert.Equal(
            new[] { "cancel_visa", "change_invitation", "extend_visa_wp", "visa_ext", "visa_ext_according_to_wp", "visa_ext_fm" },
            on);
    }
}
