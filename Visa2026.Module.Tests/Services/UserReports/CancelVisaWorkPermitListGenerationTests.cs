#nullable enable

using System.IO;
using System.Threading.Tasks;
using ClosedXML.Excel;
using DevExpress.Persistent.BaseImpl.EF;
using Visa2026.Module.BusinessObjects;
using Visa2026.Module.Services.ApplicationPersonRoster;
using Visa2026.Module.Services.ExcelReports;
using Visa2026.Module.Services.UserReports;
using Xunit;

namespace Visa2026.Module.Tests.Services.UserReports;

public class CancelVisaWorkPermitListGenerationTests
{
    [Fact]
    public async Task Saved_excel_list_drops_order_numbers_and_prints_each_permit_period_on_one_line()
    {
        var template = ExcelTemplate(periodCell: "{{.CWSB}}\n{{.CWEB}}");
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
            new ApplicationProfileInstance(),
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

    [Fact]
    public async Task Ordinary_excel_list_keeps_the_order_numbers()
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.AddWorksheet("Sanaw");
        sheet.Cell(1, 1).Value = "Daşary ýurt raýatlarynyň sanawy";
        sheet.Cell(2, 1).Value = "T/N";
        sheet.Cell(2, 2).Value = "Wiza belgisi";
        sheet.Cell(3, 1).Value = "{{#ds.rows}}{{.RNUM}}";
        sheet.Cell(3, 2).Value = "{{.CVNB}}";
        sheet.Cell(4, 1).Value = "{{/ds.rows}}";
        using var stream = new MemoryStream();
        workbook.SaveAs(stream);

        var template = new UserReportTemplate
        {
            ExcelMergeMode = ExcelMergeMode.ItemList,
            TemplateOutputFormat = TemplateOutputFormat.Excel,
            TemplateFile = new FileData { FileName = "other-list.xlsx", Content = stream.ToArray() },
        };

        using var output = new MemoryStream();
        await new ExcelReportGenerator(new UnusedExtractor()).GenerateAsync(
            template,
            new ApplicationProfileInstance(),
            output,
            [TwoLinks()]);

        output.Position = 0;
        using var generated = new XLWorkbook(output);
        var value = Normalize(generated.Worksheet(1).Cell(3, 2).GetString());
        Assert.Equal(Lines("1) A1733793", "2) A1674281"), value);
    }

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

    private static UserReportTemplate ExcelTemplate(string periodCell)
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.AddWorksheet("Sanaw");
        sheet.Cell(1, 1).Value = "Daşary ýurt raýatlarynyň sanawy";
        string[] headers =
        [
            "T/N",
            "AS-№",
            "Tassyknama belgisi",
            "Familiýasy",
            "Ady",
            "Doglan senesi we ýurdy",
            "Pasport belgisi",
            "Hünäri we bilimi",
            "Hereket edýän çägi",
            "Rugsat edilen möhleti",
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

    private static string Lines(params string[] lines) => string.Join("\n", lines);

    private static string Normalize(string value) =>
        value.Replace("\r\n", "\n").Replace('\r', '\n');

    private sealed class UnusedExtractor : IExcelTemplatePlaceholderExtractor
    {
        public Task<IList<string>> ExtractPlaceholdersAsync(Stream xlsxStream) =>
            Task.FromResult<IList<string>>(Array.Empty<string>());
    }
}