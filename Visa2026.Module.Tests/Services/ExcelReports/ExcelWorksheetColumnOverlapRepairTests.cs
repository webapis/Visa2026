#nullable enable

using System.IO.Compression;
using System.Xml.Linq;
using ClosedXML.Excel;
using DevExpress.Persistent.BaseImpl.EF;
using Visa2026.Module.BusinessObjects;
using Visa2026.Module.Services.ApplicationPersonRoster;
using Visa2026.Module.Services.ExcelReports;
using Visa2026.Module.Services.WordReports;
using Xunit;

namespace Visa2026.Module.Tests.Services.ExcelReports;

public class ExcelWorksheetColumnOverlapRepairTests
{
    [Fact]
    public void Repair_splits_a_wide_column_range_that_covers_a_narrower_column()
    {
        var broken = WorkbookWithOverlappingColumns();

        using (var workbook = new XLWorkbook(new MemoryStream(broken)))
        {
            Assert.Throws<ArgumentException>(() => workbook.SaveAs(new MemoryStream()));
        }

        var repaired = ExcelWorksheetColumnOverlapRepair.Repair(broken);
        using var saved = new MemoryStream();
        using (var workbook = new XLWorkbook(new MemoryStream(repaired)))
            workbook.SaveAs(saved);

        saved.Position = 0;
        using var again = new XLWorkbook(saved);
        var sheet = again.Worksheet(1);
        Assert.True(sheet.Column(10).Width > sheet.Column(9).Width);
        Assert.True(sheet.Column(11).Width > sheet.Column(10).Width);
    }

    [Fact]
    public async Task Generate_writes_the_list_when_column_ranges_overlap()
    {
        var template = new UserReportTemplate
        {
            ExcelMergeMode = ExcelMergeMode.ItemList,
            TemplateOutputFormat = TemplateOutputFormat.Excel,
            TemplateFile = new FileData
            {
                FileName = "cakylyk.xlsx",
                Content = WorkbookWithOverlappingColumns(),
            },
        };

        using var output = new MemoryStream();
        await new ExcelReportGenerator(new UnusedExtractor()).GenerateAsync(
            template,
            new ApplicationProfileInstance(),
            output,
            [
                Line("Alkan"),
                Line("Erol"),
            ]);

        output.Position = 0;
        using var filled = new XLWorkbook(output);
        var sheet = filled.Worksheet(1);
        Assert.Contains("Alkan", sheet.Cell("B6").GetString(), StringComparison.Ordinal);
        Assert.Contains("Erol", sheet.Cell("B7").GetString(), StringComparison.Ordinal);

        var pdf = new ApplicationWordReportOfficePreviewPdfConverter()
            .TryConvertToPdf(output.ToArray(), "cakylyk.xlsx");
        Assert.NotNull(pdf);
        Assert.NotEmpty(pdf);
    }

    private static byte[] WorkbookWithOverlappingColumns()
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.AddWorksheet("Sanaw");
        sheet.Cell("H1").Value = "Header";
        sheet.Range("H1:N1").Merge();
        sheet.Cell("A3").Value = "Title";
        sheet.Range("A3:N3").Merge();
        sheet.Cell("A6").Value = "{{#ds.rows}}{{.RNUM}}";
        sheet.Cell("B6").Value = "{{.PLN}}";
        sheet.Cell("N6").Value = "{{.PBZLN}}";
        sheet.Cell("A7").Value = "{{/ds.rows}}";
        sheet.Cell("A9").Value = "Footer";
        sheet.Range("A9:E9").Merge();
        for (var column = 1; column <= 14; column++)
            sheet.Column(column).Width = 8 + column;
        sheet.Column(10).Width = 31;
        sheet.Column(11).Width = 37;

        using var clean = new MemoryStream();
        workbook.SaveAs(clean);
        return WidenColumnNineAcrossTenAndEleven(clean.ToArray());
    }

    /// <summary>Same shape as the cloned Çakylyk workbook: col 9–11 plus separate cols 10 and 11.</summary>
    private static byte[] WidenColumnNineAcrossTenAndEleven(byte[] content)
    {
        var input = new MemoryStream();
        input.Write(content, 0, content.Length);
        input.Position = 0;
        using var zip = new ZipArchive(input, ZipArchiveMode.Update, leaveOpen: true);
        var entry = zip.GetEntry("xl/worksheets/sheet1.xml")!;
        XDocument document;
        using (var reader = entry.Open())
            document = XDocument.Load(reader);

        XNamespace ns = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        var columnNine = document
            .Descendants(ns + "col")
            .First(element => element.Attribute("min")?.Value == "9");
        columnNine.SetAttributeValue("max", "11");

        using var xml = new MemoryStream();
        document.Save(xml);
        entry.Delete();
        var replacement = zip.CreateEntry("xl/worksheets/sheet1.xml");
        using var writer = replacement.Open();
        xml.Position = 0;
        xml.CopyTo(writer);
        writer.Dispose();
        zip.Dispose();
        return input.ToArray();
    }

    private static ApplicationRosterMergeLine Line(string last) =>
        new()
        {
            Person = new Person { LastName = last },
        };

    private sealed class UnusedExtractor : IExcelTemplatePlaceholderExtractor
    {
        public Task<IList<string>> ExtractPlaceholdersAsync(Stream xlsxStream) =>
            Task.FromResult<IList<string>>(Array.Empty<string>());
    }
}
