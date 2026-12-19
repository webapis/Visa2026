using Visa2026.Module.BusinessObjects;
using Visa2026.Module.Services;
using Visa2026.Module.Services.ApplicationWorkspace;
using Xunit;

namespace Visa2026.Module.Tests.Services;

public class PersonLinkReviewInvitationVisaOptionalTests
{
    [Fact]
    public void IsVisaLinkOptional_true_when_profile_produces_invitation()
    {
        var app = new ApplicationProfileInstance
        {
            ApplicationProfile = new ApplicationProfile
            {
                ProduceInvitation = true,
                RequirePersonVisa = true,
            },
        };

        Assert.True(PersonLinkReview.IsVisaLinkOptional(app));
    }

    [Fact]
    public void IsVisaLinkOptional_false_for_visa_extension()
    {
        var app = new ApplicationProfileInstance
        {
            ApplicationProfile = new ApplicationProfile
            {
                ProduceInvitation = false,
                ProduceVisa = true,
                RequirePersonVisa = true,
            },
        };

        Assert.False(PersonLinkReview.IsVisaLinkOptional(app));
    }

    [Fact]
    public void Empty_optional_visa_is_not_missing_required()
    {
        var visa = new PersonLinkReviewLine
        {
            Kind = ApplicationProfileInstancePersonLinkKind.Visa,
            Label = "Visa",
            Summary = "—",
            Required = false,
        };
        var passport = new PersonLinkReviewLine
        {
            Kind = ApplicationProfileInstancePersonLinkKind.Passport,
            Label = "Passport",
            Summary = "A123",
            ObjectId = Guid.NewGuid(),
            Required = true,
        };

        var missing = PersonLinkReview.MissingRequiredLines(new[] { visa, passport });
        Assert.Empty(missing);
        Assert.Equal(
            ApplicationWorkspaceCaseSummaryFillState.Default,
            PersonLinkReview.ResolveFillState(visa));
    }

    [Fact]
    public void Empty_required_visa_is_missing()
    {
        var visa = new PersonLinkReviewLine
        {
            Kind = ApplicationProfileInstancePersonLinkKind.Visa,
            Label = "Visa",
            Summary = "—",
            Required = true,
        };

        var missing = PersonLinkReview.MissingRequiredLines(new[] { visa });
        Assert.Single(missing);
        Assert.Equal(
            ApplicationWorkspaceCaseSummaryFillState.Empty,
            PersonLinkReview.ResolveFillState(visa));
    }
}