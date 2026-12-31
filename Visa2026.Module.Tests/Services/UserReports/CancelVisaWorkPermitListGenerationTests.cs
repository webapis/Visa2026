#nullable enable

using System.IO;
using System.Threading.Tasks;
using ClosedXML.Excel;
using DevExpress.Persistent.BaseImpl.EF;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using Visa2026.Module.BusinessObjects;
using Visa2026.Module.Services.ApplicationPersonRoster;
using Visa2026.Module.Services.ExcelReports;
using Visa2026.Module.Services.UserReports;
using Xunit;

namespace Visa2026.Module.Tests.Services.UserReports;

public class CancelVisaWorkPermitListGenerationTests
{
    [Theory]
    [InlineData("{{.CWSB}}\n{{.CWEB}}")]
    [InlineData("{{.CWPB}}")]
    [InlineData("{{.WPED}}")]
    public async Task Saved_excel_list_drops_order_numbers_and_prints_each_permit_period_on_one_line(string periodCell)
    {
        var template = ExcelTemplate(periodCell);
        using (var input = new MemoryStream(template.TemplateFile!.Content!))
        using (var prepared = new XLWorkbook(input))
        {
            var preparedSheet = prepared.Worksheet(1);
            CancelVisaWorkPermitListGeneration.PrepareWorksheet(preparedSheet);
            Assert.Equal("{{.CWPB}}", preparedSheet.Cell(3, 10).GetString());
        }

        using var output = new MemoryStream();
        await new ExcelReportGenerator(new UnusedExtractor()).GenerateAsync(
            template,
            Case("cancel_visa_wp"),
            output,
            [TwoLinks(), OneLink()]);

        output.Position = 0;
        using var workbook = new XLWorkbook(output);
        var sheet = workbook.Worksheet(1);

        Assert.Equal(Lines("COO198442", "COO221458"), Normalize(sheet.Cell(3, 2).GetString()));
        Assert.Equal(Lines("1901/14", "948/28"), Normalize(sheet.Cell(3, 3).GetString()));
        Assert.Equal(Lines("22.09.2026-21.03.2027", "22.03.2026-21.09.2026"), Normalize(sheet.Cell(3, 10).GetString()));
        Assert.Equal(Lines("A1733793", "A1674281"), Normalize(sheet.Cell(3, 11).GetString()));
        Assert.Equal(Lines("22.09.2026", "22.03.2026"), Normalize(sheet.Cell(3, 12).GetString()));
        Assert.Equal(Lines("21.03.2027", "21.09.2026"), Normalize(sheet.Cell(3, 13).GetString()));
        Assert.DoesNotContain("1)", sheet.Cell(3, 2).GetString());
        Assert.DoesNotContain("2)", sheet.Cell(3, 10).GetString());
        Assert.Equal("23.05.2026-22.11.2026", sheet.Cell(4, 10).GetString());
        Assert.Equal("A1710407", sheet.Cell(4, 11).GetString());
        Assert.Equal("755/2", sheet.Cell(4, 3).GetString());
    }

    [Theory]
    [InlineData("{{.CWSB}}\n{{.CWEB}}", true)]
    [InlineData("{{.CWPB}}", true)]
    [InlineData("{{.CWSB}}-{{.CWEB}}", false)]
    public async Task Saved_word_list_drops_order_numbers_and_prints_each_permit_period_on_one_line(
        string periodCell,
        bool loop)
    {
        using var output = new MemoryStream();
        await new UserReportGenerator(new UserReportPlaceholderExtractor()).GenerateAsync(
            WordTemplate(periodCell, loop),
            Case("cancel_visa_wp"),
            output,
            [TwoLinks(), OneLink()]);

        output.Position = 0;
        using var document = WordprocessingDocument.Open(output, false);
        var text = document.MainDocumentPart!.Document.Body!.InnerText;
        Assert.Contains("COO198442", text);
        Assert.Contains("COO221458", text);
        Assert.Contains("22.09.2026-21.03.2027", text);
        Assert.Contains("22.03.2026-21.09.2026", text);
        Assert.Contains("A1733793", text);
        Assert.Contains("A1674281", text);
        Assert.Contains("23.05.2026-22.11.2026", text);
        Assert.DoesNotContain("1)", text);
        Assert.DoesNotContain("2)", text);
        Assert.DoesNotContain("{{.", text);
    }

