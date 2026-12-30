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

public class EducationJoinedPlaceholderTests
{
    [Theory]
    [InlineData("{{.EGLV}}, {{.EGIY}}", "{{.EGIY}}")]
    [InlineData("{{.EGIY}}, {{.EGLV}}", "{{.EGIY}}")]
    [InlineData("{{.EGLV}}, {{.EGIN}}", "{{.EGIY}}")]
    [InlineData("{{ds.rows.EGLV}}, {{ds.rows.EGIY}}", "{{ds.rows.EGIY}}")]
    [InlineData("{{.EGLV}}.\n{{.EGIN}}", "{{.EGLV}}.\n{{.EGIN}}")]
    [InlineData("{{.EGLV}}, {{.EGCC}}, {{.EGIN}}", "{{.EGLV}}, {{.EGCC}}, {{.EGIN}}")]
    public void Rewrite_keeps_the_joined_education_placeholder(string source, string expected)
    {
        Assert.Equal(expected, EducationJoinedPlaceholder.Rewrite(source));
    }

    [Fact]
    public async Task Excel_list_prints_Caga_without_a_leading_comma()
    {
        var template = ExcelTemplate("{{#ds.rows}}{{.RNUM}}", "{{.EGLV}}, {{.EGIY}}");
        using var output = new MemoryStream();
        await new ExcelReportGenerator(new UnusedExtractor()).GenerateAsync(
            template,
            new ApplicationProfileInstance(),
            output,
            [Child(), Adult()]);

        output.Position = 0;
        using var workbook = new XLWorkbook(output);
        var sheet = workbook.Worksheet(1);
        Assert.Equal("Çaga", sheet.Cell(2, 2).GetString());
        Assert.Equal("Ýokary, Ankara uniwersiteti", sheet.Cell(3, 2).GetString());
        Assert.DoesNotContain(", Çaga", sheet.Cell(2, 2).GetString());
    }

    [Fact]
    public async Task Word_list_prints_Caga_without_a_leading_comma()
    {
        var template = WordTemplate();
        using var output = new MemoryStream();
        await new UserReportGenerator(new UserReportPlaceholderExtractor()).GenerateAsync(
            template,
            new ApplicationProfileInstance(),
            output,
            [Child(), Adult()]);

        output.Position = 0;
        using var document = WordprocessingDocument.Open(output, false);
        var text = document.MainDocumentPart!.Document.Body!.InnerText;
        Assert.Contains("Çaga", text);
        Assert.Contains("Ýokary, Ankara uniwersiteti", text);
        Assert.DoesNotContain(", Çaga", text);
        Assert.DoesNotContain("Ýokary, Ýokary", text);
    }

    private static ApplicationRosterMergeLine Child() =>
        new()
        {
            Person = new Person
            {
                IsEmployee = false,
                PersonRole = PersonRecordRole.FamilyMember,
                DateOfBirth = new DateTime(2024, 7, 18),
                LastName = "Temizkok",
                FirstName = "Tuna",
            },
        };

    private static ApplicationRosterMergeLine Adult() =>
        new()
        {
            Person = new Person
            {
                IsEmployee = true,
                DateOfBirth = new DateTime(1980, 3, 5),
                LastName = "Alkan",
                FirstName = "Cafer",
            },
            CurrentEducation = new Education
            {
                EducationLevel = new EducationLevel { NameTm = "Ýokary" },
                EducationInstitution = new EducationInstitution { NameTm = "Ankara uniwersiteti" },
            },
        };

    private static UserReportTemplate ExcelTemplate(string first, string second)
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.AddWorksheet("Sanaw");
        sheet.Cell(1, 1).Value = "№";
        sheet.Cell(1, 2).Value = "Bilimi we okan yeri";
        sheet.Cell(2, 1).Value = first;
        sheet.Cell(2, 2).Value = second;
        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return new UserReportTemplate
        {
            ExcelMergeMode = ExcelMergeMode.ItemList,
            TemplateOutputFormat = TemplateOutputFormat.Excel,
            TemplateFile = new FileData { FileName = "sanaw.xlsx", Content = stream.ToArray() },
        };
    }

    private static UserReportTemplate WordTemplate()
    {
        using var stream = new MemoryStream();
        using (var document = WordprocessingDocument.Create(stream, WordprocessingDocumentType.Document))
        {
            var row = new TableRow(
                new TableCell(new Paragraph(new Run(new Text("{{#ds.rows}}{{.RNUM}}")))),
                new TableCell(new Paragraph(new Run(new Text("{{.EGLV}}, {{.EGIY}}{{/ds.rows}}")))));
            document.AddMainDocumentPart().Document = new Document(new Body(new Table(row)));
            document.MainDocumentPart!.Document.Save();
        }

        var template = new UserReportTemplate
        {
            TemplateName = "Education list",
            RootBoType = UserReportBoType.ApplicationProfileInstance,
            TemplateFile = new FileData { FileName = "education-list.docx", Content = stream.ToArray() },
        };
        template.Placeholders.Add(new UserReportPlaceholder { PlaceholderKey = "#ds.rows", IsValid = true });
        return template;
    }

    private sealed class UnusedExtractor : IExcelTemplatePlaceholderExtractor
    {
        public Task<IList<string>> ExtractPlaceholdersAsync(Stream xlsxStream) =>
            Task.FromResult<IList<string>>(Array.Empty<string>());
    }
}