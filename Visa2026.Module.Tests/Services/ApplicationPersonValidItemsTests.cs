using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Reflection;
using Visa2026.Module.BusinessObjects;
using Visa2026.Module.Services;
using Visa2026.Module.Services.ApplicationPersonRoster;
using Visa2026.Module.Services.MigrationImport;
using Xunit;

namespace Visa2026.Module.Tests.Services;

public class ApplicationProfileInstancePersonValidItemsTests
{
    private static readonly DateTime Today = DateTime.Today;

    [Fact]
    public void CanLinkPassport_TrueWhenExpired()
    {
        var passport = new Passport { ExpirationDate = Today.AddDays(-1) };

        Assert.True(ApplicationProfileInstancePersonValidItems.CanLinkPassport(passport));
    }

    [Fact]
    public void CanLinkPassport_TrueWhenExpiresToday()
    {
        var passport = new Passport { ExpirationDate = Today };

        Assert.True(ApplicationProfileInstancePersonValidItems.CanLinkPassport(passport));
    }

    [Fact]
    public void ResolvePassport_PicksLatestByIssueDateEvenIfExpired()
    {
        var person = new Person();
        var expiredCurrent = new Passport
        {
            ID = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
            Person = person,
            IssueDate = Today.AddMonths(-1),
            ExpirationDate = Today.AddDays(-1),
        };
        var olderValid = new Passport
        {
            ID = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"),
            Person = person,
            IssueDate = Today.AddYears(-2),
            ExpirationDate = Today.AddYears(1),
        };
        person.Passports.Add(expiredCurrent);
        person.Passports.Add(olderValid);

        var resolved = ApplicationProfileInstancePersonValidItems.ResolvePassport(person);

        Assert.Same(expiredCurrent, resolved);
    }

    [Fact]
    public void ResolvePassports_TakesLastTwoByIssueDateIncludingExpired()
    {
        var person = new Person();
        var newestExpired = new Passport
        {
            ID = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
            Person = person,
            IssueDate = Today.AddMonths(-1),
            ExpirationDate = Today.AddDays(-1),
        };
        var previous = new Passport
        {
            ID = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"),
            Person = person,
            IssueDate = Today.AddYears(-2),
            ExpirationDate = Today.AddYears(-1),
        };
        var oldest = new Passport
        {
            ID = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc"),
            Person = person,
            IssueDate = Today.AddYears(-5),
            ExpirationDate = Today.AddYears(-3),
        };
        person.Passports.Add(newestExpired);
        person.Passports.Add(previous);
        person.Passports.Add(oldest);

        var resolved = ApplicationProfileInstancePersonValidItems.ResolvePassports(person, 2);

        Assert.Equal(2, resolved.Count);
        Assert.Same(newestExpired, resolved[0]);
        Assert.Same(previous, resolved[1]);
    }

    [Fact]
    public void CanLinkVisa_FalseWhenExpiredCancelledOrChanged_AllowsNotYetStarted()
    {
        Assert.False(ApplicationProfileInstancePersonValidItems.CanLinkVisa(CreateVisa(
            start: Today.AddDays(-10),
            expiration: Today.AddDays(-1))));
        Assert.False(ApplicationProfileInstancePersonValidItems.CanLinkVisa(CreateVisa(
            start: Today.AddDays(-10),
            expiration: Today.AddYears(1),
            cancelled: true)));
        Assert.False(ApplicationProfileInstancePersonValidItems.CanLinkVisa(CreateVisa(
            start: Today.AddDays(-10),
            expiration: Today.AddYears(1),
            changed: true)));
        Assert.True(ApplicationProfileInstancePersonValidItems.CanLinkVisa(CreateVisa(
            start: Today.AddDays(5),
            expiration: Today.AddYears(1))));
    }

    [Fact]
    public void ResolveVisa_SkipsExpiredAndPicksValid()
    {
        var person = new Person();
        var passport = new Passport
        {
            Person = person,
            IssueDate = Today.AddYears(-1),
            ExpirationDate = Today.AddYears(1),
            Visas = new ObservableCollection<Visa>(),
        };
        person.Passports.Add(passport);

        var expired = CreateVisa(Today.AddDays(-20), Today.AddDays(-1));
        expired.ID = Guid.Parse("11111111-1111-1111-1111-111111111111");
        expired.Passport = passport;
        var valid = CreateVisa(Today.AddDays(-30), Today.AddYears(1));
        valid.ID = Guid.Parse("22222222-2222-2222-2222-222222222222");
        valid.Passport = passport;
        passport.Visas.Add(expired);
        passport.Visas.Add(valid);

        var resolved = ApplicationProfileInstancePersonValidItems.ResolveVisa(person);

        Assert.Same(valid, resolved);
    }