    [Fact]
    public async Task Invitation_cancel_excel_and_word_lists_drop_order_numbers_and_keep_the_permit_end_date()
    {
        using var excel = new MemoryStream();
        await new ExcelReportGenerator(new UnusedExtractor()).GenerateAsync(
            InvitationExcelTemplate(),
            Case("cancel_invitation_wp"),
            excel,
            [TwoInvitationLinks(), OneInvitationLink()]);

        excel.Position = 0;
        using var generated = new XLWorkbook(excel);
        var sheet = generated.Worksheet(1);
        Assert.Equal(Lines("COO198442", "COO221458"), Normalize(sheet.Cell(3, 2).GetString()));
        Assert.Equal(Lines("1901/14", "948/28"), Normalize(sheet.Cell(3, 3).GetString()));
        Assert.Equal(Lines("21.03.2027", "21.09.2026"), Normalize(sheet.Cell(3, 12).GetString()));
        Assert.Equal(Lines("CO333912", "CO341513"), Normalize(sheet.Cell(3, 13).GetString()));
        Assert.Equal(Lines("17.09.2026", "23.11.2026"), Normalize(sheet.Cell(3, 14).GetString()));
        Assert.Equal(Lines("16.12.2026", "22.02.2027"), Normalize(sheet.Cell(3, 15).GetString()));
        Assert.DoesNotContain("1)", sheet.Cell(3, 2).GetString());
        Assert.DoesNotContain("2)", sheet.Cell(3, 13).GetString());
        Assert.DoesNotContain("-", sheet.Cell(3, 12).GetString());
        Assert.Equal("CO341513", sheet.Cell(4, 13).GetString());
        Assert.Equal("20.05.2027", sheet.Cell(4, 12).GetString());

        using var word = new MemoryStream();
        await new UserReportGenerator(new UserReportPlaceholderExtractor()).GenerateAsync(
            InvitationWordTemplate(),
            Case("cancel_invitation_wp"),
            word,
            [TwoInvitationLinks(), OneInvitationLink()]);

        word.Position = 0;
        using var document = WordprocessingDocument.Open(word, false);
        var text = document.MainDocumentPart!.Document.Body!.InnerText;
        Assert.Contains("CO333912", text);
        Assert.Contains("CO341513", text);
        Assert.Contains("21.03.2027", text);
        Assert.Contains("21.09.2026", text);
        Assert.DoesNotContain("1)", text);
        Assert.DoesNotContain("2)", text);
        Assert.DoesNotContain("{{.", text);
    }

    [Fact]
    public async Task Invitation_only_cancel_excel_and_word_lists_drop_order_numbers()
    {
        using var excel = new MemoryStream();
        await new ExcelReportGenerator(new UnusedExtractor()).GenerateAsync(
            InvitationOnlyExcelTemplate(),
            Case("cancel_invitation"),
            excel,
            [TwoInvitationLinks(), OneInvitationLink()]);

        excel.Position = 0;
        using var generated = new XLWorkbook(excel);
        var sheet = generated.Worksheet(1);
        Assert.Equal(Lines("CO333912", "CO341513"), Normalize(sheet.Cell(3, 9).GetString()));
        Assert.Equal(Lines("17.09.2026", "23.11.2026"), Normalize(sheet.Cell(3, 10).GetString()));
        Assert.Equal(Lines("16.12.2026", "22.02.2027"), Normalize(sheet.Cell(3, 11).GetString()));
        Assert.DoesNotContain("1)", sheet.Cell(3, 9).GetString());
        Assert.DoesNotContain("2)", sheet.Cell(3, 9).GetString());
        Assert.Equal("CO341513", sheet.Cell(4, 9).GetString());

        using var word = new MemoryStream();
        await new UserReportGenerator(new UserReportPlaceholderExtractor()).GenerateAsync(
            InvitationOnlyWordTemplate(),
            Case("cancel_invitation"),
            word,
            [TwoInvitationLinks(), OneInvitationLink()]);

        word.Position = 0;
        using var document = WordprocessingDocument.Open(word, false);
        var text = document.MainDocumentPart!.Document.Body!.InnerText;
        Assert.Contains("CO333912", text);
        Assert.Contains("CO341513", text);
        Assert.DoesNotContain("1)", text);
        Assert.DoesNotContain("2)", text);
        Assert.DoesNotContain("{{.", text);
    }

