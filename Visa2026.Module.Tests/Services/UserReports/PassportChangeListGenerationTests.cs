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

public class PassportChangeListGenerationTests
{
    [Fact]
    public async Task Excel_saved_mapping_prints_new_birth_visa_number_and_child_specialty()
    {
        var template = ExcelTemplate();
        using (var input = new MemoryStream(template.TemplateFile!.Content!))
        using (var prepared = new XLWorkbook(input))
        {
            var preparedSheet = prepared.Worksheet(1);
            PassportChangeListGeneration.PrepareWorksheet(preparedSheet);
            Assert.Equal("{{.PRPN}}, {{.PRED}}", preparedSheet.Cell(4, 3).GetString());
            Assert.Equal("{{.VSTD}}, {{.VEDT}}, {{.VNUM}}", preparedSheet.Cell(4, 6).GetString());
            Assert.Equal("{{.PDBT}}, {{.PCBT}}, {{.PBPL}}", preparedSheet.Cell(8, 4).GetString());
            Assert.Equal("{{.PPN}}, {{.PPED}}", preparedSheet.Cell(8, 3).GetString());
            Assert.Equal(string.Empty, preparedSheet.Cell(8, 6).GetString());
            Assert.Equal("{{.FMESP}}", preparedSheet.Cell(4, 5).GetString());
        }

        using var output = new MemoryStream();
        await new ExcelReportGenerator(new UnusedExtractor()).GenerateAsync(
            template,
            new ApplicationProfileInstance(),
            output,
            [Child()]);

        output.Position = 0;
        using var workbook = new XLWorkbook(output);
        var sheet = workbook.Worksheet(1);

        Assert.Equal("U34234197, 04.11.2027", sheet.Cell(4, 3).GetString());
        Assert.Equal("18.07.2024, Türkiýe, Uşkudar", sheet.Cell(4, 4).GetString());
        Assert.Equal("13.09.2026, 12.03.2027, A1733882", sheet.Cell(4, 6).GetString());
        Assert.Equal("Çaga", sheet.Cell(4, 5).GetString());
        Assert.Equal("18.07.2024, Türkiýe, Uşkudar", sheet.Cell(7, 4).GetString());
        Assert.Equal(string.Empty, sheet.Cell(7, 6).GetString());
        Assert.Equal("Çaga", sheet.Cell(7, 5).GetString());
        Assert.Equal("U42128317, 15.11.2031", sheet.Cell(7, 3).GetString());
    }

    [Fact]
    public async Task Word_two_table_list_prints_both_person_rows()
    {
        using var output = new MemoryStream();
        await new UserReportGenerator(new UserReportPlaceholderExtractor()).GenerateAsync(
            WordTemplate(),
            new ApplicationProfileInstance(),
            output,
            [Child()]);

        output.Position = 0;
        using var document = WordprocessingDocument.Open(output, false);
        var text = document.MainDocumentPart!.Document.Body!.InnerText;
        Assert.Contains("18.07.2024, Türkiýe, Uşkudar", text);
        Assert.Contains("13.09.2026, 12.03.2027, A1733882", text);
        Assert.Contains("Çaga", text);
        Assert.Contains("U34234197", text);
        Assert.Contains("U42128317", text);
        Assert.DoesNotContain("{{.", text);
        Assert.DoesNotContain("köp gezeklik", text);
    }

    private static ApplicationRosterMergeLine Child()
    {
        var turkey = new Country { Code = "TUR", NameTm = "Türkiýe" };
        return new ApplicationRosterMergeLine
        {
            Person = new Person
            {
                IsEmployee = false,
                PersonRole = PersonRecordRole.FamilyMember,
                LastName = "Temizkök",
                FirstName = "Tuna Akın",
                DateOfBirth = new DateTime(2024, 7, 18),
                CountryOfBirth = turkey,
                BirthPlace = "Uşkudar",
            },
            PreviousPassport = new Passport { PassportNumber = "U34234197", ExpirationDate = new DateTime(2027, 11, 4) },
            CurrentPassport = new Passport { PassportNumber = "U42128317", ExpirationDate = new DateTime(2031, 11, 15) },
            CurrentVisa = new Visa
            {
                VisaNumber = "A1733882",
                StartDate = new DateTime(2026, 9, 13),
                ExpirationDate = new DateTime(2027, 3, 12),
                VisaCategory = new VisaCategory { NameTm = "köp gezeklik" },
            },
        };
    }