    [Fact]
    public void ResolveVisas_IncludeExpired_KeepsLatestExpiredVisa()
    {
        var person = new Person();
        var passport = new Passport
        {
            Person = person,
            Visas = new ObservableCollection<Visa>(),
        };
        person.Passports.Add(passport);
        var expired = CreateVisa(Today.AddDays(-20), Today.AddDays(-1));
        expired.ID = Guid.Parse("11111111-1111-1111-1111-111111111111");
        expired.Passport = passport;
        passport.Visas.Add(expired);

        Assert.Empty(ApplicationProfileInstancePersonValidItems.ResolveVisas(person, 1));

        var resolved = ApplicationProfileInstancePersonValidItems.ResolveVisas(person, 1, includeExpired: true);
        Assert.Same(expired, Assert.Single(resolved));
    }

    [Fact]
    public void CanAutoLink_CaklykAlmakAllowsExpiredVisa()
    {
        var expired = CreateVisa(Today.AddDays(-20), Today.AddDays(-1));
        var invitation = new ApplicationProfileInstance
        {
            ApplicationProfile = new ApplicationProfile { Code = "get_invitation" },
        };

        Assert.True(ApplicationProfileInstancePersonValidItems.CanAutoLink(
            invitation,
            ApplicationProfileInstancePersonLinkKind.Visa,
            expired));
        Assert.False(ApplicationProfileInstancePersonValidItems.CanAutoLink(
            new ApplicationProfileInstance(),
            ApplicationProfileInstancePersonLinkKind.Visa,
            expired));
    }

    [Fact]
    public void CanLinkMedicalRecord_FalseWhenExpired()
    {
        var record = new MedicalRecord { IssueDate = Today.AddYears(-1) };
        SetProtectedDate(record, nameof(MedicalRecord.ExpirationDate), Today.AddDays(-1));

        Assert.False(ApplicationProfileInstancePersonValidItems.CanLinkMedicalRecord(record));
    }

    [Fact]
    public void ResolveMedical_PicksLatestNonExpired()
    {
        var person = new Person();
        var expired = new MedicalRecord
        {
            ID = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc"),
            Person = person,
            IssueDate = Today.AddMonths(-1),
        };
        SetProtectedDate(expired, nameof(MedicalRecord.ExpirationDate), Today.AddDays(-1));
        var valid = new MedicalRecord
        {
            ID = Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd"),
            Person = person,
            IssueDate = Today.AddYears(-1),
        };
        SetProtectedDate(valid, nameof(MedicalRecord.ExpirationDate), Today.AddYears(1));
        person.MedicalRecords.Add(expired);
        person.MedicalRecords.Add(valid);

        var resolved = ApplicationProfileInstancePersonValidItems.ResolveMedical(person);

        Assert.Same(valid, resolved);
    }

    [Fact]
    public void CanLinkInvitationItem_FalseWhenExpiredCancelledChangedOrUsed()
    {
        var invitation = new Invitation
        {
            IssuedDate = Today.AddMonths(-1),
            ExpirationDate = Today.AddDays(-1),
        };
        Assert.False(ApplicationProfileInstancePersonValidItems.CanLinkInvitationItem(
            new InvitationItem { Invitation = invitation }));

        var live = new Invitation
        {
            IssuedDate = Today.AddMonths(-1),
            ExpirationDate = Today.AddMonths(1),
        };
        Assert.False(ApplicationProfileInstancePersonValidItems.CanLinkInvitationItem(
            WithCompletedFamily(new InvitationItem { Invitation = live }, ApplicationProfileActionFamily.Cancellation)));
        Assert.False(ApplicationProfileInstancePersonValidItems.CanLinkInvitationItem(
            WithCompletedFamily(new InvitationItem { Invitation = live }, ApplicationProfileActionFamily.Change)));
        Assert.False(ApplicationProfileInstancePersonValidItems.CanLinkInvitationItem(
            new InvitationItem { Invitation = live, IssuedVisa = new Visa() }));
        Assert.True(ApplicationProfileInstancePersonValidItems.CanLinkInvitationItem(
            new InvitationItem { Invitation = live }));
    }


    [Fact]
    public void CanLinkInvitationItem_AllowChangedAsSource_TrueWhenChangedNotCancelledOrUsed()
    {
        var live = new Invitation
        {
            IssuedDate = Today.AddMonths(-1),
            ExpirationDate = Today.AddMonths(1),
        };
        var changed = WithCompletedFamily(new InvitationItem { Invitation = live }, ApplicationProfileActionFamily.Change);
        Assert.True(IssuedDocumentLifecycle.IsChanged(changed));
        Assert.False(ApplicationProfileInstancePersonValidItems.CanLinkInvitationItem(changed));
        Assert.True(ApplicationProfileInstancePersonValidItems.CanLinkInvitationItem(
            changed, allowChangedAsSource: true));
    }

