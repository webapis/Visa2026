#nullable enable

using DevExpress.Persistent.BaseImpl.EF;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using Visa2026.Module.BusinessObjects;
using Visa2026.Module.Services.UserReports;
using Xunit;

namespace Visa2026.Module.Tests.Services.UserReports;

/// <summary>A Word list written with short codes, whose name does not say "Sanaw", prints every column.</summary>
public class UserReportGeneratorWordListTests
{
    private static readonly string[] Cells =
    [
        "{{#ds.rows}}{{.RNUM}}",
        "{{.PLN}}",
        "{{.PFNM}}",
        "{{.PDBT}}\n{{.PCBT}}\n{{.PBPL}}",
        "{{.PGND}}",
        "{{.PNAT}}",
        "{{.PPN}}\n{{.PPED}}",
        "{{.EGLV}}.\n{{.EGIN}}",
        "{{.EGSP}}",
        "{{.POSN}}",
        "Çakylyk.\n{{.AVPRD}},\n{{.AVCAT}}",
        "{{.ADRS}}",
        "{{.PFWC}}",
        "{{.PWPLC}}",
        "{{.PBZLN}}{{/ds.rows}}",
    ];

    [Fact]
    public async Task Short_code_list_prints_every_column_for_every_person()
    {
        var rows = await GenerateRowsAsync(ListTemplate());

        Assert.Equal(2, rows.Count);
        Assert.Equal(Expected("1", "Alkan", "Cafer", "U111"), rows[0]);
        Assert.Equal(Expected("2", "Erol", "Hilmi", "U222"), rows[1]);
    }

    private static string[] Expected(string no, string last, string first, string passport) =>
    [
        no,
        last,
        first,
        "05.03.1980\nTürkiýe\nAnkara",
        "erkek",
        "TUR",
        passport + "\n01.02.2030",
        "Ýokary.\nAnkara uniwersiteti",
        "inžener",
        "ussa",
        "Çakylyk.\n1 aý,\nbir gezeklik",
        "Mary şäheri",
        "TUR, Emek 5",
        "Akbugdaý etraby, Mary etraby",
        "Garabogaz şäheri",
    ];

    private static async Task<List<string[]>> GenerateRowsAsync(byte[] content)
    {
        var application = new ApplicationProfileInstance
        {
            VisaPeriod = new VisaPeriod { NameTm = "1 aý" },
            VisaCategory = new VisaCategory { NameTm = "bir gezeklik" },
        };
        var template = new UserReportTemplate
        {
            TemplateName = "Cakylyk Almak word list",
            RootBoType = UserReportBoType.ApplicationProfileInstance,
            TemplateFile = new FileData { FileName = "Cakylyk Almak word list.docx", Content = content },
        };
        template.Placeholders.Add(new UserReportPlaceholder { PlaceholderKey = "#ds.rows", IsValid = true });

        using var output = new MemoryStream();
        await new UserReportGenerator(new UserReportPlaceholderExtractor()).GenerateAsync(
            template,
            application,
            output,
            [Line(application, "Alkan", "Cafer", "U111"), Line(application, "Erol", "Hilmi", "U222")]);

        output.Position = 0;
        using var document = WordprocessingDocument.Open(output, false);
        Assert.DoesNotContain("{{", document.MainDocumentPart!.Document.Body!.InnerText, StringComparison.Ordinal);
        return document.MainDocumentPart.Document.Body.Descendants<TableRow>()
            .Where(static r => r.Elements<TableCell>().Count() == Cells.Length)
            .Select(static r => r.Elements<TableCell>().Select(CellLines).ToArray())
            .Where(static c => c[1] is "Alkan" or "Erol")
            .ToList();
    }

    private static ApplicationRosterMergeLine Line(
        ApplicationProfileInstance application, string last, string first, string passport)
    {
        var turkey = new Country { Code = "TUR", Name = "Turkiye", NameTm = "Türkiýe" };
        return new ApplicationRosterMergeLine
        {
            ApplicationProfileInstance = application,
            Person = new Person
            {
                LastName = last,
                FirstName = first,
                DateOfBirth = new DateTime(1980, 3, 5),
                CountryOfBirth = turkey,
                BirthPlace = "Ankara",
                Gender = new Gender { NameTm = "erkek" },
                Nationality = turkey,
                ForeignAddress = "Emek 5",
                ForeignAddressCountry = turkey,
            },
            CurrentPassport = new Passport { PassportNumber = passport, ExpirationDate = new DateTime(2030, 2, 1) },
            CurrentEducation = new Education
            {
                EducationLevel = new EducationLevel { NameTm = "Ýokary" },
                EducationInstitution = new EducationInstitution { NameTm = "Ankara uniwersiteti" },
                Specialty = new Specialty { NameTm = "inžener" },
            },
            CurrentPositionHistory = new EmployeePositionHistory { Position = new Visa2026.Module.BusinessObjects.Position { NameTm = "ussa" } },
            Address1Text = "Mary şäheri",
            RequestedWorkPermitLocation = "Akbugdaý etraby, Mary etraby",
            BorderZoneLocation = "Garabogaz şäheri",
        };
    }

    private static string CellLines(TableCell cell) =>
        string.Join("\n", cell.Elements<Paragraph>().Select(static p =>
            string.Concat(p.Descendants().Select(static e => e switch
            {
                Text text => text.Text,
                Break => "\n",
                _ => string.Empty,
            }))));

    private static byte[] ListTemplate()
    {
        using var stream = new MemoryStream();
        using (var document = WordprocessingDocument.Create(stream, WordprocessingDocumentType.Document))
        {
            var row = new TableRow();
            foreach (var cell in Cells)
            {
                var run = new Run();
                foreach (var (line, index) in cell.Split('\n').Select(static (l, i) => (l, i)))
                {
                    if (index > 0)
                        run.AppendChild(new Break());
                    run.AppendChild(new Text(line));
                }

                row.AppendChild(new TableCell(new Paragraph(run)));
            }

            var grid = new TableGrid(Cells.Select(static _ => new GridColumn { Width = "700" }));
            document.AddMainDocumentPart().Document = new Document(new Body(new Table(grid, row)));
            document.MainDocumentPart!.Document.Save();
        }

        return stream.ToArray();
    }
}