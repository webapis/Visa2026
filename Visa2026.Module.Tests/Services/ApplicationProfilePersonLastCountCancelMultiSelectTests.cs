#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using Visa2026.Module.BusinessObjects;
using Visa2026.Module.Services;
using Visa2026.Module.Services.ApplicationPersonRoster;
using Xunit;

namespace Visa2026.Module.Tests.Services;

public class ApplicationProfilePersonLastCountCancelMultiSelectTests
{
    [Fact]
    public void For_CancelInvitation_ReturnsUnlimited_IgnoringSeededLastCount()
    {
        var profile = new ApplicationProfile
        {
            CancelInvitations = true,
            RequirePersonInvitationItem = true,
            PersonInvitationItemLastCount = 2,
        };

        Assert.Equal(
            ApplicationProfilePersonLastCount.Unlimited,
            ApplicationProfilePersonLastCount.For(profile, ApplicationProfileInstancePersonLinkKind.InvitationItem));
        Assert.True(ApplicationProfilePersonLastCount.IsCancelDocumentMultiSelect(
            profile, ApplicationProfileInstancePersonLinkKind.InvitationItem));
        Assert.False(ApplicationProfilePersonLastCount.IsCancelDocumentMultiSelect(
            profile, ApplicationProfileInstancePersonLinkKind.Passport));
    }

    [Fact]
    public void For_NonCancelInvitation_StillClampsLastCount()
    {
        var profile = new ApplicationProfile
        {
            CancelInvitations = false,
            RequirePersonInvitationItem = true,
            PersonInvitationItemLastCount = 2,
        };

        Assert.Equal(2, ApplicationProfilePersonLastCount.For(
            profile, ApplicationProfileInstancePersonLinkKind.InvitationItem));
    }

    [Fact]
    public void CollectMissingAutoLinks_CancelInvitation_TakesMoreThanTwoActives()
    {
        var live = new Invitation
        {
            IssuedDate = DateTime.Today.AddMonths(-1),
            ExpirationDate = DateTime.Today.AddMonths(6),
        };
        var app = new ApplicationProfileInstance
        {
            ApplicationProfile = new ApplicationProfile
            {
                CancelInvitations = true,
                RequirePersonInvitationItem = true,
                PersonInvitationItemLastCount = 2,
            },
        };

        var id1 = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        var id2 = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
        var id3 = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");
        var candidates = new List<(ApplicationProfileInstancePersonLinkKind, object?)>
        {
            (ApplicationProfileInstancePersonLinkKind.InvitationItem, new InvitationItem { ID = id1, Invitation = live }),
            (ApplicationProfileInstancePersonLinkKind.InvitationItem, new InvitationItem { ID = id2, Invitation = live }),
            (ApplicationProfileInstancePersonLinkKind.InvitationItem, new InvitationItem { ID = id3, Invitation = live }),
        };

        var missing = ApplicationProfileInstancePersonResolver.CollectMissingAutoLinks(
            app,
            Array.Empty<ApplicationProfileInstancePersonResolvedLink>(),
            candidates);

        Assert.Equal(3, missing.Count);
        Assert.Equal(new[] { id1, id2, id3 }, missing.Select(m => m.LinkedObjectId).ToArray());
    }

    [Fact]
    public void ApplyMultiSelect_PreservesChipOrder_AndSummary()
    {
        var id1 = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        var id2 = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
        var id3 = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");
        var line = new PersonLinkReviewLine
        {
            Kind = ApplicationProfileInstancePersonLinkKind.InvitationItem,
            Label = "Invitation",
            UsesEntityMultiSelect = true,
            Choices =
            [
                new PersonLinkReviewChoice { ObjectId = id1, Label = "One", Active = true },
                new PersonLinkReviewChoice { ObjectId = id2, Label = "Two", Active = true },
                new PersonLinkReviewChoice { ObjectId = id3, Label = "Three", Active = true },
            ],
        };

        PersonLinkReview.ApplyMultiSelect(line, [id3, id1, id2]);

        Assert.Equal(new[] { id3, id1, id2 }, line.SelectedObjectIds);
        Assert.Equal(id3, line.ObjectId);
        Assert.Equal("Three; One; Two", line.Summary);
    }

    [Fact]
    public void TryValidateRequiredCancelDocuments_BlocksEmptyInvitationChip()
    {
        var lines = new[]
        {
            new PersonLinkReviewLine
            {
                Kind = ApplicationProfileInstancePersonLinkKind.InvitationItem,
                Label = "Invitation",
                UsesEntityMultiSelect = true,
                SelectedObjectIds = [],
            },
            new PersonLinkReviewLine
            {
                Kind = ApplicationProfileInstancePersonLinkKind.WorkPermitItem,
                Label = "Work permit",
                UsesEntityMultiSelect = true,
                SelectedObjectIds = [Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa")],
            },
        };

        Assert.False(PersonLinkReview.TryValidateRequiredCancelDocuments(lines, out var error));
        Assert.Contains("Invitation", error ?? string.Empty, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void TryValidateRequiredCancelDocuments_AllowsWhenAllCancelChipsSet()
    {
        var lines = new[]
        {
            new PersonLinkReviewLine
            {
                Kind = ApplicationProfileInstancePersonLinkKind.InvitationItem,
                Label = "Invitation",
                UsesEntityMultiSelect = true,
                SelectedObjectIds = [Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa")],
            },
            new PersonLinkReviewLine
            {
                Kind = ApplicationProfileInstancePersonLinkKind.WorkPermitItem,
                Label = "Work permit",
                UsesEntityMultiSelect = true,
                SelectedObjectIds = [Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb")],
            },
        };

        Assert.True(PersonLinkReview.TryValidateRequiredCancelDocuments(lines, out var error));
        Assert.Null(error);
    }
}