    private static UserReportTemplate ExcelTemplate()
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.AddWorksheet("Sanaw");
        sheet.Cell(1, 1).Value = "Daşary ýurt raýatynyň sanawy";
        sheet.Cell(2, 1).Value = "Köne pasportyň maglumatlary";
        WriteHeaders(sheet, 3);
        sheet.Cell(4, 1).Value = "{{#ds.rows}}{{.RNUM}}";
        sheet.Cell(4, 2).Value = "{{.PLN}}";
        sheet.Cell(4, 3).Value = "{{.PRPN}}, {{.PRED}}";
        sheet.Cell(4, 4).Value = "{{.PDBT}}, {{.PCBT}}, {{.PBPL}}";
        sheet.Cell(4, 5).Value = "{{.EGSP}}";
        sheet.Cell(4, 6).Value = "{{.AVCAT}}, {{.VSTD}}, {{.VEDT}}";
        sheet.Cell(5, 1).Value = "{{/ds.rows}}";
        sheet.Cell(6, 1).Value = "Täze pasportyň maglumatlary";
        WriteHeaders(sheet, 7);
        sheet.Cell(8, 1).Value = "{{#ds.rows}}{{.RNUM}}";
        sheet.Cell(8, 2).Value = "{{.PLN}}";
        sheet.Cell(8, 3).Value = "{{.PPN}}, {{.PPED}}";
        sheet.Cell(8, 4).Value = "{{.PDBT}}";
        sheet.Cell(8, 5).Value = "{{.EGSP}}";
        sheet.Cell(9, 1).Value = "{{/ds.rows}}";

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return new UserReportTemplate
        {
            ExcelMergeMode = ExcelMergeMode.ItemList,
            TemplateOutputFormat = TemplateOutputFormat.Excel,
            TemplateFile = new FileData { FileName = "pasport-sanaw.xlsx", Content = stream.ToArray() },
        };
    }

    private static void WriteHeaders(IXLWorksheet sheet, int row)
    {
        sheet.Cell(row, 1).Value = "№";
        sheet.Cell(row, 2).Value = "Familiýasy";
        sheet.Cell(row, 3).Value = "Pasport belgisi we möhleti";
        sheet.Cell(row, 4).Value = "Doglan senesi we ýeri";
        sheet.Cell(row, 5).Value = "Bilimine görä hünäri";
        sheet.Cell(row, 6).Value = "Möhleti we gezekligi";
    }

    private static UserReportTemplate WordTemplate()
    {
        using var stream = new MemoryStream();
        using (var document = WordprocessingDocument.Create(stream, WordprocessingDocumentType.Document))
        {
            var body = new Body(
                new Paragraph(new Run(new Text("Daşary ýurt raýatynyň sanawy"))),
                TableOf("Köne pasportyň maglumatlary", "{{.PRPN}}, {{.PRED}}", "{{.PDBT}}, {{.PCBT}}, {{.PBPL}}", "{{.EGSP}}", "{{.AVCAT}}, {{.VSTD}}, {{.VEDT}}"),
                TableOf("Täze pasportyň maglumatlary", "{{.PPN}}, {{.PPED}}", "{{.PDBT}}", "{{.EGSP}}", string.Empty));
            document.AddMainDocumentPart().Document = new Document(body);
            document.MainDocumentPart!.Document.Save();
        }

        var template = new UserReportTemplate
        {
            TemplateName = "Pasport sanawy",
            RootBoType = UserReportBoType.ApplicationProfileInstance,
            TemplateFile = new FileData { FileName = "pasport-sanaw.docx", Content = stream.ToArray() },
        };
        template.Placeholders.Add(new UserReportPlaceholder { PlaceholderKey = "#ds.rows", IsValid = true });
        return template;
    }

    private static Table TableOf(string title, string passport, string birth, string specialty, string visa) =>
        new(
            new TableRow(new TableCell(new Paragraph(new Run(new Text(title))))),
            new TableRow(
                Cell("№"),
                Cell("Familiýasy"),
                Cell("Pasport belgisi we möhleti"),
                Cell("Doglan senesi we ýeri"),
                Cell("Bilimine görä hünäri"),
                Cell("Möhleti we gezekligi")),
            new TableRow(
                Cell("{{#ds.rows}}{{.RNUM}}"),
                Cell("{{.PLN}}"),
                Cell(passport),
                Cell(birth),
                Cell(specialty),
                Cell(visa + "{{/ds.rows}}")));

    private static TableCell Cell(string text) =>
        new(new Paragraph(new Run(new Text(text))));

    private sealed class UnusedExtractor : IExcelTemplatePlaceholderExtractor
    {
        public Task<IList<string>> ExtractPlaceholdersAsync(Stream xlsxStream) =>
            Task.FromResult<IList<string>>(Array.Empty<string>());
    }
}