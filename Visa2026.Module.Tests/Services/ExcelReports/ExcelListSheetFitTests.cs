using System.IO;
using System.Threading.Tasks;
using ClosedXML.Excel;
using ClosedXML.Graphics;
using DevExpress.Persistent.BaseImpl.EF;
using Visa2026.Module.BusinessObjects;
using Visa2026.Module.Services.ExcelReports;
using Visa2026.Module.Services.UserReports;
using Xunit;

namespace Visa2026.Module.Tests.Services.ExcelReports;

public class ExcelListSheetFitTests
{
    [Fact]
    public void Apply_widens_the_birth_column_and_grows_a_row_that_clips_wrapped_text()
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.AddWorksheet("Sanaw");
        sheet.Column(4).Width = 8;
        sheet.Column(12).Width = 18;
        var birth = sheet.Cell(6, 4);
        birth.Value = "17.10.1984\nIndoneziýa\nJakarta";
        birth.Style.Font.FontName = "Times New Roman";
        birth.Style.Font.FontSize = 13;
        birth.Style.Alignment.WrapText = true;

        var address = sheet.Cell(6, 12);
        address.Value = "Ahal welaýatynyň Akbugdaý etraby aýlaw awtomobil ýolunyň D/G-D tarapynda ýerleşýän Çalyk Energi UÝJ Mary welaýaty Murap etr";
        address.Style.Font.FontName = "Times New Roman";
        address.Style.Font.FontSize = 13;
        address.Style.Alignment.WrapText = true;
        sheet.Row(6).Height = 30;

        ExcelListSheetFit.Apply(sheet);

        Assert.True(sheet.Column(4).Width > 12, $"birth column width {sheet.Column(4).Width}");
        Assert.True(sheet.Column(12).Width <= ExcelListSheetFit.MaxUnwrappedLineWidth + 2, $"address column width {sheet.Column(12).Width}");
        Assert.True(sheet.Row(6).Height > 30, $"row height {sheet.Row(6).Height}");

        var engine = DefaultGraphicEngine.Instance.Value;
        var mdw = (int)System.Math.Round(engine.GetMaxDigitWidth(workbook.Style.Font, 96));
        var columnPx = System.Math.Truncate(((256d * sheet.Column(4).Width + System.Math.Truncate(128d / mdw)) / 256d) * mdw);
        var available = columnPx - mdw - 4;
        var dateWidth = engine.GetTextWidth("17.10.1984", birth.Style.Font, 96);
        Assert.True(dateWidth <= available, $"date {dateWidth}px does not fit in {available}px");
    }

    [Fact]
    public void Apply_keeps_a_merged_footer_from_stretching_its_first_column()
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.AddWorksheet("Sanaw");
        sheet.Column(1).Width = 12;
        sheet.Cell(9, 1).Value = "“Türkmengaz” döwlet konserniniň başlygynyň orunbasary";
        sheet.Cell(9, 1).Style.Font.FontSize = 18;
        sheet.Range("A9:E9").Merge();
        sheet.Row(9).Height = 40;

        ExcelListSheetFit.Apply(sheet);

        Assert.True(sheet.Column(1).Width < 30, $"footer column width {sheet.Column(1).Width}");
        Assert.True(sheet.Row(9).Height >= 40, $"footer row height {sheet.Row(9).Height}");
    }

    [Fact]
    public async Task Generate_widens_a_narrow_date_column_on_the_downloaded_workbook()
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.AddWorksheet("Sanaw");
        sheet.Column(4).Width = 6;
        var header = sheet.Cell(5, 4);
        header.Value = "Doglan senesi we ýeri";
        header.Style.Font.FontName = "Times New Roman";
        header.Style.Font.FontSize = 13;
        sheet.Cell(6, 1).Value = "{{#ds.rows}}{{.RNUM}}";
        sheet.Cell(6, 4).Value = "17.10.1984";
        sheet.Cell(6, 4).Style.Font.FontSize = 13;
        sheet.Cell(7, 1).Value = "{{/ds.rows}}";
        sheet.Row(6).Height = 15;

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        var template = new UserReportTemplate
        {
            ExcelMergeMode = ExcelMergeMode.ItemList,
            TemplateOutputFormat = TemplateOutputFormat.Excel,
            TemplateFile = new FileData { FileName = "sanaw.xlsx", Content = stream.ToArray() },
        };

        using var output = new MemoryStream();
        await new ExcelReportGenerator(new UnusedExtractor()).GenerateAsync(
            template,
            new ApplicationProfileInstance(),
            output,
            [new ApplicationRosterMergeLine()]);

        output.Position = 0;
        using var generated = new XLWorkbook(output);
        var result = generated.Worksheet(1);
        Assert.True(result.Column(4).Width > 12, $"generated birth column {result.Column(4).Width}");
        Assert.True(result.Row(6).Height > 15, $"generated row height {result.Row(6).Height}");
    }

    private sealed class UnusedExtractor : IExcelTemplatePlaceholderExtractor
    {
        public Task<System.Collections.Generic.IList<string>> ExtractPlaceholdersAsync(Stream xlsxStream) =>
            Task.FromResult<System.Collections.Generic.IList<string>>(System.Array.Empty<string>());
    }
}