    [Fact]
    public async Task Other_cancel_profile_keeps_the_order_numbers_on_the_same_lists()
    {
        using var excel = new MemoryStream();
        await new ExcelReportGenerator(new UnusedExtractor()).GenerateAsync(
            ExcelTemplate("{{.CWSB}}\n{{.CWEB}}"),
            Case("cancel_visa"),
            excel,
            [TwoLinks()]);

        excel.Position = 0;
        using var generated = new XLWorkbook(excel);
        var sheet = generated.Worksheet(1);
        Assert.Equal(Lines("1) A1733793", "2) A1674281"), Normalize(sheet.Cell(3, 11).GetString()));
        Assert.Equal(Lines("1) COO198442", "2) COO221458"), Normalize(sheet.Cell(3, 2).GetString()));
        Assert.StartsWith("1) 22.09.2026\n2) 22.03.2026", Normalize(sheet.Cell(3, 10).GetString()));

        using var word = new MemoryStream();
        await new UserReportGenerator(new UserReportPlaceholderExtractor()).GenerateAsync(
            WordTemplate("{{.CWPB}}", loop: true),
            Case("cancel_visa"),
            word,
            [TwoLinks()]);

        word.Position = 0;
        using var document = WordprocessingDocument.Open(word, false);
        Assert.Contains("1) A1733793", document.MainDocumentPart!.Document.Body!.InnerText);
    }

    [Fact]
    public async Task Older_excel_list_with_separate_date_columns_only_drops_the_order_numbers()
    {
        using var output = new MemoryStream();
        await new ExcelReportGenerator(new UnusedExtractor()).GenerateAsync(
            ExcelTemplate("{{.CWSB}}", periodHeader: "Rugsatnamanyň başlanýan senesi"),
            Case("cancel_visa_wp"),
            output,
            [TwoLinks()]);

        output.Position = 0;
        using var generated = new XLWorkbook(output);
        Assert.Equal(Lines("22.09.2026", "22.03.2026"), Normalize(generated.Worksheet(1).Cell(3, 10).GetString()));
    }

    private static ApplicationProfileInstance Case(string profileCode) =>
        new() { ApplicationProfile = new ApplicationProfile { Code = profileCode } };

    private static ApplicationRosterMergeLine TwoLinks() =>
        new()
        {
            Person = new Person { LastName = "Altınok", FirstName = "Serhan" },
            CurrentWorkPermitItem = new WorkPermitItem
            {
                ID = Guid.Parse("33333333-3333-3333-3333-333333333333"),
                WorkPermitNumber = "1901/14",
                ASNumber = "COO198442",
                StartDate = new DateTime(2026, 9, 22),
                ExpirationDate = new DateTime(2027, 3, 21),
                WorkPermittedLocations = "Türkmenbaşy etraby",
            },
            PreviousWorkPermitItem = new WorkPermitItem
            {
                ID = Guid.Parse("44444444-4444-4444-4444-444444444444"),
                WorkPermitNumber = "948/28",
                ASNumber = "COO221458",
                StartDate = new DateTime(2026, 3, 22),
                ExpirationDate = new DateTime(2026, 9, 21),
                WorkPermittedLocations = "Türkmenbaşy etraby",
            },
            CurrentVisa = new Visa
            {
                ID = Guid.Parse("11111111-1111-1111-1111-111111111111"),
                VisaNumber = "A1733793",
                StartDate = new DateTime(2026, 9, 22),
                ExpirationDate = new DateTime(2027, 3, 21),
            },
            NextVisa = new Visa
            {
                ID = Guid.Parse("22222222-2222-2222-2222-222222222222"),
                VisaNumber = "A1674281",
                StartDate = new DateTime(2026, 3, 22),
                ExpirationDate = new DateTime(2026, 9, 21),
            },
        };

    private static ApplicationRosterMergeLine OneLink() =>
        new()
        {
            Person = new Person { LastName = "Yıldız", FirstName = "Deniz" },
            CurrentWorkPermitItem = new WorkPermitItem
            {
                WorkPermitNumber = "755/2",
                ASNumber = "CO0216597",
                StartDate = new DateTime(2026, 5, 23),
                ExpirationDate = new DateTime(2026, 11, 22),
            },
            CurrentVisa = new Visa
            {
                VisaNumber = "A1710407",
                StartDate = new DateTime(2026, 6, 9),
                ExpirationDate = new DateTime(2026, 11, 22),
            },
        };

