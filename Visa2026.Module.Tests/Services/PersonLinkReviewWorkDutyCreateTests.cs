using Visa2026.Module.BusinessObjects;
using Visa2026.Module.Services;
using Xunit;

namespace Visa2026.Module.Tests.Services;

public class PersonLinkReviewWorkDutyCreateTests
{
    [Fact]
    public void BuildCreateForm_work_duty_asks_for_description()
    {
        var form = PersonLinkReview.BuildCreateForm(
            null!,
            ApplicationProfileInstancePersonLinkKind.WorkDuty,
            "Gelmeginiň maksady");

        Assert.Null(form.Error);
        var field = Assert.Single(form.Fields);
        Assert.Equal("description", field.Key);
        Assert.True(field.Required);
        Assert.Equal("textarea", field.Editor);
    }
}