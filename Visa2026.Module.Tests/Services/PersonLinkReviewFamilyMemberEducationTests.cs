using Visa2026.Module.BusinessObjects;
using Visa2026.Module.Services;
using Visa2026.Module.Services.ApplicationPersonRoster;
using Visa2026.Module.Services.ApplicationWorkspace;
using Xunit;

namespace Visa2026.Module.Tests.Services;

public class PersonLinkReviewFamilyMemberEducationTests
{
    [Fact]
    public void Child_education_line_is_a_filled_read_only_caption()
    {
        var line = PersonLinkReview.ChildEducationCaptionLine("Education");

        Assert.Equal(ApplicationProfileInstancePersonLinkKind.Education, line.Kind);
        Assert.Equal("Çaga", line.Summary);
        Assert.True(line.IsCaptionOnly);
        Assert.True(line.OmitFromJoin);
        Assert.False(line.CreatesDefaultEducation);
        Assert.Equal(
            ApplicationWorkspaceCaseSummaryFillState.Officer,
            PersonLinkReview.ResolveFillState(line));
        Assert.Empty(PersonLinkReview.MissingRequiredLines(new[] { line }));
    }

    [Fact]
    public void Adult_default_education_line_is_filled_and_created_on_join()
    {
        var line = PersonLinkReview.FamilyMemberDefaultEducationLine("Education");

        Assert.Equal(ApplicationProfileInstancePersonLinkKind.Education, line.Kind);
        Assert.Contains("Orta mekdep", line.Summary);
        Assert.Contains("Orta bilim", line.Summary);
        Assert.True(line.CreatesDefaultEducation);
        Assert.False(line.OmitFromJoin);
        Assert.False(line.IsCaptionOnly);
        Assert.Equal(Guid.Empty, line.ObjectId);
        Assert.Empty(line.Choices);
        Assert.Empty(PersonLinkReview.MissingRequiredLines(new[] { line }));
    }

    [Fact]
    public void Default_education_is_not_offered_without_an_object_space()
    {
        var person = new Person
        {
            IsEmployee = false,
            PersonRole = PersonRecordRole.FamilyMember,
            DateOfBirth = DateTime.Today.AddYears(-30),
            CountryOfBirth = new Country(),
        };

        Assert.False(FamilyMemberDefaultEducation.CanEnsure(null, person));
    }
}