    private static ApplicationRosterMergeLine TwoInvitationLinks()
    {
        var line = TwoLinks();
        line.CurrentInvitationItem = new InvitationItem
        {
            ID = Guid.Parse("55555555-5555-5555-5555-555555555555"),
            Invitation = new Invitation
            {
                ID = Guid.Parse("66666666-6666-6666-6666-666666666666"),
                InvitationNumber = "CO333912",
                IssuedDate = new DateTime(2026, 9, 17),
                ExpirationDate = new DateTime(2026, 12, 16),
            },
        };
        line.PreviousInvitationItem = new InvitationItem
        {
            ID = Guid.Parse("77777777-7777-7777-7777-777777777777"),
            Invitation = new Invitation
            {
                ID = Guid.Parse("88888888-8888-8888-8888-888888888888"),
                InvitationNumber = "CO341513",
                IssuedDate = new DateTime(2026, 11, 23),
                ExpirationDate = new DateTime(2027, 2, 22),
            },
        };
        return line;
    }

    private static ApplicationRosterMergeLine OneInvitationLink()
    {
        var line = OneLink();
        line.CurrentWorkPermitItem!.ExpirationDate = new DateTime(2027, 5, 20);
        line.CurrentInvitationItem = new InvitationItem
        {
            Invitation = new Invitation
            {
                InvitationNumber = "CO341513",
                IssuedDate = new DateTime(2026, 11, 23),
                ExpirationDate = new DateTime(2027, 2, 22),
            },
        };
        return line;
    }

    private static UserReportTemplate InvitationExcelTemplate()
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.AddWorksheet("Sanaw");
        sheet.Cell(1, 1).Value = "Daşary ýurt raýatlarynyň sanawy";
        string[] headers =
        [
            "№",
            "AS-№",
            "Tassyk-nama belgisi",
            "Familiýasy",
            "Ady",
            "Doglan senesi",
            "Doglan ýurdy",
            "Pasport belgisi",
            "Pasportyň möhleti",
            "Hünäri we bilimi",
            "Hereket edýän çägi",
            "Rugsat edilen möhleti",
            "Çakylyk belgisi",
            "Çakylygyň resmileşdirilen senesi",
            "Çakylygyň möhleti tamamlanýan sene",
        ];
        for (var i = 0; i < headers.Length; i++)
            sheet.Cell(2, i + 1).Value = headers[i];