    [Fact]
    public void AllowsChangedInvitationAsLinkSource_TrueForChangeInvitationProfile()
    {
        Assert.True(ApplicationProfileInstancePersonValidItems.AllowsChangedInvitationAsLinkSource(
            new ApplicationProfileInstance
            {
                ApplicationProfile = new ApplicationProfile { Code = "change_invitation" },
            }));
        Assert.True(ApplicationProfileInstancePersonValidItems.AllowsChangedInvitationAsLinkSource(
            new ApplicationProfileInstance
            {
                ApplicationProfile = new ApplicationProfile { ChangeInvitations = true, Code = "other" },
            }));
        Assert.False(ApplicationProfileInstancePersonValidItems.AllowsChangedInvitationAsLinkSource(
            new ApplicationProfileInstance
            {
                ApplicationProfile = new ApplicationProfile { Code = "get_invitation" },
            }));
    }

    [Fact]
    public void InvitationChoices_ChangedStaysActiveWhenAllowChangedAsSource()
    {
        var live = new Invitation
        {
            IssuedDate = Today.AddMonths(-1),
            ExpirationDate = Today.AddMonths(1),
        };
        var changed = WithCompletedFamily(
            new InvitationItem
            {
                ID = Guid.Parse("eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee"),
                InvitationItemName = "Changed source",
                Invitation = live,
            },
            ApplicationProfileActionFamily.Change);

        var hidden = PersonLinkReview.InvitationChoices(new[] { changed });
        Assert.False(hidden.Single().Active);

        var shown = PersonLinkReview.InvitationChoices(new[] { changed }, allowChangedAsSource: true);
        Assert.True(shown.Single().Active);

        var changeCase = new ApplicationProfileInstance
        {
            ApplicationProfile = new ApplicationProfile { Code = "change_invitation" },
        };
        Assert.True(ApplicationProfileInstancePersonValidItems.CanAutoLink(
            changeCase,
            ApplicationProfileInstancePersonLinkKind.InvitationItem,
            changed));
        Assert.False(ApplicationProfileInstancePersonValidItems.CanAutoLink(
            new ApplicationProfileInstance
            {
                ApplicationProfile = new ApplicationProfile { Code = "get_invitation" },
            },
            ApplicationProfileInstancePersonLinkKind.InvitationItem,
            changed));
    }
    [Fact]
    public void CanLinkWorkPermitItem_FalseWhenExpiredOrCancelled()
    {
        Assert.False(ApplicationProfileInstancePersonValidItems.CanLinkWorkPermitItem(new WorkPermitItem
        {
            StartDate = Today.AddMonths(-6),
            ExpirationDate = Today.AddDays(-1),
        }));
        Assert.False(ApplicationProfileInstancePersonValidItems.CanLinkWorkPermitItem(
            WithCompletedFamily(new WorkPermitItem
            {
                StartDate = Today.AddMonths(-6),
                ExpirationDate = Today.AddYears(1),
            }, ApplicationProfileActionFamily.Cancellation)));
        Assert.True(ApplicationProfileInstancePersonValidItems.CanLinkWorkPermitItem(new WorkPermitItem
        {
            StartDate = Today.AddMonths(-6),
            ExpirationDate = Today.AddYears(1),
        }));
    }

