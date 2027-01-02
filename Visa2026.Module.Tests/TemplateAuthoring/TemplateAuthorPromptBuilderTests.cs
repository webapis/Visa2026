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
        Assert.Contains("Keep the original layout. Do not move paragraphs", file.Markdown);
        Assert.Contains("Set the page size to A4 portrait.", file.Markdown);
        Assert.Contains("Set the page margins to left 3 cm, right 1 cm, top 2 cm, and bottom 2.65 cm.", file.Markdown);
        Assert.Contains("Set the font to Times New Roman at 16 point on every text.", file.Markdown);
        Assert.Contains("A right-aligned line stays right-aligned", file.Markdown);
        Assert.Contains("A justified line stays justified", file.Markdown);
        Assert.Contains("Keep the line breaks and the paragraph spacing from the yellow-marked letter.", file.Markdown);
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

        Assert.Contains("Keep the original layout.", file.Markdown);
        Assert.Contains("Do not move cells", file.Markdown);
        Assert.Contains("Set the left, right, top, and bottom page margins to 0.64 cm (0.25 inch)", file.Markdown);
        Assert.Contains("moves the last person to the next page, with the table header above and the signatory below", file.Markdown);
        Assert.Contains("Set the font to Times New Roman at 11 point on every cell in the table and on the rows above the table.", file.Markdown);
        Assert.Contains("Repeat only the table-header rows at the top of the second page and every later page", file.Markdown);
        Assert.Contains("Do not repeat the letter heading or the list title.", file.Markdown);
        Assert.Contains("Set the font to Times New Roman at 18 point on every cell below the table", file.Markdown);
        Assert.Contains("Turn wrap text on for every cell.", file.Markdown);
        Assert.Contains("{{.PDBT}}", file.Markdown);
        Assert.Contains("{{.PPN}}", file.Markdown);
        Assert.Contains("{{.EGLV}}.", file.Markdown);
        Assert.Contains("Auto-fit every column width and every row height", file.Markdown);
        Assert.Contains("including the column-header row", file.Markdown);
        Assert.Contains("every row above the table", file.Markdown);
        Assert.Contains("every row below the table", file.Markdown);
        Assert.Contains("Each of those rows grows or shrinks to its text", file.Markdown);
        Assert.Contains("Stretch the table to use as much of the page width as possible", file.Markdown);
        Assert.Contains("Do not stretch a column to fill the page", file.Markdown);
        Assert.Contains("the rows above the table, the rows below the table, or data row heights by hand", file.Markdown);
        Assert.Contains("Match Example A, the correct preview", file.Markdown);
        Assert.Contains("image-0494b77b-3d4c-45ee-a0cd-9f84b9ac11b5.png", file.Markdown);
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
        Assert.Contains("Türkmenistandaky salgysy", file.Markdown);
        Assert.Contains("write `{{.ADRS}}` only.", file.Markdown);
        Assert.Contains("Address 2 is optional.", file.Markdown);
        Assert.Contains("not from the case Address 1 or Address 2", file.Markdown);
        Assert.Contains("Do not write `{{.BTAD}}`", file.Markdown);
        Assert.Contains("{{.PBZLN}}", file.Markdown);
        Assert.Contains("Do not write `{{.ABZLN}}`", file.Markdown);
        Assert.Contains("| # | Column header | Sample | Will write | Prints |", file.Markdown);
    }

    [Fact]
    public void Word_list_puts_the_loop_on_the_person_row_and_keeps_photos()
    {
        var file = _builder.Build(FullProfile("Case"), TemplateAuthorPromptShape.WordList);

        Assert.EndsWith("-word-list.md", file.FileName);
        Assert.Contains("Visa2026 template prompt — Word list", file.Markdown);
        Assert.Contains("Microsoft Word (.docx)", file.Markdown);
        Assert.Contains("{{#ds.rows}}", file.Markdown);
        Assert.Contains("{{/ds.rows}}", file.Markdown);
        Assert.Contains("| PLN | {{.PLN}} |", file.Markdown);
        Assert.Contains("| PPH | {{IMAGE:PPH}} |", file.Markdown);
        Assert.Contains("at the end of the last cell of that same person row", file.Markdown);
        Assert.Contains("Also read that cell's **column header**.", file.Markdown);
        Assert.Contains("**Repeat Header Rows**", file.Markdown);
        Assert.Contains("do not repeat the letter heading or the list title.", file.Markdown);
        Assert.Contains("| PGNI | {{.PGNI}} |", file.Markdown);
        Assert.Contains("| # | Column header | Sample | Will write | Prints |", file.Markdown);
        Assert.Contains("{{.PBZLN}}", file.Markdown);
        Assert.DoesNotContain("Set the page size to A4 portrait.", file.Markdown);
        Assert.DoesNotContain("Times New Roman at 11 point", file.Markdown);
        Assert.Equal("People — one row or document per person", file.UploadDataLabel);
    }

    [Theory]
    [InlineData(TemplateAuthorPromptShape.ExcelList)]
    [InlineData(TemplateAuthorPromptShape.WordList)]
    public void List_prompts_use_the_gender_letter_only_when_the_sample_is_one_letter(TemplateAuthorPromptShape shape)
    {
        var file = _builder.Build(FullProfile("Case"), shape);

        Assert.Contains("| PGND | {{.PGND}} |", file.Markdown);
        Assert.Contains("| PGNI | {{.PGNI}} |", file.Markdown);
        Assert.Contains("Write `{{.PGND}}` for gender.", file.Markdown);
        Assert.Contains("Write `{{.PGNI}}` only when the yellow sample in the submitted file is the single letter `E` or `A`.", file.Markdown);
    }

    [Fact]
    public void Borcnama_prints_one_file_per_person_with_case_and_person_tokens()
    {
        var file = _builder.Build(FullProfile("Case"), TemplateAuthorPromptShape.Borcnama);

        Assert.EndsWith("-borcnama.md", file.FileName);
        Assert.Contains("Visa2026 template prompt — BORÇNAMA", file.Markdown);
        Assert.Contains("one Word file for each selected person", file.Markdown);
        Assert.Contains("Do not add `{{#ds.rows}}`", file.Markdown);
        Assert.Contains("| ACNAM | {{ds.ACNAM}} |", file.Markdown);
        Assert.Contains("| PFN | {{.PFN}} |", file.Markdown);
        Assert.Contains("| PDBT | {{.PDBT}} |", file.Markdown);
        Assert.Contains("| CHFN | {{ds.CHFN}} |", file.Markdown);
        Assert.Contains("| RPFN | {{ds.RPFN}} |", file.Markdown);
        Assert.Contains("Write `{{ds.ACNAM}}` there.", file.Markdown);
        Assert.Contains("Do not write `{{ds.ACADR}}` on that line.", file.Markdown);
        Assert.Contains("The finished BORÇNAMA is one A4 portrait page.", file.Markdown);
        Assert.Contains("Keep the font sizes, the page margins, the line breaks, and the paragraph spacing from the yellow-marked file.", file.Markdown);
        Assert.Contains("until the whole form fits on page 1", file.Markdown);
        Assert.Contains("The returned file is one A4 page.", file.Markdown);
        Assert.DoesNotContain("Set the font to Times New Roman at 16 point on every text.", file.Markdown);
        Assert.DoesNotContain("Set the page margins to left 3 cm, right 1 cm, top 2 cm, and bottom 2.65 cm.", file.Markdown);
        Assert.DoesNotContain("{{#ds.rows}}` in its **own paragraph**", file.Markdown);
        Assert.Equal("Both", file.UploadDataLabel);

        var tables = _builder.PlaceholderTables(FullProfile("Case"), TemplateAuthorPromptShape.Borcnama);
        Assert.Equal(2, tables.Count);
        Assert.Contains(tables[0].Rows, row => row.Code == "ACNAM" && row.Write == "{{ds.ACNAM}}");
        Assert.Contains(tables[1].Rows, row => row.Code == "PFN" && row.Write == "{{.PFN}}");

        var invitation = FullProfile("Çakylyk Almak");
        invitation.Code = EmployeeInvitationLetterPrompt.ProfileCode;
        var invitationBorcnama = _builder.Build(invitation, TemplateAuthorPromptShape.Borcnama);
        Assert.Contains("| PFN | {{.PFN}} |", invitationBorcnama.Markdown);
        Assert.DoesNotContain("employee invitation letter", invitationBorcnama.Markdown);
    }

    [Fact]
    public void Sahsy_kagyz_prints_one_file_per_person_with_form_fields()
    {
        var file = _builder.Build(FullProfile("Case"), TemplateAuthorPromptShape.SahsyKagyz);

        Assert.EndsWith("-sahsy-kagyz.md", file.FileName);
        Assert.Contains("Visa2026 template prompt — ŞAHSY KAGYZ", file.Markdown);
        Assert.Contains("one Word file for each selected person", file.Markdown);
        Assert.Contains("Set the font to Times New Roman at 16 point on every text.", file.Markdown);
        Assert.Contains("Do not add `{{#ds.rows}}`", file.Markdown);
        Assert.Contains("| PFN | {{.PFN}} |", file.Markdown);
        Assert.Contains("| SKFM | {{.SKFM}} |", file.Markdown);
        Assert.Contains("| POSN | {{.POSN}} |", file.Markdown);
        Assert.Contains("| PPH | {{IMAGE:PPH}} |", file.Markdown);
        Assert.Contains("| ACNAM | {{ds.ACNAM}} |", file.Markdown);
        Assert.Contains("| ACPOS | {{ds.ACPOS}} |", file.Markdown);
        Assert.Contains("| ACFNM | {{ds.ACFNM}} |", file.Markdown);
        Assert.Contains("Write `{{.POSN}}`. Do not write `{{.RGEL}}` there.", file.Markdown);
        Assert.Contains("Write `{{.SKFM}}`. Do not write `{{.PVFM}}`.", file.Markdown);
        Assert.Contains("`{{.PDBT}}`, `{{.PCBC}}`, `{{.PBPL}}`", file.Markdown);
        Assert.Equal("Both", file.UploadDataLabel);

        var tables = _builder.PlaceholderTables(FullProfile("Case"), TemplateAuthorPromptShape.SahsyKagyz);
        Assert.Equal(2, tables.Count);
        Assert.Contains(tables[0].Rows, row => row.Code == "ACNAM" && row.Write == "{{ds.ACNAM}}");
        Assert.Contains(tables[1].Rows, row => row.Code == "PFN" && row.Write == "{{.PFN}}");
        Assert.Contains(tables[1].Rows, row => row.Code == "SKFM" && row.Write == "{{.SKFM}}");

        var invitation = FullProfile("Çakylyk Almak");
        invitation.Code = EmployeeInvitationLetterPrompt.ProfileCode;
        var invitationForm = _builder.Build(invitation, TemplateAuthorPromptShape.SahsyKagyz);
        Assert.Contains("| PFN | {{.PFN}} |", invitationForm.Markdown);
        Assert.Contains("| SKFM | {{.SKFM}} |", invitationForm.Markdown);
        Assert.DoesNotContain("employee invitation letter", invitationForm.Markdown);
    }

    [Fact]
    public void Header_with_people_lists_the_letter_once_and_the_repeating_row()
    {
        var file = _builder.Build(FullProfile("Case"), TemplateAuthorPromptShape.HeaderWithPeopleList);

        Assert.Contains("{{ds.AFNUM}}", file.Markdown);
        Assert.Contains("{{.PLN}}", file.Markdown);
        Assert.Contains("{{#ds.rows}}", file.Markdown);
        Assert.Contains("{{IMAGE:PPH}}", file.Markdown);
        Assert.Equal("Case and people", file.UploadDataLabel);
        Assert.DoesNotContain("| SRNUM |", file.Markdown);
        Assert.DoesNotContain("| SRCNT |", file.Markdown);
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

        var word = Assert.Single(_builder.PlaceholderTables(profile, TemplateAuthorPromptShape.WordList));
        Assert.True(word.ExcelColumns);
        Assert.Contains(word.Rows, row => row.Code == "PLN" && row.Write == "{{.PLN}}");
        Assert.Contains(word.Rows, row => row.Code == "PPH" && row.Write == "{{IMAGE:PPH}}");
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

    [Fact]
    public void Every_profile_offers_the_list_prompts_and_written_letters_add_the_case_header()
    {
        var invitation = FullProfile("Çakylyk Almak");
        invitation.Code = EmployeeInvitationLetterPrompt.ProfileCode;
        Assert.Empty(TemplateAuthorPromptCatalog.ForProfile(invitation));
        Assert.Equal(
            [TemplateAuthorPromptShape.CaseHeader, TemplateAuthorPromptShape.WordList, TemplateAuthorPromptShape.ExcelList],
            TemplateAuthorPromptCatalog.ClonableForProfile(invitation));

        var extension = FullProfile("Wiza we Iş Rugsatnamasyny Uzaltmak");
        extension.Code = VisaWorkPermitExtensionLetterPrompt.ProfileCode;
        Assert.Empty(TemplateAuthorPromptCatalog.ForProfile(extension));
        Assert.Equal(
            [TemplateAuthorPromptShape.CaseHeader, TemplateAuthorPromptShape.WordList, TemplateAuthorPromptShape.ExcelList, TemplateAuthorPromptShape.ExcelListGurlusyk, TemplateAuthorPromptShape.ExcelListGurlusykElektron],
            TemplateAuthorPromptCatalog.ClonableForProfile(extension));
        Assert.Equal(
            [TemplateAuthorPromptShape.Borcnama, TemplateAuthorPromptShape.SahsyKagyz],
            TemplateAuthorPromptCatalog.Shared);
        var invitationWorkPermit = FullProfile("Çakylyk we Iş Rugsatnamasyny Almak");
        invitationWorkPermit.Code = GurlusykListPrompt.InvitationWorkPermitProfileCode;
        Assert.Equal(
            [TemplateAuthorPromptShape.WordList, TemplateAuthorPromptShape.ExcelList],
            TemplateAuthorPromptCatalog.ForProfile(invitationWorkPermit));
        Assert.Equal(
            [TemplateAuthorPromptShape.ExcelListGurlusyk, TemplateAuthorPromptShape.ExcelListGurlusykElektron],
            TemplateAuthorPromptCatalog.ClonableForProfile(invitationWorkPermit));

        var passportChange = FullProfile("Wizany KP>Täze Pasporta Geçirmek");
        passportChange.Code = PassportChangeLetterPrompt.ProfileCode;
        Assert.Equal(
            [TemplateAuthorPromptShape.CaseHeader, TemplateAuthorPromptShape.WordList, TemplateAuthorPromptShape.ExcelList],
            TemplateAuthorPromptCatalog.ForProfile(passportChange));
        Assert.Empty(TemplateAuthorPromptCatalog.ClonableForProfile(passportChange));

        var cancelVisaWorkPermit = FullProfile("Wiza we Iş Rugsatnamany Ýatyrmak");
        cancelVisaWorkPermit.Code = CancelVisaWorkPermitLetterPrompt.ProfileCode;
        Assert.Equal(
            [TemplateAuthorPromptShape.CaseHeader, TemplateAuthorPromptShape.WordList, TemplateAuthorPromptShape.ExcelList],
            TemplateAuthorPromptCatalog.ForProfile(cancelVisaWorkPermit));
        Assert.Empty(TemplateAuthorPromptCatalog.ClonableForProfile(cancelVisaWorkPermit));

        var cancelInvitationWorkPermit = FullProfile("Çakylyk we Iş Rugsatnamasyny Ýatyrmak");
        cancelInvitationWorkPermit.Code = CancelInvitationWorkPermitLetterPrompt.ProfileCode;
        Assert.Equal(
            [TemplateAuthorPromptShape.CaseHeader, TemplateAuthorPromptShape.WordList, TemplateAuthorPromptShape.ExcelList],
            TemplateAuthorPromptCatalog.ForProfile(cancelInvitationWorkPermit));
        Assert.Empty(TemplateAuthorPromptCatalog.ClonableForProfile(cancelInvitationWorkPermit));

        var cancelInvitation = FullProfile("Çakylygy Ýatyrmak");
        cancelInvitation.Code = CancelInvitationLetterPrompt.ProfileCode;
        Assert.Equal(
            [TemplateAuthorPromptShape.CaseHeader, TemplateAuthorPromptShape.WordList, TemplateAuthorPromptShape.ExcelList],
            TemplateAuthorPromptCatalog.ForProfile(cancelInvitation));
        Assert.Empty(TemplateAuthorPromptCatalog.ClonableForProfile(cancelInvitation));

        var changeInvitation = FullProfile("Çakylygy üýtgetmek");
        changeInvitation.Code = ChangeInvitationLetterPrompt.ProfileCode;
        Assert.Equal(
            [TemplateAuthorPromptShape.CaseHeader, TemplateAuthorPromptShape.WordList, TemplateAuthorPromptShape.ExcelList],
            TemplateAuthorPromptCatalog.ForProfile(changeInvitation));
        Assert.Empty(TemplateAuthorPromptCatalog.ClonableForProfile(changeInvitation));

        var otherExtension = FullProfile("Iş Rugsatnamasyny Uzaltmak");
        otherExtension.Code = "workpermit_extension";
        Assert.Equal(
            [TemplateAuthorPromptShape.WordList, TemplateAuthorPromptShape.ExcelList],
            TemplateAuthorPromptCatalog.ForProfile(otherExtension));
        Assert.Empty(TemplateAuthorPromptCatalog.ClonableForProfile(otherExtension));

        var seretmezlik = FullProfile("Seretmezlik");
        seretmezlik.Code = SeretmezlikLetterPrompt.ProfileCode;
        seretmezlik.RequireTargetApplicationProfileInstance = true;
        Assert.Equal(
            [TemplateAuthorPromptShape.WordList, TemplateAuthorPromptShape.ExcelList],
            TemplateAuthorPromptCatalog.ForProfile(seretmezlik));
        Assert.Equal(
            [TemplateAuthorPromptShape.HeaderWithPeopleList],
            TemplateAuthorPromptCatalog.ClonableForProfile(seretmezlik));

        Assert.Empty(TemplateAuthorPromptCatalog.ForProfile(null));
        Assert.Empty(TemplateAuthorPromptCatalog.ClonableForProfile(null));
    }

    [Theory]
    [InlineData("get_invitation")]
    [InlineData("extend_visa_wp")]
    [InlineData("workpermit_extension")]
    [InlineData("check_out")]
    [InlineData("cancel_visa_wp")]
    [InlineData("cancel_invitation_wp")]
    [InlineData("cancel_invitation")]
    [InlineData("change_invitation")]
    public void List_prompts_carry_the_page_rules_for_every_application_type(string code)
    {
        var profile = FullProfile("Case");
        profile.Code = code;
        var offered = TemplateAuthorPromptCatalog.ForProfile(profile)
            .Concat(TemplateAuthorPromptCatalog.ClonableForProfile(profile))
            .ToList();
        Assert.Contains(TemplateAuthorPromptShape.ExcelList, offered);
        Assert.Contains(TemplateAuthorPromptShape.WordList, offered);

        const string lastPerson = "moves the last person to the next page, with the table header above and the signatory below";
        var excel = _builder.Build(profile, TemplateAuthorPromptShape.ExcelList).Markdown;
        Assert.Contains(lastPerson, excel);
        Assert.Contains("Set the left, right, top, and bottom page margins to 0.64 cm (0.25 inch)", excel);

        var word = _builder.Build(profile, TemplateAuthorPromptShape.WordList).Markdown;
        Assert.Contains(lastPerson, word);
        Assert.Contains("Do not set **Keep with next** on the row with the placeholders.", word);
    }

    [Fact]
    public void Passport_change_letter_keeps_the_case_number_date_and_person_count()
    {
        var profile = FullProfile("Wizany KP>Täze Pasporta Geçirmek");
        profile.Code = PassportChangeLetterPrompt.ProfileCode;

        var header = _builder.Build(profile, TemplateAuthorPromptShape.CaseHeader);
        Assert.EndsWith("-case-header.md", header.FileName);
        Assert.Contains("| AFNUM | {{ds.AFNUM}} |", header.Markdown);
        Assert.Contains("| 12/-2489 |", header.Markdown);
        Assert.Contains("Write {{ds.AFNUM}}", header.Markdown);
        Assert.Contains("| ADAT | {{ds.ADAT}} |", header.Markdown);
        Assert.Contains("| 22.12.2026 |", header.Markdown);
        Assert.Contains("| TPCNT |", header.Markdown);
        Assert.Contains("| 1 |", header.Markdown);
        Assert.Contains("| TPCTX |", header.Markdown);
        Assert.Contains("| bir |", header.Markdown);
        Assert.Contains("passport-change letter", header.Markdown);
        Assert.Contains("The signatory position and the signatory name stay as printed.", header.Markdown);
        Assert.Contains("Set the font to Times New Roman at 16 point on every text.", header.Markdown);
        Assert.DoesNotContain("| PLN |", header.Markdown);
        Assert.DoesNotContain("| ACPOS |", header.Markdown);
        Assert.DoesNotContain("| ACFNM |", header.Markdown);
        Assert.DoesNotContain("| VPER |", header.Markdown);
        Assert.Contains("Do not add `{{#ds.rows}}`", header.Markdown);
        Assert.Equal("Case header — one document per case", header.UploadDataLabel);
    }

    [Fact]
    public void Change_invitation_letter_keeps_the_invitation_date_and_number()
    {
        var profile = FullProfile("Çakylygy üýtgetmek");
        profile.Code = ChangeInvitationLetterPrompt.ProfileCode;

        var header = _builder.Build(profile, TemplateAuthorPromptShape.CaseHeader);
        Assert.EndsWith("-case-header.md", header.FileName);
        Assert.Contains("| AFNUM | {{ds.AFNUM}} |", header.Markdown);
        Assert.Contains("| 3/-352 |", header.Markdown);
        Assert.Contains("Write {{ds.AFNUM}}", header.Markdown);
        Assert.Contains("| ADAT | {{ds.ADAT}} |", header.Markdown);
        Assert.Contains("| 02.03.2026 |", header.Markdown);
        Assert.Contains("| TPCNT |", header.Markdown);
        Assert.Contains("| 1 |", header.Markdown);
        Assert.Contains("| TPCTX |", header.Markdown);
        Assert.Contains("| bir |", header.Markdown);
        Assert.Contains("| INVS | {{ds.INVS}} |", header.Markdown);
        Assert.Contains("| 26.02.2026 |", header.Markdown);
        Assert.Contains("| INVN | {{ds.INVN}} |", header.Markdown);
        Assert.Contains("| CO0205017 |", header.Markdown);
        Assert.Contains("change-invitation letter", header.Markdown);
        Assert.Contains("Write {{ds.INVS}}", header.Markdown);
        Assert.Contains("Do not write {{.INVS}}", header.Markdown);
        Assert.Contains("Write {{ds.INVN}}", header.Markdown);
        Assert.Contains("The signatory position and the signatory name stay as printed.", header.Markdown);
        Assert.Contains("Set the font to Times New Roman at 16 point on every text.", header.Markdown);
        Assert.DoesNotContain("| PLN |", header.Markdown);
        Assert.DoesNotContain("| ACPOS |", header.Markdown);
        Assert.DoesNotContain("| ACFNM |", header.Markdown);
        Assert.DoesNotContain("| INVE |", header.Markdown);
        Assert.Contains("Do not add `{{#ds.rows}}`", header.Markdown);
        Assert.Equal("Case header — one document per case", header.UploadDataLabel);

        var other = _builder.Build(FullProfile("Case"), TemplateAuthorPromptShape.CaseHeader);
        Assert.DoesNotContain("change-invitation letter", other.Markdown);
    }

    [Fact]
    public void Change_invitation_lists_map_the_yellow_columns()
    {
        var profile = FullProfile("Çakylygy üýtgetmek");
        profile.Code = ChangeInvitationListPrompt.ProfileCode;

        var excel = _builder.Build(profile, TemplateAuthorPromptShape.ExcelList);
        var codes = _builder.PlaceholderTables(profile, TemplateAuthorPromptShape.ExcelList)[0].Rows
            .Select(static row => row.Code)
            .ToHashSet();

        Assert.All(ChangeInvitationListPrompt.Codes(), code => Assert.Contains(code, codes));
        Assert.Contains("Columns of the change-invitation list", excel.Markdown);
        Assert.Contains("| Wezipesi | `{{.RGEL}}` |", excel.Markdown);
        Assert.Contains("| Bilimi we okan ýeri | `{{.EGIY}}` |", excel.Markdown);
        Assert.Contains("| Bilimine görä hünäri | `{{.FMESP}}` |", excel.Markdown);
        Assert.Contains("| Barjak serhet ýakasy | `{{.PBZLN}}` |", excel.Markdown);
        Assert.Contains("Write `{{.EGIY}}` only.", excel.Markdown);
        Assert.Contains("Write `{{.RGEL}}`. Do not write `{{.POSN}}`", excel.Markdown);
        Assert.Contains("Write `{{.PBZLN}}`. Do not write `{{.ABZLN}}`.", excel.Markdown);
        Assert.Contains("The position and the name below the table stay as printed", excel.Markdown);
        Assert.Contains("| EGIY |", excel.Markdown);
        Assert.Contains("The column-header row has **no background color**.", excel.Markdown);
        Assert.DoesNotContain("| Barjak serhet ýakasy | `{{.ABZLN}}` |", excel.Markdown);
        Assert.Contains("On that data row, write person placeholders as the column table below", excel.Markdown);
        Assert.Contains("page margins to 0.64 cm (0.25 inch)", excel.Markdown);
        Assert.Contains("moves the last person to the next page", excel.Markdown);

        var word = _builder.Build(profile, TemplateAuthorPromptShape.WordList);
        Assert.Contains("Columns of the change-invitation list", word.Markdown);
        Assert.Contains("| Wezipesi | `{{.RGEL}}` |", word.Markdown);
        Assert.Contains("| Barjak serhet ýakasy | `{{.PBZLN}}` |", word.Markdown);
        Assert.Contains("at the end of the last cell of that same person row", word.Markdown);
        Assert.Contains("On that person row, write person placeholders as the column table below", word.Markdown);

        var other = _builder.Build(FullProfile("Case"), TemplateAuthorPromptShape.ExcelList);
        Assert.DoesNotContain("Columns of the change-invitation list", other.Markdown);
        Assert.Contains("Keep a single data row.", other.Markdown);
    }

    [Fact]
    public void Cancel_visa_work_permit_letter_keeps_the_three_counts_and_the_signatory()
    {
        var profile = FullProfile("Wiza we Iş Rugsatnamany Ýatyrmak");
        profile.Code = CancelVisaWorkPermitLetterPrompt.ProfileCode;

        var header = _builder.Build(profile, TemplateAuthorPromptShape.CaseHeader);
        Assert.EndsWith("-case-header.md", header.FileName);
        Assert.Contains("| AFNUM | {{ds.AFNUM}} |", header.Markdown);
        Assert.Contains("| YAT-2402 |", header.Markdown);
        Assert.Contains("| ADAT | {{ds.ADAT}} |", header.Markdown);
        Assert.Contains("| 24.12.2026 |", header.Markdown);
        Assert.Contains("| TPCNT |", header.Markdown);
        Assert.Contains("| 1 |", header.Markdown);
        Assert.Contains("| TPCTX |", header.Markdown);
        Assert.Contains("| bir |", header.Markdown);
        Assert.Contains("| CVCNT | {{ds.CVCNT}} |", header.Markdown);
        Assert.Contains("| CVCTX | {{ds.CVCTX}} |", header.Markdown);
        Assert.Contains("| iki |", header.Markdown);
        Assert.Contains("| CWCNT | {{ds.CWCNT}} |", header.Markdown);
        Assert.Contains("| CWCTX | {{ds.CWCTX}} |", header.Markdown);
        Assert.Contains("| ACPOS | {{ds.ACPOS}} |", header.Markdown);
        Assert.Contains("| ACFNM | {{ds.ACFNM}} |", header.Markdown);
        Assert.Contains("visa and work-permit cancellation letter", header.Markdown);
        Assert.Contains("The signatory position is {{ds.ACPOS}}.", header.Markdown);
        Assert.Contains("Do not use the person count for the visa count or the work-permit count.", header.Markdown);
        Assert.DoesNotContain("| PLN |", header.Markdown);
        Assert.DoesNotContain("| CVNB |", header.Markdown);
        Assert.Contains("Do not add `{{#ds.rows}}`", header.Markdown);
        Assert.Equal("Case header — one document per case", header.UploadDataLabel);

        var excel = _builder.Build(profile, TemplateAuthorPromptShape.ExcelList);
        Assert.Contains("| AS-№ | `{{.CWAB}}` |", excel.Markdown);
    }

    [Fact]
    public void Cancel_invitation_work_permit_letter_keeps_the_three_counts_and_printed_signatory()
    {
        var profile = FullProfile("Çakylyk we Iş Rugsatnamasyny Ýatyrmak");
        profile.Code = CancelInvitationWorkPermitLetterPrompt.ProfileCode;

        var header = _builder.Build(profile, TemplateAuthorPromptShape.CaseHeader);
        Assert.EndsWith("-case-header.md", header.FileName);
        Assert.Contains("| AFNUM | {{ds.AFNUM}} |", header.Markdown);
        Assert.Contains("| 2/-276 |", header.Markdown);
        Assert.Contains("Write {{ds.AFNUM}}", header.Markdown);
        Assert.Contains("| ADAT | {{ds.ADAT}} |", header.Markdown);
        Assert.Contains("| 17.02.2026 |", header.Markdown);
        Assert.Contains("| TPCNT |", header.Markdown);
        Assert.Contains("| 1 |", header.Markdown);
        Assert.Contains("| TPCTX |", header.Markdown);
        Assert.Contains("| bir |", header.Markdown);
        Assert.Contains("| CWCNT | {{ds.CWCNT}} |", header.Markdown);
        Assert.Contains("| CWCTX | {{ds.CWCTX}} |", header.Markdown);
        Assert.Contains("| CICNT | {{ds.CICNT}} |", header.Markdown);
        Assert.Contains("| CICTX | {{ds.CICTX}} |", header.Markdown);
        Assert.Contains("invitation and work-permit cancellation letter", header.Markdown);
        Assert.Contains("migrasiýa gullugynyň başlygyna", header.Markdown);
        Assert.Contains("The signatory position and the signatory name stay as printed.", header.Markdown);
        Assert.Contains("Do not write {{ds.ACPOS}} or {{ds.ACFNM}}.", header.Markdown);
        Assert.Contains("Do not use the person count for the work-permit count or the invitation count.", header.Markdown);
        Assert.Contains("Set the font to Times New Roman at 16 point on every text.", header.Markdown);
        Assert.DoesNotContain("| PLN |", header.Markdown);
        Assert.DoesNotContain("| ACPOS |", header.Markdown);
        Assert.DoesNotContain("| ACFNM |", header.Markdown);
        Assert.DoesNotContain("| INVN |", header.Markdown);
        Assert.Contains("Do not add `{{#ds.rows}}`", header.Markdown);
        Assert.Equal("Case header — one document per case", header.UploadDataLabel);

        var other = _builder.Build(FullProfile("Case"), TemplateAuthorPromptShape.CaseHeader);
        Assert.DoesNotContain("invitation and work-permit cancellation letter", other.Markdown);
    }

    [Fact]
    public void Cancel_invitation_letter_keeps_the_person_and_invitation_counts_and_printed_signatory()
    {
        var profile = FullProfile("Çakylygy Ýatyrmak");
        profile.Code = CancelInvitationLetterPrompt.ProfileCode;

        var header = _builder.Build(profile, TemplateAuthorPromptShape.CaseHeader);
        Assert.EndsWith("-case-header.md", header.FileName);
        Assert.Contains("| AFNUM | {{ds.AFNUM}} |", header.Markdown);
        Assert.Contains("| 2/-276 |", header.Markdown);
        Assert.Contains("Write {{ds.AFNUM}}", header.Markdown);
        Assert.Contains("| ADAT | {{ds.ADAT}} |", header.Markdown);
        Assert.Contains("| 17.02.2026 |", header.Markdown);
        Assert.Contains("| TPCNT |", header.Markdown);
        Assert.Contains("| 1 |", header.Markdown);
        Assert.Contains("| TPCTX |", header.Markdown);
        Assert.Contains("| bir |", header.Markdown);
        Assert.Contains("| CICNT | {{ds.CICNT}} |", header.Markdown);
        Assert.Contains("| CICTX | {{ds.CICTX}} |", header.Markdown);
        Assert.Contains("invitation cancellation letter", header.Markdown);
        Assert.Contains("migrasiýa gullugynyň başlygyna", header.Markdown);
        Assert.Contains("The signatory position and the signatory name stay as printed.", header.Markdown);
        Assert.Contains("Do not write {{ds.ACPOS}} or {{ds.ACFNM}}.", header.Markdown);
        Assert.Contains("Do not use the person count for the invitation count.", header.Markdown);
        Assert.Contains("The invitation count is the total of linked invitations.", header.Markdown);
        Assert.Contains("Set the font to Times New Roman at 16 point on every text.", header.Markdown);
        Assert.DoesNotContain("| PLN |", header.Markdown);
        Assert.DoesNotContain("| ACPOS |", header.Markdown);
        Assert.DoesNotContain("| ACFNM |", header.Markdown);
        Assert.DoesNotContain("| CWCNT |", header.Markdown);
        Assert.DoesNotContain("| INVN |", header.Markdown);
        Assert.Contains("Do not add `{{#ds.rows}}`", header.Markdown);
        Assert.Equal("Case header — one document per case", header.UploadDataLabel);

        var other = _builder.Build(FullProfile("Case"), TemplateAuthorPromptShape.CaseHeader);
        Assert.DoesNotContain("This prompt is the invitation cancellation letter.", other.Markdown);
    }

    [Fact]
    public void Seretmezlik_letter_uses_the_source_case_and_numbered_people()
    {
        var profile = FullProfile("Seretmezlik");
        profile.Code = SeretmezlikLetterPrompt.ProfileCode;
        profile.RequireTargetApplicationProfileInstance = true;
        profile.RequirePersonPassport = true;

        var letter = _builder.Build(profile, TemplateAuthorPromptShape.HeaderWithPeopleList);
        Assert.EndsWith("-header-with-people.md", letter.FileName);
        Assert.Contains("| AFNUM | {{ds.AFNUM}} |", letter.Markdown);
        Assert.Contains("| 02/-06 |", letter.Markdown);
        Assert.Contains("| ADAT | {{ds.ADAT}} |", letter.Markdown);
        Assert.Contains("| 10.02.2026 |", letter.Markdown);
        Assert.Contains("| SRNUM | {{ds.SRNUM}} |", letter.Markdown);
        Assert.Contains("| 7/3722 |", letter.Markdown);
        Assert.Contains("| SRDAT | {{ds.SRDAT}} |", letter.Markdown);
        Assert.Contains("| 22.09.2026 |", letter.Markdown);
        Assert.Contains("| SRVPR | {{ds.SRVPR}} |", letter.Markdown);
        Assert.Contains("| 6 (alty) aý |", letter.Markdown);
        Assert.Contains("| SRCNT | {{ds.SRCNT}} |", letter.Markdown);
        Assert.Contains("| 16 |", letter.Markdown);
        Assert.Contains("| RNUM | {{.RNUM}} |", letter.Markdown);
        Assert.Contains("| PFN | {{.PFN}} |", letter.Markdown);
        Assert.Contains("| Celil Kocaeli |", letter.Markdown);
        Assert.Contains("| PPN | {{.PPN}} |", letter.Markdown);
        Assert.Contains("| U32377166 |", letter.Markdown);
        Assert.Contains("This prompt is the Seretmezlik letter.", letter.Markdown);
        Assert.Contains("Data is Case and people.", letter.Markdown);
        Assert.Contains("Write {{ds.SRDAT}}", letter.Markdown);
        Assert.Contains("Write {{ds.SRNUM}}", letter.Markdown);
        Assert.Contains("Write {{ds.SRVPR}}", letter.Markdown);
        Assert.Contains("Write {{ds.SRCNT}}", letter.Markdown);
        Assert.Contains("{{.RNUM}}. {{.PFN}}-{{.PPN}}", letter.Markdown);
        Assert.Contains("The recipient, the contractor ministry name, the visa and work-permit extension sentence, and the signatory stay as printed.", letter.Markdown);
        Assert.Contains("Do not write {{ds.ACPOS}} or {{ds.ACFNM}}.", letter.Markdown);
        Assert.Contains("{{#ds.rows}}", letter.Markdown);
        Assert.DoesNotContain("| TPCNT |", letter.Markdown);
        Assert.DoesNotContain("| VPER |", letter.Markdown);
        Assert.DoesNotContain("| PLN |", letter.Markdown);
        Assert.DoesNotContain("| ACPOS |", letter.Markdown);
        Assert.DoesNotContain("| ACFNM |", letter.Markdown);
        Assert.Equal("Case and people", letter.UploadDataLabel);

        var other = _builder.Build(FullProfile("Case"), TemplateAuthorPromptShape.HeaderWithPeopleList);
        Assert.DoesNotContain("This prompt is the Seretmezlik letter.", other.Markdown);
        Assert.DoesNotContain("| SRNUM |", other.Markdown);
    }

    [Fact]
    public void Cancel_invitation_work_permit_lists_map_the_yellow_columns()
    {
        var profile = FullProfile("Çakylyk we Iş Rugsatnamasyny Ýatyrmak");
        profile.Code = CancelInvitationWorkPermitListPrompt.ProfileCode;
        profile.RequirePersonEducation = false;

        var excel = _builder.Build(profile, TemplateAuthorPromptShape.ExcelList);
        var codes = _builder.PlaceholderTables(profile, TemplateAuthorPromptShape.ExcelList)[0].Rows
            .Select(static row => row.Code)
            .ToHashSet();

        Assert.All(CancelInvitationWorkPermitListPrompt.Codes(), code => Assert.Contains(code, codes));
        Assert.Contains("Columns of the invitation and work-permit cancellation list", excel.Markdown);
        Assert.Contains("| № | `{{.RNUM}}` |", excel.Markdown);
        Assert.Contains("| AS-№ | `{{.CWAB}}` |", excel.Markdown);
        Assert.Contains("| Tassyk-nama belgisi | `{{.CWNB}}` |", excel.Markdown);
        Assert.Contains("| Doglan senesi | `{{.PDBT}}` |", excel.Markdown);
        Assert.Contains("| Doglan ýurdy | `{{.PCBT}}`, `{{.PBPL}}` |", excel.Markdown);
        Assert.Contains("| Pasport belgisi | `{{.PPN}}` |", excel.Markdown);
        Assert.Contains("| Pasportyň möhleti | `{{.PPED}}` |", excel.Markdown);
        Assert.Contains("| Hünäri we bilimi | `{{.EGIY}}` |", excel.Markdown);
        Assert.Contains("Write `{{.EGIY}}` only.", excel.Markdown);
        Assert.DoesNotContain("| Hünäri we bilimi | `{{.EGLV}}`, `{{.EGIY}}` |", excel.Markdown);
        Assert.Contains("| Hereket edýän çägi | `{{.CWLB}}` |", excel.Markdown);
        Assert.Contains("| Rugsat edilen möhleti | `{{.CWEB}}` |", excel.Markdown);
        Assert.Contains("Do not write `{{.CWPB}}`", excel.Markdown);
        Assert.Contains("| Çakylyk belgisi | `{{.CINB}}` |", excel.Markdown);
        Assert.Contains("| Çakylygyň resmileşdirilen senesi | `{{.CISB}}` |", excel.Markdown);
        Assert.Contains("| Çakylygyň möhleti tamamlanýan sene | `{{.CIEB}}` |", excel.Markdown);
        Assert.Contains("Do not write `1)` or `2)`", excel.Markdown);
        Assert.Contains("| EGIY |", excel.Markdown);
        Assert.Contains("| CWEB |", excel.Markdown);
        Assert.Contains("| CINB |", excel.Markdown);
        Assert.Contains("The column-header row has **no background color**.", excel.Markdown);
        Assert.Contains("The position and the name below the table stay as printed", excel.Markdown);
        Assert.Contains("On that data row, write person placeholders as the column table below", excel.Markdown);
        Assert.Contains("page margins to 0.64 cm (0.25 inch)", excel.Markdown);
        Assert.Contains("moves the last person to the next page", excel.Markdown);
        Assert.DoesNotContain("use the **Outside the list** column", excel.Markdown);
        Assert.Equal("People — one row or document per person", excel.UploadDataLabel);

        var word = _builder.Build(profile, TemplateAuthorPromptShape.WordList);
        Assert.Contains("Columns of the invitation and work-permit cancellation list", word.Markdown);
        Assert.Contains("| Rugsat edilen möhleti | `{{.CWEB}}` |", word.Markdown);
        Assert.Contains("| Çakylyk belgisi | `{{.CINB}}` |", word.Markdown);
        Assert.Contains("Do not write `1)` or `2)`", word.Markdown);
        Assert.Contains("at the end of the last cell of that same person row", word.Markdown);
        Assert.Contains("On that person row, write person placeholders as the column table below", word.Markdown);

        foreach (var shape in new[] { TemplateAuthorPromptShape.ExcelList, TemplateAuthorPromptShape.WordList })
        {
            var examples = _builder.PlaceholderTables(profile, shape)[0].Rows;
            Assert.Equal("COO1797500\nCOO200711", examples.Single(static row => row.Code == "CWAB").Example);
            Assert.Equal("COO02058777\nCOO02058801", examples.Single(static row => row.Code == "CINB").Example);
        }

        var other = _builder.Build(FullProfile("Case"), TemplateAuthorPromptShape.ExcelList);
        Assert.DoesNotContain("Columns of the invitation and work-permit cancellation list", other.Markdown);
        Assert.Contains("Keep a single data row.", other.Markdown);
    }

    [Fact]
    public void Cancel_invitation_lists_map_the_yellow_columns()
    {
        var profile = FullProfile("Çakylygy Ýatyrmak");
        profile.Code = CancelInvitationListPrompt.ProfileCode;

        var excel = _builder.Build(profile, TemplateAuthorPromptShape.ExcelList);
        var codes = _builder.PlaceholderTables(profile, TemplateAuthorPromptShape.ExcelList)[0].Rows
            .Select(static row => row.Code)
            .ToHashSet();

        Assert.All(CancelInvitationListPrompt.Codes(), code => Assert.Contains(code, codes));
        Assert.Contains("Columns of the invitation cancellation list", excel.Markdown);
        Assert.Contains("| № | `{{.RNUM}}` |", excel.Markdown);
        Assert.Contains("| Familiýasy | `{{.PLN}}` |", excel.Markdown);
        Assert.Contains("| Ady | `{{.PFNM}}` |", excel.Markdown);
        Assert.Contains("| Doglan senesi | `{{.PDBT}}` |", excel.Markdown);
        Assert.Contains("| Doglan ýurdy | `{{.PCBT}}`, `{{.PBPL}}` |", excel.Markdown);
        Assert.Contains("| Pasport belgisi | `{{.PPN}}` |", excel.Markdown);
        Assert.Contains("| Pasportyň möhleti | `{{.PPED}}` |", excel.Markdown);
        Assert.Contains("| Hünäri we bilimi | `{{.EGIY}}` |", excel.Markdown);
        Assert.Contains("Write `{{.EGIY}}` only.", excel.Markdown);
        Assert.DoesNotContain("| Hünäri we bilimi | `{{.EGLV}}`, `{{.EGIY}}` |", excel.Markdown);
        Assert.Contains("| Çakylyk belgisi | `{{.CINB}}` |", excel.Markdown);
        Assert.Contains("| Çakylygyň resmileşdirilen senesi | `{{.CISB}}` |", excel.Markdown);
        Assert.Contains("| Çakylygyň möhleti tamamlanýan sene | `{{.CIEB}}` |", excel.Markdown);
        Assert.Contains("Do not write `1)` or `2)`", excel.Markdown);
        Assert.Contains("| EGIY |", excel.Markdown);
        Assert.Contains("| CINB |", excel.Markdown);
        Assert.Contains("The column-header row has **no background color**.", excel.Markdown);
        Assert.Contains("The position and the name below the table stay as printed", excel.Markdown);
        Assert.Contains("On that data row, write person placeholders as the column table below", excel.Markdown);
        Assert.Contains("page margins to 0.64 cm (0.25 inch)", excel.Markdown);
        Assert.Contains("moves the last person to the next page", excel.Markdown);
        Assert.DoesNotContain("| AS-№ | `{{.CWAB}}` |", excel.Markdown);
        Assert.DoesNotContain("Write `{{.CWAB}}`", excel.Markdown);
        Assert.DoesNotContain("use the **Outside the list** column", excel.Markdown);
        Assert.Equal("People — one row or document per person", excel.UploadDataLabel);

        var word = _builder.Build(profile, TemplateAuthorPromptShape.WordList);
        Assert.Contains("Columns of the invitation cancellation list", word.Markdown);
        Assert.Contains("| Çakylyk belgisi | `{{.CINB}}` |", word.Markdown);
        Assert.Contains("Do not write `1)` or `2)`", word.Markdown);
        Assert.Contains("at the end of the last cell of that same person row", word.Markdown);
        Assert.Contains("On that person row, write person placeholders as the column table below", word.Markdown);

        foreach (var shape in new[] { TemplateAuthorPromptShape.ExcelList, TemplateAuthorPromptShape.WordList })
        {
            var examples = _builder.PlaceholderTables(profile, shape)[0].Rows;
            Assert.Equal("COO02058777\nCOO02058801", examples.Single(static row => row.Code == "CINB").Example);
        }

        var other = _builder.Build(FullProfile("Case"), TemplateAuthorPromptShape.ExcelList);
        Assert.DoesNotContain("Columns of the invitation cancellation list", other.Markdown);
        Assert.Contains("Keep a single data row.", other.Markdown);
    }

    [Fact]
    public void Visa_and_work_permit_extension_letter_keeps_the_letter_fields()
    {
        var profile = FullProfile("Wiza we Iş Rugsatnamasyny Uzaltmak");
        profile.Code = VisaWorkPermitExtensionLetterPrompt.ProfileCode;

        var header = _builder.Build(profile, TemplateAuthorPromptShape.CaseHeader);
        Assert.Contains("| AFNUM | {{ds.AFNUM}} |", header.Markdown);
        Assert.Contains("| 12/-2197 |", header.Markdown);
        Assert.Contains("Write {{ds.AFNUM}}", header.Markdown);
        Assert.Contains("| ADAT | {{ds.ADAT}} |", header.Markdown);
        Assert.Contains("| 14.12.2026 |", header.Markdown);
        Assert.Contains("| VPER | {{ds.VPER}} |", header.Markdown);
        Assert.Contains("| 6 (alty) aý |", header.Markdown);
        Assert.Contains("| VCAT | {{ds.VCAT}} |", header.Markdown);
        Assert.Contains("| TPCNT |", header.Markdown);
        Assert.Contains("| 2 |", header.Markdown);
        Assert.Contains("| TPCTX |", header.Markdown);
        Assert.Contains("| iki |", header.Markdown);
        Assert.Contains("| Urgency_NameTm |", header.Markdown);
        Assert.Contains("| ACNAM |", header.Markdown);
        Assert.Contains("| CHFN |", header.Markdown);
        Assert.Contains("| ACPOS |", header.Markdown);
        Assert.Contains("| RPFN |", header.Markdown);
        Assert.Contains("visa and work permit extension letter", header.Markdown);
        Assert.Contains("Write {{ds.VPER}}", header.Markdown);
        Assert.Contains("{{ds.TPCNT}}", header.Markdown);
        Assert.Contains("{{ds.TPCTX}}", header.Markdown);
        Assert.DoesNotContain("| PLN |", header.Markdown);
        Assert.DoesNotContain("| BTDCNT |", header.Markdown);
        Assert.DoesNotContain("| FMREL |", header.Markdown);
        Assert.DoesNotContain("| MSRV |", header.Markdown);
        Assert.DoesNotContain("employee invitation letter", header.Markdown);
        Assert.DoesNotContain("30 (otuz) gün", header.Markdown);
        Assert.Equal("Case header — one document per case", header.UploadDataLabel);
    }

    [Theory]
    [InlineData(TemplateAuthorPromptShape.ExcelList)]
    [InlineData(TemplateAuthorPromptShape.WordList)]
    public void Visa_and_work_permit_extension_lists_use_the_linked_work_permit_location(TemplateAuthorPromptShape shape)
    {
        var profile = FullProfile("Wiza we Iş Rugsatnamasyny Uzaltmak");
        profile.Code = VisaWorkPermitExtensionLetterPrompt.ProfileCode;

        var file = _builder.Build(profile, shape);

        Assert.Contains("| PWPLC | {{.PWPLC}} |", file.Markdown);
        Assert.Contains("| PBZLN | {{.PBZLN}} |", file.Markdown);
        Assert.DoesNotContain("| AWPLC |", file.Markdown);
        Assert.DoesNotContain("| ABZLN |", file.Markdown);
        Assert.Contains("| PLN | {{.PLN}} |", file.Markdown);
        Assert.Contains("**Barjak hereket çägi — linked record**", file.Markdown);
        Assert.Contains("write `{{.PWPLC}}`", file.Markdown);
        Assert.Contains("Do not write `{{.AWPLC}}` or `{{.WPLC}}`", file.Markdown);
        Assert.Contains("**Möhleti we gezekligi — this person's visa**", file.Markdown);
        Assert.Contains("Do not write `{{.AVPRD}}` or `{{.AVCAT}}`", file.Markdown);
        Assert.DoesNotContain("**Möhleti we gezekligi — the case request**", file.Markdown);
        Assert.DoesNotContain("visa and work permit extension letter", file.Markdown);
        Assert.Equal("People — one row or document per person", file.UploadDataLabel);
    }

    [Fact]
    public void Visa_and_work_permit_extension_word_and_excel_lists_map_the_same_way()
    {
        var profile = FullProfile("Wiza we Iş Rugsatnamasyny Uzaltmak");
        profile.Code = VisaWorkPermitExtensionLetterPrompt.ProfileCode;

        Assert.Equal(
            MappingRules(_builder.Build(profile, TemplateAuthorPromptShape.ExcelList).Markdown),
            MappingRules(_builder.Build(profile, TemplateAuthorPromptShape.WordList).Markdown));
        Assert.Equal(
            TextCodes(TemplateAuthorPromptShape.ExcelList),
            TextCodes(TemplateAuthorPromptShape.WordList));

        static string MappingRules(string markdown)
        {
            var start = markdown.IndexOf("## Same column title, two sources", StringComparison.Ordinal);
            var end = markdown.IndexOf("## Placeholders this profile can fill", StringComparison.Ordinal);
            Assert.True(start >= 0 && end > start);
            return markdown[start..end];
        }

        // Word can place photos and Excel cannot, so photo codes are the one allowed difference.
        List<string> TextCodes(TemplateAuthorPromptShape shape) =>
            _builder.PlaceholderTables(profile, shape)[0].Rows
                .Where(static row => !row.Write.Contains("IMAGE:", StringComparison.Ordinal))
                .Select(static row => row.Code + " " + row.Write)
                .ToList();
    }

    [Fact]
    public void Passport_change_excel_list_maps_both_tables()
    {
        var profile = FullProfile("Wizany KP>Täze Pasporta Geçirmek");
        profile.Code = PassportChangeListPrompt.ProfileCode;

        var file = _builder.Build(profile, TemplateAuthorPromptShape.ExcelList);
        var codes = _builder.PlaceholderTables(profile, TemplateAuthorPromptShape.ExcelList)[0].Rows
            .Select(static row => row.Code)
            .ToHashSet();

        Assert.All(PassportChangeListPrompt.Codes(), code => Assert.Contains(code, codes));
        Assert.Contains("one data row for each selected person in each of the two tables", file.Markdown);
        Assert.Contains("### Köne pasportyň maglumatlary — previous booklet", file.Markdown);
        Assert.Contains("### Täze pasportyň maglumatlary — new booklet", file.Markdown);
        Assert.Contains("| Pasport belgisi we möhleti | `{{.PRPN}}`, `{{.PRED}}` |", file.Markdown);
        Assert.Contains("| Pasport belgisi we möhleti | `{{.PPN}}`, `{{.PPED}}` |", file.Markdown);
        Assert.Contains("| Bilimi we okan ýeri | `{{.EGIY}}` |", file.Markdown);
        Assert.Contains("Write `{{.EGIY}}` only.", file.Markdown);
        Assert.DoesNotContain("| Bilimi we okan ýeri | `{{.EGLV}}`, `{{.EGIY}}` |", file.Markdown);
        Assert.Contains("| Wezipesi | `{{.RGEL}}` |", file.Markdown);
        Assert.Contains("| Möhleti we gezekligi | `{{.VSTD}}`, `{{.VEDT}}`, `{{.VNUM}}` |", file.Markdown);
        Assert.Contains("| Doglan senesi we ýeri | `{{.PDBT}}`, `{{.PCBT}}`, `{{.PBPL}}` |", file.Markdown);
        Assert.Contains("| Bilimine görä hünäri | `{{.FMESP}}` |", file.Markdown);
        Assert.Contains("Leave these visa cells empty.", file.Markdown);
        Assert.DoesNotContain("Do not write the visa number.", file.Markdown);
        Assert.DoesNotContain("Write only `{{.PDBT}}`", file.Markdown);

        var word = _builder.Build(profile, TemplateAuthorPromptShape.WordList);
        Assert.Contains("one table row for each selected person in each of the two tables", word.Markdown);
        Assert.Contains("| Doglan senesi we ýeri | `{{.PDBT}}`, `{{.PCBT}}`, `{{.PBPL}}` |", word.Markdown);
        Assert.Contains("| Möhleti we gezekligi | `{{.VSTD}}`, `{{.VEDT}}`, `{{.VNUM}}` |", word.Markdown);
        Assert.Contains("| Bilimine görä hünäri | `{{.FMESP}}` |", word.Markdown);
        Assert.Contains("Leave these visa cells empty.", word.Markdown);
        Assert.DoesNotContain("Keep a single person row.", word.Markdown);
        Assert.Contains("| Barjak serhet ýakasy | `{{.ABZLN}}` | Case border zone |", file.Markdown);
        Assert.Contains("The column-header rows have **no background color**.", file.Markdown);
        Assert.Contains("both column-header rows stay white.", file.Markdown);
        Assert.Contains("| EGIY |", file.Markdown);
        Assert.Contains("The position and the name below the table stay as printed", file.Markdown);
        Assert.DoesNotContain("Keep a single data row.", file.Markdown);
        Assert.Contains("page margins to 0.64 cm (0.25 inch)", file.Markdown);
        Assert.Contains("moves the last person to the next page", file.Markdown);
        Assert.DoesNotContain("passport-change letter", file.Markdown);
        Assert.Equal("People — one row or document per person", file.UploadDataLabel);

        var other = FullProfile("Case");
        var ordinary = _builder.Build(other, TemplateAuthorPromptShape.ExcelList);
        Assert.Contains("Keep a single data row.", ordinary.Markdown);
        Assert.DoesNotContain("Köne pasportyň maglumatlary", ordinary.Markdown);
    }

    [Fact]
    public void Cancel_visa_excel_list_settles_its_choices_and_column_widths()
    {
        var profile = FullProfile("Wizany Ýatyrmak");
        profile.Code = CancelVisaListPrompt.ProfileCode;

        var excel = _builder.Build(profile, TemplateAuthorPromptShape.ExcelList).Markdown;
        Assert.Contains("| Gelmeginiň maksady | `{{.RGEL}}` |", excel);
        Assert.Contains("| CO-belgesi | `{{.VCON}}` |", excel);
        Assert.Contains("| VCON |", excel);
        Assert.Contains("| RGEL |", excel);
        Assert.Contains(CancelVisaListPrompt.PurposeExample, excel);
        Assert.DoesNotContain("WDUT", excel);
        Assert.Contains("stay as printed words, also when they are yellow.", excel);
        Assert.Contains("Do not ask the officer about them", excel);
        Assert.Contains("**Gelmeginiň maksady** column, set its width to 28.", excel);
        Assert.Contains("**Türkmenistandaky salgysy** to 32.", excel);
        Assert.Contains("## Same column title, two sources", excel);
        Assert.Contains("page margins to 0.64 cm (0.25 inch)", excel);

        Assert.DoesNotContain("Column widths of the visa cancellation list", _builder.Build(profile, TemplateAuthorPromptShape.WordList).Markdown);
        var other = _builder.Build(FullProfile("Case"), TemplateAuthorPromptShape.ExcelList).Markdown;
        Assert.DoesNotContain("Column widths of the visa cancellation list", other);
        Assert.DoesNotContain("Settled choices of the visa cancellation list", other);
    }

    [Fact]
    public void Cancel_visa_work_permit_excel_list_maps_the_saved_columns()
    {
        var profile = FullProfile("Wiza we Iş Rugsatnamany Ýatyrmak");
        profile.Code = CancelVisaWorkPermitListPrompt.ProfileCode;
        profile.RequirePersonEducation = false;

        var file = _builder.Build(profile, TemplateAuthorPromptShape.ExcelList);
        var codes = _builder.PlaceholderTables(profile, TemplateAuthorPromptShape.ExcelList)[0].Rows
            .Select(static row => row.Code)
            .ToHashSet();

        Assert.All(CancelVisaWorkPermitListPrompt.Codes(), code => Assert.Contains(code, codes));
        Assert.Contains("| AS-№ | `{{.CWAB}}` |", file.Markdown);
        Assert.Contains("| Tassyknama belgisi | `{{.CWNB}}` |", file.Markdown);
        Assert.Contains("| Doglan senesi we ýurdy | `{{.PDBT}}`, `{{.PCBT}}`, `{{.PBPL}}` |", file.Markdown);
        Assert.Contains("| Pasport belgisi | `{{.PPN}}`, `{{.PPED}}` |", file.Markdown);
        Assert.Contains("| Hünäri we bilimi | `{{.EGIY}}` |", file.Markdown);
        Assert.Contains("Write `{{.EGIY}}` only.", file.Markdown);
        Assert.DoesNotContain("| Hünäri we bilimi | `{{.EGLV}}`, `{{.EGIY}}` |", file.Markdown);
        Assert.Contains("| Hereket edýän çägi | `{{.CWLB}}` |", file.Markdown);
        Assert.Contains("| Rugsat edilen möhleti | `{{.CWPB}}` |", file.Markdown);
        Assert.Contains("22.03.2026-21.09.2026", file.Markdown);
        Assert.Contains("Do not write `1)` or `2)`", file.Markdown);
        Assert.DoesNotContain("| Rugsatnamanyň başlanýan senesi | `{{.CWSB}}` |", file.Markdown);
        Assert.Contains("| Wiza belgisi | `{{.CVNB}}` |", file.Markdown);
        Assert.Contains("| CWPB |", file.Markdown);
        Assert.Contains("| EGIY |", file.Markdown);
        Assert.Contains("The column-header row stays white.", file.Markdown);
        Assert.Contains("The position and the name below the table stay as printed", file.Markdown);
        Assert.Contains("Keep a single data row.", file.Markdown);
        Assert.DoesNotContain("use the **Outside the list** column", file.Markdown);
        Assert.Contains("page margins to 0.64 cm (0.25 inch)", file.Markdown);
        Assert.Contains("moves the last person to the next page", file.Markdown);
        Assert.Equal("People — one row or document per person", file.UploadDataLabel);

        var word = _builder.Build(profile, TemplateAuthorPromptShape.WordList);
        Assert.Contains("Keep a single person row.", word.Markdown);
        Assert.Contains("| AS-№ | `{{.CWAB}}` |", word.Markdown);
        Assert.Contains("| Rugsat edilen möhleti | `{{.CWPB}}` |", word.Markdown);
        Assert.Contains("| Wiza belgisi | `{{.CVNB}}` |", word.Markdown);
        Assert.Contains("Do not write `1)` or `2)`", word.Markdown);
        Assert.Contains("| CWPB |", word.Markdown);
        Assert.Contains("Put `{{/ds.rows}}` at the end of the last cell of that same person row", word.Markdown);

        foreach (var shape in new[] { TemplateAuthorPromptShape.ExcelList, TemplateAuthorPromptShape.WordList })
        {
            var examples = _builder.PlaceholderTables(profile, shape)[0].Rows;
            Assert.Equal("A1634366\nA17327411", examples.Single(static row => row.Code == "CVNB").Example);
            Assert.Equal("COO1797500\nCOO200711", examples.Single(static row => row.Code == "CWAB").Example);
        }

        var other = FullProfile("Case");
        var ordinary = _builder.Build(other, TemplateAuthorPromptShape.ExcelList);
        Assert.Contains("Keep a single data row.", ordinary.Markdown);
        Assert.DoesNotContain("| AS-№ | `{{.CWAB}}` |", ordinary.Markdown);
        Assert.DoesNotContain("| EGIY |", ordinary.Markdown);
    }

    [Fact]
    public void Gurlusyk_list_maps_its_columns_and_keeps_the_printed_words()
    {
        var profile = FullProfile("Wiza we Iş Rugsatnamasyny Uzaltmak");
        profile.Code = VisaWorkPermitExtensionLetterPrompt.ProfileCode;

        var file = _builder.Build(profile, TemplateAuthorPromptShape.ExcelListGurlusyk);

        // Every code in the column table must be one this profile can fill.
        var codes = _builder.PlaceholderTables(profile, TemplateAuthorPromptShape.ExcelListGurlusyk)[0].Rows
            .Select(static row => row.Code)
            .ToHashSet();
        Assert.All(GurlusykListPrompt.Codes(personVisa: true), code => Assert.Contains(code, codes));
        Assert.Contains("PGNI", codes);

        Assert.Contains("Excel list Gurlusyk", file.Markdown);
        Assert.Contains("| Gelmeginiň maksady | `{{.WDUT}}` |", file.Markdown);
        Assert.Contains("Set the width of this column to 59.86", file.Markdown);
        Assert.Contains("| Möhleti we gezekligi | `{{.VSTD}}`, `{{.VEDT}}`, `({{.VNUM}})`, `{{.VCTM}}` |", file.Markdown);
        Assert.Contains("| Çagyrýan Tarap | `leave as printed` | “Çalık Enerji Sanaýi ve Ticaret A.Ş” kompaniýasy |", file.Markdown);
        Assert.Contains("The position and the name below the table stay as printed.", file.Markdown);
        Assert.DoesNotContain("## Same column title, two sources", file.Markdown);

        // The shared Excel rules still apply.
        Assert.Contains("page margins to 0.64 cm (0.25 inch)", file.Markdown);
        Assert.Contains("moves the last person to the next page", file.Markdown);
        Assert.Contains("Return an .xlsx workbook", file.Markdown);
        Assert.Equal("People — one row or document per person", file.UploadDataLabel);
    }

    [Fact]
    public void Gurlusyk_list_on_invitation_and_work_permit_prints_the_requested_visa()
    {
        // Same record settings as production: no linked visa.
        var profile = new ApplicationProfile
        {
            Name = "Çakylyk we Iş Rugsatnamasyny Almak",
            Code = GurlusykListPrompt.InvitationWorkPermitProfileCode,
            RequirePersonPassport = true,
            RequirePersonEducation = true,
            RequirePersonPosition = true,
        };

        var file = _builder.Build(profile, TemplateAuthorPromptShape.ExcelListGurlusyk);
        var codes = _builder.PlaceholderTables(profile, TemplateAuthorPromptShape.ExcelListGurlusyk)[0].Rows
            .Select(static row => row.Code)
            .ToHashSet();

        Assert.All(GurlusykListPrompt.Codes(personVisa: false), code => Assert.Contains(code, codes));
        Assert.Contains("| Möhleti we gezekligi | `{{.AVPRD}}`, `{{.AVCAT}}` |", file.Markdown);
        Assert.Contains("`Çakylyk,` is printed words", file.Markdown);
        Assert.Contains("| Gelmeginiň maksady | `{{.WDUT}}` |", file.Markdown);
        Assert.Contains("Set the width of this column to 59.86", file.Markdown);
        Assert.Contains("| Çagyrýan Tarap | `leave as printed` |", file.Markdown);
        Assert.DoesNotContain("{{.VSTD}}", file.Markdown);
        Assert.DoesNotContain("{{.VNUM}}", file.Markdown);
    }

    [Theory]
    [InlineData("extend_visa_wp", true)]
    [InlineData("get_invitation_wp", false)]
    public void Gurlusyk_elektron_list_keeps_the_project_lines_and_has_no_company_column(string code, bool personVisa)
    {
        var profile = FullProfile("Case");
        profile.Code = code;

        var file = _builder.Build(profile, TemplateAuthorPromptShape.ExcelListGurlusykElektron);
        var codes = _builder.PlaceholderTables(profile, TemplateAuthorPromptShape.ExcelListGurlusykElektron)[0].Rows
            .Select(static row => row.Code)
            .ToHashSet();

        Assert.All(GurlusykListPrompt.Codes(personVisa), item => Assert.Contains(item, codes));
        Assert.Contains("variant 2 (Elektron)", file.Markdown);
        Assert.Contains(
            personVisa
                ? "| Soralýan wizanyň (çakylygyň) möhleti we gezekligi | `{{.VSTD}}`, `{{.VEDT}}`, `({{.VNUM}})`, `{{.VCTM}}` |"
                : "| Soralýan wizanyň (çakylygyň) möhleti we gezekligi | `{{.AVPRD}}`, `{{.AVCAT}}` |",
            file.Markdown);
        Assert.Contains("The lines `Buýrujy`, `Potratçy`, `Obýektiň ady`", file.Markdown);
        Assert.Contains("This list has no signatory below the table.", file.Markdown);
        Assert.Contains("When no cell in the file is yellow", file.Markdown);
        Assert.Contains("Set the width of this column to 68.6", file.Markdown);
        Assert.DoesNotContain("Çagyrýan Tarap", file.Markdown);
        Assert.DoesNotContain("position and the name below the table stay as printed", file.Markdown);
        Assert.Contains("page margins to 0.64 cm (0.25 inch)", file.Markdown);
        Assert.EndsWith("excel-list-gurlusyk-elektron.md", file.FileName);
    }

    [Fact]
    public void Employee_invitation_letter_keeps_visa_period_and_drops_other_case_fields()
    {
        var profile = FullProfile("Çakylyk Almak");
        profile.Code = EmployeeInvitationLetterPrompt.ProfileCode;

        var header = _builder.Build(profile, TemplateAuthorPromptShape.CaseHeader);
        Assert.Contains("| AFNUM | {{ds.AFNUM}} |", header.Markdown);
        Assert.Contains("| 11/-2271 |", header.Markdown);
        Assert.Contains("Write {{ds.AFNUM}}", header.Markdown);
        Assert.Contains("| VPER | {{ds.VPER}} |", header.Markdown);
        Assert.Contains("| 30 (otuz) gün |", header.Markdown);
        Assert.Contains("| TPCNT |", header.Markdown);
        Assert.Contains("| ACNAM |", header.Markdown);
        Assert.Contains("| CHFN |", header.Markdown);
        Assert.Contains("| RPFN |", header.Markdown);
        Assert.Contains("employee invitation letter", header.Markdown);
        Assert.Contains("Write {{ds.VPER}}", header.Markdown);
        Assert.DoesNotContain("| BTDCNT |", header.Markdown);
        Assert.DoesNotContain("| PLN |", header.Markdown);
        Assert.DoesNotContain("| FMREL |", header.Markdown);
        Assert.DoesNotContain("| CICNT |", header.Markdown);
        Assert.DoesNotContain("| MSRV |", header.Markdown);

        var people = _builder.Build(profile, TemplateAuthorPromptShape.OneDocumentPerPerson);
        Assert.Contains("| AVPRD | {{.AVPRD}} |", people.Markdown);
        Assert.Contains("{{.AVPRD}}", people.Markdown);
        Assert.DoesNotContain("| PLN |", people.Markdown);
        Assert.DoesNotContain("| PPH |", people.Markdown);

        var excel = _builder.Build(profile, TemplateAuthorPromptShape.ExcelList);
        Assert.Contains("`30 (otuz) gün`", excel.Markdown);
        Assert.Contains("Çakylyk.", excel.Markdown);
        Assert.Contains("{{.AVPRD}},", excel.Markdown);
        Assert.Contains("{{.EGLV}}.", excel.Markdown);
        Assert.Contains("{{.AVPRD}}", excel.Markdown);
        Assert.Contains("linked record", excel.Markdown);
        Assert.Contains("{{.PBZLN}}", excel.Markdown);
        Assert.Contains("Do not write `{{.ABZLN}}`", excel.Markdown);
        Assert.Contains("Address 2 is optional.", excel.Markdown);
        Assert.Contains("| PLN | {{.PLN}} |", excel.Markdown);
        Assert.Contains("| PPN |", excel.Markdown);
        Assert.Contains("{{#ds.rows}}", excel.Markdown);
        Assert.DoesNotContain("6 aý, köp gezeklik", excel.Markdown);
        Assert.DoesNotContain("Leave that yellow text as printed", excel.Markdown);
        Assert.DoesNotContain("employee invitation letter", excel.Markdown);

        var word = _builder.Build(profile, TemplateAuthorPromptShape.WordList);
        Assert.Contains("| PLN | {{.PLN}} |", word.Markdown);
        Assert.Contains("| PPN |", word.Markdown);
        Assert.Contains("{{IMAGE:PPH}}", word.Markdown);
        Assert.Contains("{{.AVPRD}}", word.Markdown);
        Assert.DoesNotContain("employee invitation letter", word.Markdown);
        Assert.DoesNotContain("Leave that yellow text as printed", word.Markdown);

        var both = _builder.PlaceholderTables(profile, TemplateAuthorPromptShape.HeaderWithPeopleList);
        Assert.Contains(both[0].Rows, row => row.Code == "VPER" && row.Example == "30 (otuz) gün");
        Assert.Contains(both[1].Rows, row => row.Code == "AVPRD" && row.Write == "{{.AVPRD}}");
        Assert.DoesNotContain(both[1].Rows, row => row.Code == "PLN");

        var other = FullProfile("Family");
        other.Code = "get_invitation_fm";
        var otherHeader = _builder.Build(other, TemplateAuthorPromptShape.CaseHeader);
        Assert.Contains("| BTDCNT |", otherHeader.Markdown);
        Assert.Contains("| VPER | {{ds.VPER}} |", otherHeader.Markdown);
        Assert.Contains("TRM-2026-120", otherHeader.Markdown);
        Assert.DoesNotContain("11/-2271", otherHeader.Markdown);
        Assert.DoesNotContain("30 (otuz) gün", otherHeader.Markdown);
        Assert.DoesNotContain("employee invitation letter", otherHeader.Markdown);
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