        sheet.Cell(3, 1).Value = "{{#ds.rows}}{{.RNUM}}";
        sheet.Cell(3, 2).Value = "{{.CWAB}}";
        sheet.Cell(3, 3).Value = "{{.CWNB}}";
        sheet.Cell(3, 4).Value = "{{.PLN}}";
        sheet.Cell(3, 5).Value = "{{.PFNM}}";
        sheet.Cell(3, 12).Value = "{{.CWEB}}";
        sheet.Cell(3, 13).Value = "{{.CINB}}";
        sheet.Cell(3, 14).Value = "{{.CISB}}";
        sheet.Cell(3, 15).Value = "{{.CIEB}}";
        sheet.Cell(4, 1).Value = "{{/ds.rows}}";

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return new UserReportTemplate
        {
            ExcelMergeMode = ExcelMergeMode.ItemList,
            TemplateOutputFormat = TemplateOutputFormat.Excel,
            TemplateFile = new FileData { FileName = "Sanaw-Çakylyk we iş rugsatnamany yatyrmak.xlsx", Content = stream.ToArray() },
        };
    }

    private static UserReportTemplate InvitationOnlyExcelTemplate()
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.AddWorksheet("Sanaw");
        sheet.Cell(1, 1).Value = "Daşary ýurt raýatlarynyň sanawy";
        string[] headers =
        [
            "№",
            "Familiýasy",
            "Ady",
            "Doglan senesi",
            "Doglan ýurdy",
            "Pasport belgisi",
            "Pasportyň möhleti",
            "Hünäri we bilimi",
            "Çakylyk belgisi",
            "Çakylygyň resmileşdirilen senesi",
            "Çakylygyň möhleti tamamlanýan sene",
        ];
        for (var i = 0; i < headers.Length; i++)
            sheet.Cell(2, i + 1).Value = headers[i];

        sheet.Cell(3, 1).Value = "{{#ds.rows}}{{.RNUM}}";
        sheet.Cell(3, 2).Value = "{{.PLN}}";
        sheet.Cell(3, 3).Value = "{{.PFNM}}";
        sheet.Cell(3, 9).Value = "{{.CINB}}";
        sheet.Cell(3, 10).Value = "{{.CISB}}";
        sheet.Cell(3, 11).Value = "{{.CIEB}}";
        sheet.Cell(4, 1).Value = "{{/ds.rows}}";

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return new UserReportTemplate
        {
            ExcelMergeMode = ExcelMergeMode.ItemList,
            TemplateOutputFormat = TemplateOutputFormat.Excel,
            TemplateFile = new FileData { FileName = "Sanaw-Çakylygy yatyrmak.xlsx", Content = stream.ToArray() },
        };
    }

    private static UserReportTemplate InvitationOnlyWordTemplate()
    {
        using var stream = new MemoryStream();
        using (var document = WordprocessingDocument.Create(stream, WordprocessingDocumentType.Document))
        {
            var header = new TableRow(
                Cell("№"),
                Cell("Çakylyk belgisi"),
                Cell("Çakylygyň resmileşdirilen senesi"),
                Cell("Çakylygyň möhleti tamamlanýan sene"));
            var person = new TableRow(
                Cell("{{#ds.rows}}{{.RNUM}}"),
                Cell("{{.CINB}}"),
                Cell("{{.CISB}}"),
                Cell("{{.CIEB}}{{/ds.rows}}"));
            var body = new Body(
                new Paragraph(new Run(new Text("Daşary ýurt raýatlarynyň sanawy"))),
                new Table(header, person),
                new Paragraph(new Run(new Text("Mehmet Çırak"))));
            document.AddMainDocumentPart().Document = new Document(body);
            document.MainDocumentPart!.Document.Save();
        }

        var template = new UserReportTemplate
        {
            TemplateName = "Çakylygy Ýatyrmak",
            RootBoType = UserReportBoType.ApplicationProfileInstance,
            TemplateOutputFormat = TemplateOutputFormat.Word,
            TemplateFile = new FileData { FileName = "Sanaw-Çakylygy yatyrmak.docx", Content = stream.ToArray() },
        };
        template.Placeholders.Add(new UserReportPlaceholder { PlaceholderKey = "#ds.rows", IsValid = true });
        template.Placeholders.Add(new UserReportPlaceholder { PlaceholderKey = ".CINB", IsValid = true });
        return template;
    }

    private static UserReportTemplate InvitationWordTemplate()
    {
        using var stream = new MemoryStream();
        using (var document = WordprocessingDocument.Create(stream, WordprocessingDocumentType.Document))
        {
            var header = new TableRow(
                Cell("№"),
                Cell("AS-№"),
                Cell("Tassyk-nama belgisi"),
                Cell("Rugsat edilen möhleti"),
                Cell("Çakylyk belgisi"),
                Cell("Çakylygyň resmileşdirilen senesi"),
                Cell("Çakylygyň möhleti tamamlanýan sene"));
            var person = new TableRow(
                Cell("{{#ds.rows}}{{.RNUM}}"),
                Cell("{{.CWAB}}"),
                Cell("{{.CWNB}}"),
                Cell("{{.CWEB}}"),
                Cell("{{.CINB}}"),
                Cell("{{.CISB}}"),
                Cell("{{.CIEB}}{{/ds.rows}}"));
            var body = new Body(
                new Paragraph(new Run(new Text("Daşary ýurt raýatlarynyň sanawy"))),
                new Table(header, person),
                new Paragraph(new Run(new Text("Mehmet Çırak"))));
            document.AddMainDocumentPart().Document = new Document(body);
            document.MainDocumentPart!.Document.Save();
        }

        var template = new UserReportTemplate
        {
            TemplateName = "Çakylyk we Iş Rugsatnamasyny Ýatyrmak",
            RootBoType = UserReportBoType.ApplicationProfileInstance,
            TemplateOutputFormat = TemplateOutputFormat.Word,
            TemplateFile = new FileData { FileName = "Sanaw-Çakylyk we iş rugsatnamany yatyrmak.docx", Content = stream.ToArray() },
        };
        template.Placeholders.Add(new UserReportPlaceholder { PlaceholderKey = "#ds.rows", IsValid = true });
        template.Placeholders.Add(new UserReportPlaceholder { PlaceholderKey = ".CINB", IsValid = true });
        return template;
    }

    private static UserReportTemplate ExcelTemplate(string periodCell, string periodHeader = "Rugsat edilen möhleti")
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.AddWorksheet("Sanaw");
        sheet.Cell(1, 1).Value = "Daşary ýurt raýatlarynyň sanawy";
        string[] headers =
        [
            "T/N",
            "AS-№",
            "Tassyk-\nnama\nbelgisi",
            "Familiýasy",
            "Ady",
            "Doglan senesi we ýurdy",
            "Pasport belgisi",
            "Hünäri we bilimi",
            "Hereket edýän çägi",
            periodHeader,
            "Wiza belgisi",
            "Wiza möhleti başlanýan senesi",
            "Wiza möhleti tamamlanýan sene",
        ];
        for (var i = 0; i < headers.Length; i++)
            sheet.Cell(2, i + 1).Value = headers[i];

        sheet.Cell(3, 1).Value = "{{#ds.rows}}{{.RNUM}}";
        sheet.Cell(3, 2).Value = "{{.CWAB}}";
        sheet.Cell(3, 3).Value = "{{.CWNB}}";
        sheet.Cell(3, 4).Value = "{{.PLN}}";
        sheet.Cell(3, 5).Value = "{{.PFNM}}";
        sheet.Cell(3, 10).Value = periodCell;
        sheet.Cell(3, 11).Value = "{{.CVNB}}";
        sheet.Cell(3, 12).Value = "{{.CVSB}}";
        sheet.Cell(3, 13).Value = "{{.CVEB}}";
        sheet.Cell(4, 1).Value = "{{/ds.rows}}";

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return new UserReportTemplate
        {
            ExcelMergeMode = ExcelMergeMode.ItemList,
            TemplateOutputFormat = TemplateOutputFormat.Excel,
            TemplateFile = new FileData { FileName = "cancel-visa-wp-sanaw.xlsx", Content = stream.ToArray() },
        };
    }

    private static UserReportTemplate WordTemplate(string periodCell, bool loop)
    {
        using var stream = new MemoryStream();
        using (var document = WordprocessingDocument.Create(stream, WordprocessingDocumentType.Document))
        {
            var header = new TableRow(
                Cell("T/N"),
                Cell("AS-№"),
                Cell("Tassyk-nama belgisi"),
                Cell("Familiýasy"),
                Cell("Rugsat edilen möhleti"),
                Cell("Wiza belgisi"),
                Cell("Wiza möhleti başlanýan senesi"),
                Cell("Wiza möhleti tamamlanýan sene"));
            var person = new TableRow(
                Cell((loop ? "{{#ds.rows}}" : string.Empty) + "{{.RNUM}}"),
                Cell("{{.CWAB}}"),
                Cell("{{.CWNB}}"),
                Cell("{{.PLN}}"),
                Cell(periodCell),
                Cell("{{.CVNB}}"),
                Cell("{{.CVSB}}"),
                Cell("{{.CVEB}}" + (loop ? "{{/ds.rows}}" : string.Empty)));
            var body = new Body(
                new Paragraph(new Run(new Text("Daşary ýurt raýatlarynyň sanawy"))),
                new Table(header, person),
                new Paragraph(new Run(new Text("Mehmet Çırak"))));
            document.AddMainDocumentPart().Document = new Document(body);
            document.MainDocumentPart!.Document.Save();
        }

        var template = new UserReportTemplate
        {
            TemplateName = "Wiza we Iş Rugsatnamany Ýatyrmak",
            RootBoType = UserReportBoType.ApplicationProfileInstance,
            TemplateOutputFormat = TemplateOutputFormat.Word,
            TemplateFile = new FileData { FileName = "Wiza_we_Is_Rugsatnamany_Yatyrmak_template.docx", Content = stream.ToArray() },
        };
        if (loop)
            template.Placeholders.Add(new UserReportPlaceholder { PlaceholderKey = "#ds.rows", IsValid = true });
        template.Placeholders.Add(new UserReportPlaceholder { PlaceholderKey = ".CVNB", IsValid = true });
        return template;
    }

    private static TableCell Cell(string text) =>
        new(new Paragraph(new Run(new Text(text))));

    private static string Lines(params string[] lines) => string.Join("\n", lines);

    private static string Normalize(string value) =>
        value.Replace("\r\n", "\n").Replace('\r', '\n');

    private sealed class UnusedExtractor : IExcelTemplatePlaceholderExtractor
    {
        public Task<IList<string>> ExtractPlaceholdersAsync(Stream xlsxStream) =>
            Task.FromResult<IList<string>>(Array.Empty<string>());
    }
}