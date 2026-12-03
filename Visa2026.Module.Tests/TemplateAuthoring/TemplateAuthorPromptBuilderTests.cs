using Visa2026.Module.BusinessObjects;
using Visa2026.Module.Services.TemplateAuthoring;
using Visa2026.Module.Services.TemplateConvert;
using Visa2026.Module.Services.UserReports;
using Xunit;

namespace Visa2026.Module.Tests.TemplateAuthoring;

public class TemplateAuthorPromptBuilderTests
{
    private readonly TemplateAuthorPromptBuilder _builder = new(
        new ApplicationProfilePlaceholderSetService(new UserReportPlaceholderCatalogService()));

    [Fact]
    public void Case_header_lists_header_tokens_and_no_person_loop()
    {
        var file = _builder.Build(FullProfile("Çalyk"), TemplateAuthorPromptShape.CaseHeader);

        Assert.EndsWith("-case-header.md", file.FileName);
        Assert.Contains("| AFNUM | {{ds.AFNUM}} |", file.Markdown);
        Assert.Contains("Doly ýüztutma belgisi", file.Markdown);
        Assert.Contains("Do not add `{{#ds.rows}}`", file.Markdown);
        Assert.DoesNotContain("| PLN |", file.Markdown);
        Assert.DoesNotContain("{{IMAGE:PPH}}", file.Markdown);
        Assert.Contains("Do not ask what the officer wants.", file.Markdown);
        Assert.Contains("Do not return the file in your first reply.", file.Markdown);
        Assert.Contains("| # | Where | Sample | Will write | Prints |", file.Markdown);
        Assert.DoesNotContain("| # | Column header | Sample | Will write | Prints |", file.Markdown);
        Assert.Equal("Case header — one document per case", file.UploadDataLabel);
    }

    [Fact]
    public void One_document_per_person_uses_row_tokens_and_the_photo_marker()
    {
        var file = _builder.Build(FullProfile("Case"), TemplateAuthorPromptShape.OneDocumentPerPerson);

        Assert.Contains("| PLN | {{.PLN}} |", file.Markdown);
        Assert.Contains("| PPH | {{IMAGE:PPH}} |", file.Markdown);
        Assert.Contains("Familiýasy", file.Markdown);
        Assert.Contains("Do not add `{{#ds.rows}}`", file.Markdown);
        Assert.DoesNotContain("| AFNUM |", file.Markdown);
        Assert.DoesNotContain("| EGIY |", file.Markdown);
        Assert.Equal("People — one row or document per person", file.UploadDataLabel);
    }

    [Fact]
    public void Excel_list_puts_the_loop_on_the_data_row_and_drops_photos()
    {
        var file = _builder.Build(FullProfile("Case"), TemplateAuthorPromptShape.ExcelList);

        Assert.Contains("{{#ds.rows}}", file.Markdown);
        Assert.Contains("{{/ds.rows}}", file.Markdown);
        Assert.Contains("{{.PLN}}", file.Markdown);
        Assert.DoesNotContain("{{IMAGE:PPH}}", file.Markdown);
        Assert.Contains("People — one row or document per person", file.Markdown);
        Assert.Contains("{{.AVPRD}}, {{.AVCAT}}", file.Markdown);
        Assert.Contains("Do not write `{{.VBLK}}`", file.Markdown);
        Assert.Contains("`{{.VNUM}}`", file.Markdown);
        Assert.Contains("Do not return the file until every row is accepted.", file.Markdown);
        Assert.Contains("Also read that cell's **column header**.", file.Markdown);
        Assert.Contains("| # | Column header | Sample | Will write | Prints |", file.Markdown);
    }

    [Fact]
    public void Header_with_people_lists_the_letter_once_and_the_repeating_row()
    {
        var file = _builder.Build(FullProfile("Case"), TemplateAuthorPromptShape.HeaderWithPeopleList);

        Assert.Contains("{{ds.AFNUM}}", file.Markdown);
        Assert.Contains("{{.PLN}}", file.Markdown);
        Assert.Contains("{{#ds.rows}}", file.Markdown);
        Assert.Contains("{{IMAGE:PPH}}", file.Markdown);
        Assert.Equal("Both", file.UploadDataLabel);
    }

    [Fact]
    public void Placeholder_list_matches_the_prompt_tables()
    {
        var profile = FullProfile("Case");

        var header = _builder.PlaceholderTables(profile, TemplateAuthorPromptShape.CaseHeader);
        var headerRow = Assert.Single(header).Rows.Single(row => row.Code == "AFNUM");
        Assert.Equal("{{ds.AFNUM}}", headerRow.Write);
        Assert.DoesNotContain(Assert.Single(header).Rows, row => row.Code == "PLN");

        var both = _builder.PlaceholderTables(profile, TemplateAuthorPromptShape.HeaderWithPeopleList);
        Assert.Equal(2, both.Count);
        Assert.Contains(both[0].Rows, row => row.Code == "AFNUM");
        Assert.Contains(both[1].Rows, row => row.Code == "PLN" && row.Write == "{{.PLN}}");

        var excel = Assert.Single(_builder.PlaceholderTables(profile, TemplateAuthorPromptShape.ExcelList));
        Assert.True(excel.ExcelColumns);
        Assert.Contains(excel.Rows, row => row.Code == "PLN" && row.Write == "{{.PLN}}");
    }

    [Fact]
    public void A_profile_that_does_not_collect_salary_omits_those_codes()
    {
        var profile = FullProfile("Case");
        profile.RequirePersonSalary = false;

        var file = _builder.Build(profile, TemplateAuthorPromptShape.OneDocumentPerPerson);

        Assert.DoesNotContain("| CSAL |", file.Markdown);
        Assert.DoesNotContain("| CCUR |", file.Markdown);
        Assert.Contains("| PLN |", file.Markdown);
    }

    private static ApplicationProfile FullProfile(string name) =>
        new()
        {
            Name = name,
            RequirePersonPassport = true,
            RequirePersonVisa = true,
            RequirePersonEducation = true,
            RequireAddress1 = true,
            RequirePersonPosition = true,
            RequirePersonSalary = true,
            RequirePersonMedical = true,
            RequirePersonInvitationItem = true,
            RequirePersonWorkPermitItem = true,
            RequirePersonBorderZoneItem = true,
            RequirePersonRejectionItem = true,
            RequirePersonTravelHistory = true,
        };
}