    [Fact]
    public void ActiveWorkPermitChoices_ListsEveryActivePermit_NewestStartFirst()
    {
        WorkPermitItem Permit(string number, DateTime start, DateTime expiration, string id) =>
            new()
            {
                ID = Guid.Parse(id),
                WorkPermitNumber = number,
                StartDate = start,
                ExpirationDate = expiration,
            };

        var newest = Permit("1377/6", Today.AddMonths(-1), Today.AddYears(1), "22222222-2222-2222-2222-222222222222");
        var middle = Permit("900/1", Today.AddMonths(-8), Today.AddMonths(6), "44444444-4444-4444-4444-444444444444");
        var third = Permit("100/2", Today.AddYears(-1), Today.AddMonths(4), "55555555-5555-5555-5555-555555555555");
        var older = Permit("451/14", Today.AddYears(-2), Today.AddMonths(2), "33333333-3333-3333-3333-333333333333");
        var expired = Permit("1/1", Today.AddYears(-3), Today.AddDays(-1), "11111111-1111-1111-1111-111111111111");
        var cancelled = WithCompletedFamily(
            Permit("2/2", Today.AddMonths(-3), Today.AddYears(1), "66666666-6666-6666-6666-666666666666"),
            ApplicationProfileActionFamily.Cancellation);
        var changed = WithCompletedFamily(
            Permit("3/3", Today.AddMonths(-2), Today.AddYears(1), "77777777-7777-7777-7777-777777777777"),
            ApplicationProfileActionFamily.Change);

        var items = new[] { older, expired, newest, cancelled, middle, changed, third };
        var all = PersonLinkReview.WorkPermitChoices(items);
        Assert.Equal(7, all.Count);
        Assert.False(all.Single(choice => choice.ObjectId == expired.ID).Active);
        Assert.False(all.Single(choice => choice.ObjectId == cancelled.ID).Active);
        Assert.False(all.Single(choice => choice.ObjectId == changed.ID).Active);
        Assert.True(all.Single(choice => choice.ObjectId == newest.ID).Active);

        var manual = new PersonLinkReviewLine
        {
            Kind = ApplicationProfileInstancePersonLinkKind.WorkPermitItem,
            ObjectId = newest.ID,
            Choices = all,
        };
        Assert.Equal(4, PersonLinkReview.ChoicesForManualPick(manual, activeOnly: true).Count);
        Assert.Equal(7, PersonLinkReview.ChoicesForManualPick(manual, activeOnly: false).Count);

        var pinnedExpired = new PersonLinkReviewLine
        {
            Kind = ApplicationProfileInstancePersonLinkKind.WorkPermitItem,
            ObjectId = expired.ID,
            Choices = all,
        };
        var pinnedShown = PersonLinkReview.ChoicesForManualPick(pinnedExpired, activeOnly: true);
        Assert.Equal(5, pinnedShown.Count);
        Assert.Contains(pinnedShown, choice => choice.ObjectId == expired.ID);

        var choices = PersonLinkReview.ActiveWorkPermitChoices(items);

        Assert.Equal(4, choices.Count);
        Assert.Equal(
            new[] { newest.ID, middle.ID, third.ID, older.ID },
            choices.Select(choice => choice.ObjectId));
        Assert.Equal(
            string.Join(", ", new[]
            {
                "1377/6",
                newest.StartDate.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture),
                newest.ExpirationDate.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture),
            }),
            choices[0].Label);
    }

    [Fact]
    public void FindChoiceLine_UsesWorkPermitSlot()
    {
        var first = new PersonLinkReviewLine
        {
            Kind = ApplicationProfileInstancePersonLinkKind.WorkPermitItem,
            SlotIndex = 1,
        };
        var second = new PersonLinkReviewLine
        {
            Kind = ApplicationProfileInstancePersonLinkKind.WorkPermitItem,
            SlotIndex = 2,
        };
        var request = new PersonLinkReviewChoiceRequest(
            ApplicationProfileInstancePersonLinkKind.WorkPermitItem,
            Guid.NewGuid(),
            slotIndex: 2);

        Assert.Same(second, PersonLinkReview.FindChoiceLine(new[] { first, second }, request));
    }

    [Fact]
    public void PassportChoices_ActiveOnlyHidesExpired()
    {
        var live = new Passport
        {
            ID = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
            PassportNumber = "U1",
            IssueDate = Today.AddYears(-1),
            ExpirationDate = Today.AddYears(5),
        };
        var expired = new Passport
        {
            ID = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"),
            PassportNumber = "U2",
            IssueDate = Today.AddYears(-10),
            ExpirationDate = Today.AddDays(-1),
        };

        var choices = PersonLinkReview.PassportChoices(new[] { expired, live });
        Assert.True(choices.Single(c => c.ObjectId == live.ID).Active);
        Assert.False(choices.Single(c => c.ObjectId == expired.ID).Active);

        var line = new PersonLinkReviewLine
        {
            Kind = ApplicationProfileInstancePersonLinkKind.Passport,
            ObjectId = live.ID,
            Choices = choices,
        };
        Assert.Equal(1, PersonLinkReview.ChoicesForManualPick(line, activeOnly: true).Count);
        Assert.Equal(2, PersonLinkReview.ChoicesForManualPick(line, activeOnly: false).Count);
    }

    [Fact]
    public void VisaChoices_ActiveOnlyOff_ListsExpired_AndApplyChoicePinsExpired()
    {
        var live = CreateVisa(Today.AddMonths(-2), Today.AddMonths(6));
        live.ID = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaa01");
        live.VisaNumber = "A-LIVE";
        var expired = CreateVisa(Today.AddYears(-1), Today.AddDays(-1));
        expired.ID = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbb02");
        expired.VisaNumber = "A-EXPIRED";

        var choices = PersonLinkReview.VisaChoices(new[] { expired, live });
        Assert.Equal(2, choices.Count);
        Assert.True(choices.Single(c => c.ObjectId == live.ID).Active);
        Assert.False(choices.Single(c => c.ObjectId == expired.ID).Active);

        var emptyPick = new PersonLinkReviewLine
        {
            Kind = ApplicationProfileInstancePersonLinkKind.Visa,
            ObjectId = Guid.Empty,
            Choices = choices,
        };
        Assert.Equal(1, PersonLinkReview.ChoicesForManualPick(emptyPick, activeOnly: true).Count);
        Assert.Equal(2, PersonLinkReview.ChoicesForManualPick(emptyPick, activeOnly: false).Count);
        Assert.Contains(
            PersonLinkReview.ChoicesForManualPick(emptyPick, activeOnly: false),
            choice => choice.ObjectId == expired.ID);

        // Exceptional path: Active only off → officer picks expired → Join uses ApplyChoice ObjectId.
        PersonLinkReview.ApplyChoice(emptyPick, expired.ID);
        Assert.Equal(expired.ID, emptyPick.ObjectId);
        Assert.Contains("A-EXPIRED", emptyPick.Summary, StringComparison.Ordinal);

        var pinnedExpired = new PersonLinkReviewLine
        {
            Kind = ApplicationProfileInstancePersonLinkKind.Visa,
            ObjectId = expired.ID,
            Choices = choices,
        };
        var withPin = PersonLinkReview.ChoicesForManualPick(pinnedExpired, activeOnly: true);
        Assert.Equal(2, withPin.Count);
        Assert.Contains(withPin, choice => choice.ObjectId == expired.ID);

        Assert.False(ApplicationProfileInstancePersonValidItems.CanAutoLink(
            new ApplicationProfileInstance
            {
                ApplicationProfile = new ApplicationProfile { Code = "extend_visa_wp" },
            },
            ApplicationProfileInstancePersonLinkKind.Visa,
            expired));
    }

    [Fact]
    public void InvitationChoices_ActiveUsesLinkableRule()
    {
        var live = new InvitationItem
        {
            ID = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc"),
            InvitationItemName = "Live invitation",
            Invitation = new Invitation
            {
                IssuedDate = Today.AddMonths(-1),
                ExpirationDate = Today.AddMonths(6),
            },
        };
        var expired = new InvitationItem
        {
            ID = Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd"),
            InvitationItemName = "Expired invitation",
            Invitation = new Invitation
            {
                IssuedDate = Today.AddYears(-1),
                ExpirationDate = Today.AddDays(-1),
            },
        };

        var choices = PersonLinkReview.InvitationChoices(new[] { expired, live });
        Assert.True(choices.Single(c => c.ObjectId == live.ID).Active);
        Assert.False(choices.Single(c => c.ObjectId == expired.ID).Active);

        var educationLine = new PersonLinkReviewLine
        {
            Kind = ApplicationProfileInstancePersonLinkKind.Education,
            ObjectId = Guid.NewGuid(),
            Choices = new[]
            {
                new PersonLinkReviewChoice { ObjectId = Guid.NewGuid(), Label = "A", Active = true },
                new PersonLinkReviewChoice { ObjectId = Guid.NewGuid(), Label = "B", Active = false },
            },
        };
        Assert.Equal(2, PersonLinkReview.ChoicesForManualPick(educationLine, activeOnly: true).Count);
        Assert.False(PersonLinkReview.ManualActiveFilterApplies(educationLine));
        Assert.True(PersonLinkReview.ManualActiveFilterApplies(new PersonLinkReviewLine
        {
            Kind = ApplicationProfileInstancePersonLinkKind.InvitationItem,
        }));
    }

    [Fact]
    public void ResolveVisas_TakesLastTwoValidSkipsExpiredAndCancelled()
    {
        var person = new Person();
        var passport = new Passport { Person = person };
        person.Passports.Add(passport);
        var newestExpired = CreateVisa(Today.AddMonths(-1), Today.AddDays(-1));
        newestExpired.ID = Guid.Parse("11111111-1111-1111-1111-111111111111");
        passport.Visas.Add(newestExpired);
        var validNewer = CreateVisa(Today.AddMonths(-4), Today.AddMonths(8));
        validNewer.ID = Guid.Parse("22222222-2222-2222-2222-222222222222");
        passport.Visas.Add(validNewer);
        var validOlder = CreateVisa(Today.AddMonths(-10), Today.AddMonths(2));
        validOlder.ID = Guid.Parse("33333333-3333-3333-3333-333333333333");
        passport.Visas.Add(validOlder);
        var cancelled = CreateVisa(Today.AddMonths(-2), Today.AddYears(1), cancelled: true);
        cancelled.ID = Guid.Parse("44444444-4444-4444-4444-444444444444");
        passport.Visas.Add(cancelled);

        var resolved = ApplicationProfileInstancePersonValidItems.ResolveVisas(person, 2);

        Assert.Equal(2, resolved.Count);
        Assert.Same(validNewer, resolved[0]);
        Assert.Same(validOlder, resolved[1]);
    }

    [Fact]
    public void ResolveVisas_IncludesNotYetStartedAmongLastN()
    {
        var person = new Person();
        var passport = new Passport { Person = person };
        person.Passports.Add(passport);
        var current = CreateVisa(Today.AddMonths(-4), Today.AddMonths(1));
        current.ID = Guid.Parse("22222222-2222-2222-2222-222222222221");
        current.VisaNumber = "A1675723";
        passport.Visas.Add(current);
        var next = CreateVisa(Today.AddDays(20), Today.AddMonths(8));
        next.ID = Guid.Parse("22222222-2222-2222-2222-222222222222");
        next.VisaNumber = "A1734741";
        passport.Visas.Add(next);

        var resolved = ApplicationProfileInstancePersonValidItems.ResolveVisas(person, 2);
        Assert.Equal(2, resolved.Count);
        Assert.Contains(resolved, v => v.VisaNumber == "A1734741");
        Assert.Contains(resolved, v => v.VisaNumber == "A1675723");
    }

    [Fact]
    public void CanAutoLink_AllowsIssuedVisaThatHasNotStarted()
    {
        var next = CreateVisa(Today.AddDays(20), Today.AddMonths(8));

        Assert.True(ApplicationProfileInstancePersonValidItems.CanLinkVisa(next));
        Assert.True(ApplicationProfileInstancePersonValidItems.CanAutoLink(
            new ApplicationProfileInstance(),
            ApplicationProfileInstancePersonLinkKind.Visa,
            next));
    }

    [Fact]
    public void UnionDistinctById_IncludesVisaMissingFromPersonGraph()
    {
        var current = CreateVisa(Today.AddMonths(-2), Today.AddMonths(6));
        current.ID = Guid.Parse("55555555-5555-5555-5555-555555555555");
        var otherValid = CreateVisa(Today.AddMonths(-8), Today.AddMonths(10));
        otherValid.ID = Guid.Parse("66666666-6666-6666-6666-666666666666");

        var merged = ApplicationProfileInstancePersonValidItems.UnionDistinctById(
            new[] { current, otherValid },
            new[] { current });

        Assert.Equal(2, merged.Count);
        Assert.Contains(merged, v => v.ID == current.ID);
        Assert.Contains(merged, v => v.ID == otherValid.ID);
    }

    [Fact]
    public void ResolveVisas_WhenPassportCollectionHasOnlyCurrent_ReturnsOne()
    {
        var person = new Person();
        var passport = new Passport { Person = person };
        person.Passports.Add(passport);
        var current = CreateVisa(Today.AddMonths(-2), Today.AddMonths(6));
        current.ID = Guid.Parse("77777777-7777-7777-7777-777777777777");
        passport.Visas.Add(current);

        var resolved = ApplicationProfileInstancePersonValidItems.ResolveVisas(person, 2);

        Assert.Single(resolved);
        Assert.Same(current, resolved[0]);
    }

    [Fact]
    public void ResolveInvitationItems_TakesLastTwoValidSkipsExpiredAndUsed()
    {
        var person = new Person();
        var expired = new InvitationItem
        {
            ID = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
            Person = person,
            Invitation = new Invitation { IssuedDate = Today.AddMonths(-1), ExpirationDate = Today.AddDays(-1) },
        };
        var used = new InvitationItem
        {
            ID = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"),
            Person = person,
            Invitation = new Invitation { IssuedDate = Today.AddMonths(-2), ExpirationDate = Today.AddMonths(6) },
            IssuedVisa = new Visa(),
        };
        var validNewer = new InvitationItem
        {
            ID = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc"),
            Person = person,
            Invitation = new Invitation { IssuedDate = Today.AddMonths(-3), ExpirationDate = Today.AddMonths(4) },
        };
        var validOlder = new InvitationItem
        {
            ID = Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd"),
            Person = person,
            Invitation = new Invitation { IssuedDate = Today.AddMonths(-8), ExpirationDate = Today.AddMonths(1) },
        };
        person.InvitationItems.Add(expired);
        person.InvitationItems.Add(used);
        person.InvitationItems.Add(validNewer);
        person.InvitationItems.Add(validOlder);

        var resolved = ApplicationProfileInstancePersonValidItems.ResolveInvitationItems(person, 2);

        Assert.Equal(2, resolved.Count);
        Assert.Same(validNewer, resolved[0]);
        Assert.Same(validOlder, resolved[1]);
    }

    [Fact]
    public void ResolveWorkPermitItems_TakesLastTwoValidSkipsExpired()
    {
        var person = new Person();
        var expired = new WorkPermitItem
        {
            ID = Guid.Parse("eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee"),
            Person = person,
            StartDate = Today.AddMonths(-1),
            ExpirationDate = Today.AddDays(-1),
        };
        var validNewer = new WorkPermitItem
        {
            ID = Guid.Parse("ffffffff-ffff-ffff-ffff-ffffffffffff"),
            Person = person,
            StartDate = Today.AddMonths(-4),
            ExpirationDate = Today.AddMonths(8),
        };
        var validOlder = new WorkPermitItem
        {
            ID = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaa01"),
            Person = person,
            StartDate = Today.AddMonths(-10),
            ExpirationDate = Today.AddMonths(2),
        };
        person.WorkPermitItems.Add(expired);
        person.WorkPermitItems.Add(validNewer);
        person.WorkPermitItems.Add(validOlder);

        var resolved = ApplicationProfileInstancePersonValidItems.ResolveWorkPermitItems(person, 2);

        Assert.Equal(2, resolved.Count);
        Assert.Same(validNewer, resolved[0]);
        Assert.Same(validOlder, resolved[1]);
    }

    [Fact]
    public void CollectMissingAutoLinks_LinksValidVisaInvitationAndWorkPermitOnly()
    {
        var visaId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var invitationId = Guid.Parse("22222222-2222-2222-2222-222222222222");
        var wpId = Guid.Parse("33333333-3333-3333-3333-333333333333");
        var expiredVisaId = Guid.Parse("44444444-4444-4444-4444-444444444444");
        var expiredWpId = Guid.Parse("55555555-5555-5555-5555-555555555555");
        var usedInvitationId = Guid.Parse("66666666-6666-6666-6666-666666666666");
        var app = new ApplicationProfileInstance
        {
            ApplicationProfile = new ApplicationProfile
            {
                RequirePersonVisa = true,
                PersonVisaLastCount = 2,
                RequirePersonInvitationItem = true,
                PersonInvitationItemLastCount = 2,
                RequirePersonWorkPermitItem = true,
                PersonWorkPermitItemLastCount = 2,
            },
        };
        var liveInvitation = new Invitation
        {
            IssuedDate = Today.AddMonths(-1),
            ExpirationDate = Today.AddMonths(6),
        };
        var validVisa = CreateVisa(Today.AddMonths(-2), Today.AddMonths(6));
        validVisa.ID = visaId;
        var expiredVisa = CreateVisa(Today.AddMonths(-1), Today.AddDays(-1));
        expiredVisa.ID = expiredVisaId;
        var candidates = new List<(ApplicationProfileInstancePersonLinkKind, object?)>
        {
            (ApplicationProfileInstancePersonLinkKind.Visa, validVisa),
            (ApplicationProfileInstancePersonLinkKind.Visa, expiredVisa),
            (ApplicationProfileInstancePersonLinkKind.InvitationItem, new InvitationItem
            {
                ID = invitationId,
                Invitation = liveInvitation,
            }),
            (ApplicationProfileInstancePersonLinkKind.InvitationItem, new InvitationItem
            {
                ID = usedInvitationId,
                Invitation = liveInvitation,
                IssuedVisa = new Visa(),
            }),
            (ApplicationProfileInstancePersonLinkKind.WorkPermitItem, new WorkPermitItem
            {
                ID = wpId,
                StartDate = Today.AddMonths(-6),
                ExpirationDate = Today.AddYears(1),
            }),
            (ApplicationProfileInstancePersonLinkKind.WorkPermitItem, new WorkPermitItem
            {
                ID = expiredWpId,
                StartDate = Today.AddMonths(-6),
                ExpirationDate = Today.AddDays(-1),
            }),
        };

        var missing = ApplicationProfileInstancePersonResolver.CollectMissingAutoLinks(
            app,
            Array.Empty<ApplicationProfileInstancePersonResolvedLink>(),
            candidates);

        Assert.Equal(3, missing.Count);
        Assert.Contains(missing, m => m.Kind == ApplicationProfileInstancePersonLinkKind.Visa && m.LinkedObjectId == visaId);
        Assert.Contains(missing, m => m.Kind == ApplicationProfileInstancePersonLinkKind.InvitationItem && m.LinkedObjectId == invitationId);
        Assert.Contains(missing, m => m.Kind == ApplicationProfileInstancePersonLinkKind.WorkPermitItem && m.LinkedObjectId == wpId);
    }

    [Fact]
    public void ResolveWorkPermitItem_SkipsExpired()
    {
        var person = new Person();
        var expired = new WorkPermitItem
        {
            ID = Guid.Parse("eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee"),
            Person = person,
            StartDate = Today.AddMonths(-1),
            ExpirationDate = Today.AddDays(-1),
        };
        var valid = new WorkPermitItem
        {
            ID = Guid.Parse("ffffffff-ffff-ffff-ffff-ffffffffffff"),
            Person = person,
            StartDate = Today.AddMonths(-8),
            ExpirationDate = Today.AddMonths(4),
        };
        person.WorkPermitItems.Add(expired);
        person.WorkPermitItems.Add(valid);

        var resolved = ApplicationProfileInstancePersonValidItems.ResolveWorkPermitItem(person);

        Assert.Same(valid, resolved);
    }

    [Fact]
    public void CanLinkBorderZoneItem_FalseWhenCancelledExpiredOrMissingParent()
    {
        Assert.False(ApplicationProfileInstancePersonValidItems.CanLinkBorderZoneItem(new BorderZoneItem()));
        Assert.False(ApplicationProfileInstancePersonValidItems.CanLinkBorderZoneItem(
            WithCompletedFamily(new BorderZoneItem
            {
                BorderZone = new BorderZone(),
            }, ApplicationProfileActionFamily.Cancellation)));

        var expiredZone = new BorderZone();
        SetProtectedDate(expiredZone, nameof(BorderZone.ExpirationDate), Today.AddDays(-1));
        Assert.False(ApplicationProfileInstancePersonValidItems.CanLinkBorderZoneItem(new BorderZoneItem
        {
            BorderZone = expiredZone,
        }));

        var liveZone = new BorderZone();
        SetProtectedDate(liveZone, nameof(BorderZone.ExpirationDate), Today.AddMonths(1));
        Assert.True(ApplicationProfileInstancePersonValidItems.CanLinkBorderZoneItem(new BorderZoneItem
        {
            BorderZone = liveZone,
        }));
    }

    [Fact]
    public void CollectMissingAutoLinks_AllowsExpiredPassport()
    {
        var expiredId = Guid.NewGuid();
        var app = new ApplicationProfileInstance
        {
            ApplicationProfile = new ApplicationProfile { RequirePersonPassport = true },
        };
        var candidates = new[]
        {
            (ApplicationProfileInstancePersonLinkKind.Passport,
                (object?)new Passport { ID = expiredId, ExpirationDate = Today.AddDays(-1) }),
        };

        var missing = ApplicationProfileInstancePersonResolver.CollectMissingAutoLinks(
            app,
            Array.Empty<ApplicationProfileInstancePersonResolvedLink>(),
            candidates);

        Assert.Single(missing);
        Assert.Equal(expiredId, missing[0].LinkedObjectId);
    }

    [Fact]
    public void CollectMissingAutoLinks_SkipsLatestNDuringDataImport()
    {
        var expiredId = Guid.Parse("99999999-9999-9999-9999-999999999999");
        var app = new ApplicationProfileInstance
        {
            ApplicationProfile = new ApplicationProfile { RequirePersonPassport = true },
        };
        var candidates = new[]
        {
            (ApplicationProfileInstancePersonLinkKind.Passport,
                (object?)new Passport { ID = expiredId, ExpirationDate = Today.AddDays(-1) }),
        };

        using var scope = MigrationImportContext.BeginDataImportScope();
        var missing = ApplicationProfileInstancePersonResolver.CollectMissingAutoLinks(
            app,
            Array.Empty<ApplicationProfileInstancePersonResolvedLink>(),
            candidates);

        Assert.Empty(missing);
    }

    [Fact]
    public void ResolvePassport_UsesCurrentIncludingExpiredDuringDataImport()
    {
        var person = new Person();
        var expiredCurrent = new Passport
        {
            ID = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
            Person = person,
            IssueDate = Today.AddMonths(-1),
            ExpirationDate = Today.AddDays(-1),
        };
        var olderValid = new Passport
        {
            ID = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"),
            Person = person,
            IssueDate = Today.AddYears(-2),
            ExpirationDate = Today.AddYears(1),
        };
        person.Passports.Add(expiredCurrent);
        person.Passports.Add(olderValid);

        using var scope = MigrationImportContext.BeginDataImportScope();
        var resolved = ApplicationProfileInstancePersonValidItems.ResolvePassport(person);

        Assert.Same(expiredCurrent, resolved);
    }

    private static Visa CreateVisa(DateTime start, DateTime expiration, bool cancelled = false, bool changed = false)
    {
        var visa = new Visa
        {
            IssueDate = start,
            StartDate = start,
            ExpirationDate = expiration,
        };
        if (cancelled)
            WithCompletedFamily(visa, ApplicationProfileActionFamily.Cancellation);
        else if (changed)
            WithCompletedFamily(visa, ApplicationProfileActionFamily.Change);
        return visa;
    }

    private static T WithCompletedFamily<T>(T document, ApplicationProfileActionFamily family)
        where T : class
    {
        var instance = new ApplicationProfileInstance
        {
            ApplicationProfile = new ApplicationProfile { ActionFamily = family },
            LatestPrimaryStateCode = ApplicationProfileInstanceProgressStateCodes.ProcessIssued,
        };
        switch (document)
        {
            case InvitationItem invitationItem:
                invitationItem.ApplicationProfileInstances.Add(instance);
                break;
            case WorkPermitItem workPermitItem:
                workPermitItem.ApplicationProfileInstances.Add(instance);
                break;
            case BorderZoneItem borderZoneItem:
                borderZoneItem.ApplicationProfileInstances.Add(instance);
                break;
            case Visa visa:
                visa.ApplicationProfileInstances.Add(instance);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(document));
        }

        return document;
    }

    private static void SetProtectedDate(object target, string propertyName, DateTime? value)
    {
        var property = target.GetType().GetProperty(propertyName, BindingFlags.Instance | BindingFlags.Public);
        Assert.NotNull(property);
        property!.SetValue(target, value);
    }
}