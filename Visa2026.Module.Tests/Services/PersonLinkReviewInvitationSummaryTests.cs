using System;
using Visa2026.Module.BusinessObjects;
using Visa2026.Module.Services;
using Xunit;

namespace Visa2026.Module.Tests.Services;

public class PersonLinkReviewInvitationSummaryTests
{
    [Theory]
    [InlineData("CO009880", "AS00900", "CO009880(AS00900)")]
    [InlineData("CO009880", null, "CO009880()")]
    [InlineData("CO009880", "", "CO009880()")]
    [InlineData("CO009880", "CO009880", "CO009880()")]
    [InlineData(null, "AS00900", "AS00900")]
    [InlineData("", "AS00900", "AS00900")]
    [InlineData(null, "CO323171", "CO323171")]
    [InlineData("", "CO000966", "CO000966")]
    public void FormatInvitationLinkLabel_MatchesOfficerExpectation(string? co, string? inv, string expected)
    {
        Assert.Equal(expected, PersonLinkReview.FormatInvitationLinkLabel(co, inv));
    }

    [Fact]
    public void InvitationChoices_Label_IsCoParenInvitation_ThenIssuedDate()
    {
        var item = new InvitationItem
        {
            ID = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
            Invitation = new Invitation
            {
                InvitationNumber = "AS00900",
                IssuedDate = new DateTime(2025, 7, 9),
                ApplicationProfileInstance = new ApplicationProfileInstance
                {
                    ProcessNumber = "CO009880",
                },
            },
        };

        var choice = Assert.Single(PersonLinkReview.InvitationChoices(new[] { item }));
        Assert.Equal("CO009880(AS00900), 09.07.2025", choice.Label);
    }

    [Fact]
    public void InvitationChoices_LegacyUnlinked_ShowsInvitationNumberOnly()
    {
        var item = new InvitationItem
        {
            ID = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"),
            Invitation = new Invitation
            {
                InvitationNumber = "CO323171",
                IssuedDate = new DateTime(2026, 7, 9),
            },
        };

        var choice = Assert.Single(PersonLinkReview.InvitationChoices(new[] { item }));
        Assert.Equal("CO323171, 09.07.2026", choice.Label);
    }

    [Fact]
    public void ApplyMultiSelect_CancelInvitation_SummaryUsesCoParenFormat()
    {
        var id1 = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        var id2 = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
        var choices = PersonLinkReview.InvitationChoices(new[]
        {
            new InvitationItem
            {
                ID = id1,
                Invitation = new Invitation
                {
                    InvitationNumber = "AS00900",
                    IssuedDate = new DateTime(2025, 7, 9),
                    ApplicationProfileInstance = new ApplicationProfileInstance { ProcessNumber = "CO009880" },
                },
            },
            new InvitationItem
            {
                ID = id2,
                Invitation = new Invitation
                {
                    InvitationNumber = "CO323171",
                    IssuedDate = new DateTime(2026, 7, 9),
                },
            },
        });

        var line = new PersonLinkReviewLine
        {
            Kind = ApplicationProfileInstancePersonLinkKind.InvitationItem,
            Label = "Invitation",
            UsesEntityMultiSelect = true,
            Choices = choices,
        };

        PersonLinkReview.ApplyMultiSelect(line, [id2, id1]);

        Assert.Equal("CO323171, 09.07.2026; CO009880(AS00900), 09.07.2025", line.Summary);
    }
}