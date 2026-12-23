using Visa2026.Module.BusinessObjects;
using Visa2026.Module.Services;
using Visa2026.Module.Services.ApplicationPersonRoster;
using Visa2026.Module.Services.ApplicationWorkspace;
using Visa2026.Module.Services.UserReports;
using Xunit;

namespace Visa2026.Module.Tests.Services;

public class FamilyMemberSponsorPositionCaptionTests
{
    [Fact]
    public void Employee_does_not_use_sponsor_caption()
    {
        var person = new Person { IsEmployee = true };
        Assert.False(FamilyMemberSponsorPositionCaption.UsesSponsorPosition(person));
        Assert.True(FamilyMemberSponsorPositionCaption.IsComplete(person));
    }

    [Fact]
    public void Dependent_without_sponsor_is_incomplete()
    {
        var person = new Person { IsEmployee = false };
        Assert.True(FamilyMemberSponsorPositionCaption.UsesSponsorPosition(person));
        Assert.False(FamilyMemberSponsorPositionCaption.IsComplete(person));
        Assert.Equal(string.Empty, FamilyMemberSponsorPositionCaption.FormatTm(person));
    }

    [Fact]
    public void Dependent_caption_uses_sponsor_position_name_and_relationship()
    {
        var dependent = DependentWithSponsor(
            sponsorFirst: "Dursun",
            sponsorLast: "Selci",
            relationship: "gyzy",
            positionTm: "Taslamanyň müdiri");

        Assert.True(FamilyMemberSponsorPositionCaption.IsComplete(dependent));
        Assert.Equal(
            "Taslamanyň müdiri Dursun Selci-ň gyzy",
            FamilyMemberSponsorPositionCaption.FormatTm(dependent));
    }

    [Fact]
    public void Dependent_without_sponsor_position_still_complete_with_name_and_relationship()
    {
        var dependent = DependentWithSponsor(
            sponsorFirst: "Dursun",
            sponsorLast: "Selci",
            relationship: "gyzy",
            positionTm: null);

        Assert.True(FamilyMemberSponsorPositionCaption.IsComplete(dependent));
        Assert.Equal("Dursun Selci-ň gyzy", FamilyMemberSponsorPositionCaption.FormatTm(dependent));
    }

    [Fact]
    public void Linked_records_family_member_position_is_read_only_caption()
    {
        var dependent = DependentWithSponsor(
            sponsorFirst: "Dursun",
            sponsorLast: "Selci",
            relationship: "gyzy",
            positionTm: "Taslamanyň müdiri");
        var line = PersonLinkReview.FamilyMemberPositionCaptionLine(dependent, "Position");

        Assert.True(line.IsCaptionOnly);
        Assert.True(line.OmitFromJoin);
        Assert.True(line.Required);
        Assert.Equal("Taslamanyň müdiri Dursun Selci-ň gyzy", line.Summary);
        Assert.True(PersonLinkReview.IsFilled(line));
        Assert.Equal(
            ApplicationWorkspaceCaseSummaryFillState.Officer,
            PersonLinkReview.ResolveFillState(line));
        Assert.Empty(PersonLinkReview.MissingRequiredLines(new[] { line }));
    }

    [Fact]
    public void Linked_records_family_member_position_empty_without_sponsor()
    {
        var dependent = new Person { IsEmployee = false };
        var line = PersonLinkReview.FamilyMemberPositionCaptionLine(dependent, "Position");

        Assert.Equal("—", line.Summary);
        Assert.False(PersonLinkReview.IsFilled(line));
        Assert.Single(PersonLinkReview.MissingRequiredLines(new[] { line }));
    }

    [Fact]
    public void Completeness_caption_short_when_sponsor_line_missing()
    {
        var record = new ApplicationWorkspaceCasePersonRecord
        {
            Key = "position",
            Count = 0,
            ExpectedCount = 1,
            IsCaptionOnly = true,
        };
        Assert.True(ApplicationWorkspacePeopleLinksCompleteness.IsRecordShort(record));
    }

    [Fact]
    public void Completeness_caption_ok_when_sponsor_line_present()
    {
        var record = new ApplicationWorkspaceCasePersonRecord
        {
            Key = "position",
            Count = 1,
            ExpectedCount = 1,
            IsCaptionOnly = true,
        };
        Assert.False(ApplicationWorkspacePeopleLinksCompleteness.IsRecordShort(record));
    }

    [Fact]
    public void Sanawy_row_includes_FMWZP_alias_for_FM_Wezipesi()
    {
        var sponsor = new Person
        {
            IsEmployee = true,
            FirstName = "İzzet",
            LastName = "Taşdelen",
        };
        var dependent = new Person
        {
            IsEmployee = false,
            PersonRole = PersonRecordRole.FamilyMember,
            SponsoringEmployee = sponsor,
            Relationship = new Relationship { NameTm = "aýaly" },
        };
        var line = new ApplicationRosterMergeLine { Person = dependent };
        var row = UserReportMergeDataHelper.BuildSanawyRowDictionary(line, 1);
        Assert.True(row.ContainsKey("FM_WezipesiTm"));
        Assert.True(row.ContainsKey("FMWZP"));
        Assert.Equal(row["FM_WezipesiTm"], row["FMWZP"]);
        Assert.Equal("İzzet Taşdelen-ň aýaly", row["FMWZP"]);
    }

    private static Person DependentWithSponsor(
        string sponsorFirst,
        string sponsorLast,
        string relationship,
        string? positionTm)
    {
        var sponsor = new Person
        {
            IsEmployee = true,
            FirstName = sponsorFirst,
            LastName = sponsorLast,
        };
        if (!string.IsNullOrWhiteSpace(positionTm))
        {
            sponsor.PositionHistory.Add(new EmployeePositionHistory
            {
                Person = sponsor,
                Position = new Position { NameTm = positionTm },
                StartDate = DateTime.Today.AddYears(-1),
            });
        }

        return new Person
        {
            IsEmployee = false,
            PersonRole = PersonRecordRole.FamilyMember,
            SponsoringEmployee = sponsor,
            Relationship = new Relationship { NameTm = relationship },
        };
    }
}