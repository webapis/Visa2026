#nullable enable

using Visa2026.Module.BusinessObjects;
using Visa2026.Module.Services.UserReports;
using Xunit;

namespace Visa2026.Module.Tests.Services;

public class PersonGenderInitialTests
{
    [Theory]
    [InlineData("Erkek", "E")]
    [InlineData("Aýal", "A")]
    [InlineData(" erkek", "E")]
    [InlineData("", "")]
    [InlineData(null, "")]
    public void PGNI_prints_the_first_letter_and_PGND_keeps_the_word(string? gender, string initial)
    {
        var line = new ApplicationRosterMergeLine { Person = new Person { Gender = new Gender { NameTm = gender } } };

        Assert.Equal(initial, UserReportMergeDataHelper.GetPropertyValue(line, "PGNI"));
        Assert.Equal(gender, UserReportMergeDataHelper.GetPropertyValue(line, "PGND"));
    }

    [Fact]
    public void PGNI_is_blank_when_the_person_has_no_gender()
    {
        var line = new ApplicationRosterMergeLine { Person = new Person() };

        Assert.Equal(string.Empty, UserReportMergeDataHelper.GetPropertyValue(line, "PGNI"));
    }

    [Fact]
    public void List_row_fills_PGNI()
    {
        var row = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
        var line = new ApplicationRosterMergeLine { Person = new Person { Gender = new Gender { NameTm = "Aýal" } } };

        UserReportMergeDataHelper.FillMissingRowTokens([row], [line], [".PGNI", ".PGND"]);

        Assert.Equal("A", row["PGNI"]);
        Assert.Equal("Aýal", row["PGND"]);
    }
}
