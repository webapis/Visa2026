using System;
using System.Collections.ObjectModel;
using Visa2026.Module.BusinessObjects;
using Visa2026.Module.Services;
using Xunit;

namespace Visa2026.Module.Tests.Services;

public class PersonLinkReviewFamilyMemberAddressTests
{
    private static ApplicationProfileInstance Instance(bool sync = false) => new()
    {
        ID = Guid.NewGuid(),
        ApplicationProfile = new ApplicationProfile
        {
            RequireAddress1 = true,
            SyncPersonSavedDetails = sync,
        },
        Address1DefaultText = "Case default",
        PersonAddress2Notes = new ObservableCollection<ApplicationProfileInstancePersonAddress2Note>(),
        PersonResolvedLinks = new ObservableCollection<ApplicationProfileInstancePersonResolvedLink>(),
    };

    private static Person Sponsor(string? address1) => new()
    {
        ID = Guid.NewGuid(),
        PersonRole = PersonRecordRole.Employee,
        IsEmployee = true,
        Address1Text = address1!,
    };

    private static Person FamilyMember(Person? sponsor, string? address1 = null) => new()
    {
        ID = Guid.NewGuid(),
        PersonRole = PersonRecordRole.FamilyMember,
        SponsoringEmployee = sponsor!,
        Address1Text = address1!,
    };

    private static void AddNote(ApplicationProfileInstance application, Person person, string address1) =>
        application.PersonAddress2Notes.Add(new ApplicationProfileInstancePersonAddress2Note
        {
            PersonId = person.ID,
            Address1Text = address1,
        });

    private static string? Address1(ApplicationProfileInstance application, Person person) =>
        PersonLinkReview.Address1TextNoteLine(null!, application, person, "Address 1").TextValue;

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void FamilyMember_TakesSponsorAddress_OverOwn(bool sync)
    {
        var person = FamilyMember(Sponsor("Sponsor address"), "Own address");

        Assert.Equal("Sponsor address", Address1(Instance(sync), person));
    }

    [Fact]
    public void FamilyMember_PrefersSponsorAddressOnCase_OverSponsorPersonRecord()
    {
        var application = Instance();
        var sponsor = Sponsor("Sponsor address");
        AddNote(application, sponsor, "Sponsor case address");

        Assert.Equal("Sponsor case address", Address1(application, FamilyMember(sponsor)));
    }

    [Fact]
    public void FamilyMember_KeepsAddressSavedOnCase()
    {
        var application = Instance();
        var sponsor = Sponsor("Sponsor address");
        var person = FamilyMember(sponsor);
        AddNote(application, sponsor, "Sponsor case address");
        AddNote(application, person, "Typed by officer");

        Assert.Equal("Typed by officer", Address1(application, person));
    }

    [Fact]
    public void FamilyMember_FallsBack_WhenSponsorHasNoAddress()
    {
        var person = FamilyMember(Sponsor("  "), "Own address");

        Assert.Equal("Own address", Address1(Instance(sync: true), person));
        Assert.Equal("Case default", Address1(Instance(sync: false), person));
        Assert.Equal("Case default", Address1(Instance(), FamilyMember(sponsor: null)));
    }

    [Fact]
    public void Employee_DoesNotUseSponsorAddress()
    {
        var person = Sponsor("Own address");
        person.SponsoringEmployee = Sponsor("Sponsor address");

        Assert.Equal("Own address", Address1(Instance(sync: true), person));
        Assert.Equal("Case default", Address1(Instance(sync: false), person));
    }
}
