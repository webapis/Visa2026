using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Threading.Tasks;
using System.Xml.Linq;
using ClosedXML.Excel;
using ClosedXML.Graphics;
using DevExpress.Persistent.BaseImpl.EF;
using Visa2026.Module.BusinessObjects;
using Visa2026.Module.Services.ExcelReports;
using Visa2026.Module.Services.UserReports;
using Visa2026.Module.Services.WordReports;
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
        sheet.Cell(1, 1).Value = "Daşary ýurt raýatlarynyň sanawy";
        sheet.Cell(5, 1).Value = "№";
        sheet.Cell(5, 2).Value = "Familiýasy";
        sheet.Cell(5, 3).Value = "Ady";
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

        Assert.Equal("Sanaw!$5:$5", PrintTitles(output.ToArray()));
        Assert.Equal(
            "Sanaw!$5:$5",
            PrintTitles(ExcelPreviewPageLayout.PersistForLibreOffice(output.ToArray())));

        output.Position = 0;
        using var generated = new XLWorkbook(output);
        var result = generated.Worksheet(1);
        Assert.True(result.Column(4).Width > 8, $"generated birth column {result.Column(4).Width}");
        Assert.True(result.Row(6).Height > 15, $"generated row height {result.Row(6).Height}");
        Assert.Equal(11, result.Cell(5, 4).Style.Font.FontSize);
        Assert.Equal(11, result.Cell(6, 4).Style.Font.FontSize);
        Assert.Equal("Times New Roman", result.Cell(6, 4).Style.Font.FontName);
        Assert.Equal(5, result.PageSetup.FirstRowToRepeatAtTop);
        Assert.Equal(5, result.PageSetup.LastRowToRepeatAtTop);
        Assert.Equal(XLPaperSize.A4Paper, result.PageSetup.PaperSize);
        Assert.Equal(0.25, result.PageSetup.Margins.Left, 3);
        Assert.Equal(0.25, result.PageSetup.Margins.Right, 3);
        Assert.Equal(0.25, result.PageSetup.Margins.Top, 3);
        Assert.Equal(0.25, result.PageSetup.Margins.Bottom, 3);
    }

    [Fact]
    public void ApplyPrintFit_includes_the_second_row_of_a_merged_signatory()
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.AddWorksheet("Sanaw");
        sheet.Cell(1, 1).Value = "Daşary ýurt raýatlarynyň sanawy";
        sheet.Cell(3, 1).Value = "№";
        sheet.Cell(3, 2).Value = "Familiýasy";
        sheet.Cell(3, 3).Value = "Ady";
        sheet.Cell(4, 1).Value = "1";
        sheet.Cell(4, 2).Value = "Başkurt";
        sheet.Cell(6, 2).Value = "“Türkmengaz” döwlet konserniniň\nbaşlygynyň orunbasary";
        sheet.Range("B6:F7").Merge();
        sheet.Cell(6, 11).Value = "M.Arçaýew";
        sheet.Range("K6:M7").Merge();
        sheet.Row(6).Height = 55;
        sheet.Row(7).Height = 35;

        ExcelListSheetFit.ApplyPrintFit(sheet);

        var printArea = sheet.PageSetup.PrintAreas.Single().RangeAddress;
        Assert.Equal(7, printArea.LastAddress.RowNumber);
    }

    [Fact]
    public void RepeatHeaderRows_keeps_the_column_names_and_the_number_row()
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.AddWorksheet("Sanaw");
        sheet.Cell(1, 1).Value = "\"Türkmengaz\" döwlet konserniniň";
        sheet.Cell(2, 1).Value = "Daşary ýurt raýatlarynyň sanawy";
        sheet.Cell(4, 1).Value = "№";
        sheet.Cell(4, 2).Value = "Familiýasy";
        sheet.Cell(4, 3).Value = "Ady";
        sheet.Cell(4, 4).Value = "Doglan senesi we ýeri";
        sheet.Cell(5, 1).Value = "1";
        sheet.Cell(5, 2).Value = "2";
        sheet.Cell(5, 3).Value = "3";
        sheet.Cell(5, 4).Value = "4";
        sheet.Cell(6, 1).Value = "1";
        sheet.Cell(6, 2).Value = "Aydogan";

        ExcelListSheetFit.RepeatHeaderRows(sheet, firstDataRow: 6);

        Assert.Equal(4, sheet.PageSetup.FirstRowToRepeatAtTop);
        Assert.Equal(5, sheet.PageSetup.LastRowToRepeatAtTop);
    }

    [Theory]
    [InlineData(true, 59.86)]
    [InlineData(false, 68.6)]
    public void ApplyPrintFit_keeps_the_gurlusyk_purpose_column_as_wide_as_the_source_file(bool letter, double width)
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.AddWorksheet("Sanaw");
        sheet.PageSetup.PageOrientation = XLPageOrientation.Landscape;
        sheet.Cell(3, 10).Value = "Wezipesi";
        sheet.Cell(3, 11).Value = letter ? "Gelmeginiň maksady" : "Gelmeginiň\r\nmaksady";
        sheet.Cell(3, 12).Value = letter
            ? "Çagyrýan Tarap"
            : "Soralýan wizanyň (çakylygyň) möhleti we gezekligi";
        sheet.Cell(4, 10).Value = "Taslamanyň gözegçilik bölüminiň başlygy";
        sheet.Cell(4, 11).Value = "Taslamalaryň üstünlikli tamamlanmagyny üpjün etmek üçin zerur serişdeleri dolandyrýar we gözegçilikde saklaýar.";
        sheet.Cell(4, 12).Value = letter ? "“Çalık Enerji Sanaýi ve Ticaret A.Ş” kompaniýasy" : "13.09.2026";
        foreach (var column in new[] { 10, 11, 12 })
        {
            sheet.Column(column).Width = 18;
            sheet.Cell(3, column).Style.Font.FontName = "Times New Roman";
            sheet.Cell(4, column).Style.Font.FontName = "Times New Roman";
            sheet.Cell(4, column).Style.Alignment.WrapText = true;
        }

        ExcelListSheetFit.ApplyPrintFit(sheet);

        Assert.True(sheet.Column(11).Width >= width - 0.05, $"purpose column width {sheet.Column(11).Width}");
        Assert.True(sheet.Column(10).Width < width, $"position column width {sheet.Column(10).Width}");
    }

    [Theory]
    [InlineData("Gelmeginiň maksady", "{{.RGEL}}", "Türkmenistandaky salgysy", "{{.ADRS}}")]
    [InlineData("Maksady", "{{.WDUT}}", "Salgy", "{{.ADRS}}")]
    [InlineData("Gelme-\nginiň maksady", "Gözegçi", "Türkmenistandaky\nsalgysy", "Aşgabat")]
    public async Task Generate_keeps_the_cancel_visa_purpose_and_address_widths(
        string purposeHeader, string purposeCell, string addressHeader, string addressCell)
    {
        using var generated = await GeneratePurposeList("cancel_visa", purposeHeader, purposeCell, addressHeader, addressCell);
        var sheet = generated.Worksheet(1);

        Assert.Equal(28, sheet.Column(3).Width, 1);
        Assert.Equal(32, sheet.Column(4).Width, 1);
        Assert.True(sheet.Cell(3, 3).Style.Alignment.WrapText);
    }

    [Fact]
    public async Task Generate_keeps_the_wide_purpose_column_on_other_profiles()
    {
        using var generated = await GeneratePurposeList(
            "extend_visa_wp", "Gelmeginiň maksady", "{{.WDUT}}", "Türkmenistandaky salgysy", "{{.ADRS}}");
        var sheet = generated.Worksheet(1);

        Assert.Equal(ExcelListSheetFit.GurlusykElektronPurposeWidth, sheet.Column(3).Width, 1);
        Assert.True(sheet.Column(4).Width < 28, $"address column width {sheet.Column(4).Width}");
    }

    [Theory]
    [InlineData("cancel_visa", "CO-belgesi", "{{.VCON}}", "CO0219309")]
    [InlineData("cancel_visa", "CO-belgesi", "CO0200117", "CO0219309")]
    [InlineData("cancel_visa", "CO belgisi", "CO0200117", "CO0219309")]
    [InlineData("cancel_visa", "CO-belgesi", "{{.VNUM}}", "A1733485")]
    [InlineData("extend_visa_wp", "CO-belgesi", "CO0200117", "CO0200117")]
    public async Task Generate_prints_the_co_number_of_the_case_that_issued_the_visa(
        string profileCode, string header, string cell, string expected)
    {
        var visa = new Visa
        {
            VisaNumber = "A1733485",
            ProcessNumber = "CO0000001",
            IssuingApplicationProfileInstance = new ApplicationProfileInstance { ProcessNumber = "CO0219309" },
        };

        using var generated = await GeneratePurposeList(profileCode, "Gelmeginiň maksady", "{{.RGEL}}", header, cell, visa);

        Assert.Equal(expected, generated.Worksheet(1).Cell(4, 4).GetString());
    }

    [Theory]
    [InlineData("CO0200117", "CO0200117")]
    [InlineData("A1690337", "")]
    [InlineData(null, "")]
    public void Co_number_falls_back_to_the_visa_without_an_issuing_case(string stored, string expected)
    {
        var line = new ApplicationRosterMergeLine
        {
            CurrentVisa = new Visa { VisaNumber = "A1690337", ProcessNumber = stored },
        };

        Assert.Equal(expected, line.Visa_ProcessNumber);
    }

    private static async Task<XLWorkbook> GeneratePurposeList(
        string profileCode, string purposeHeader, string purposeCell, string addressHeader, string addressCell, Visa visa = null)
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.AddWorksheet("Sanaw");
        sheet.Cell(1, 1).Value = "Daşary ýurt raýatynyň sanawy";
        sheet.Range(1, 1, 1, 4).Merge();
        sheet.Cell(3, 1).Value = "№";
        sheet.Cell(3, 2).Value = "Familiýasy";
        sheet.Cell(3, 3).Value = purposeHeader;
        sheet.Cell(3, 4).Value = addressHeader;
        sheet.Cell(4, 1).Value = "{{#ds.rows}}{{.RNUM}}";
        sheet.Cell(4, 2).Value = "{{.PLN}}";
        sheet.Cell(4, 3).Value = purposeCell;
        sheet.Cell(4, 4).Value = addressCell;
        sheet.Cell(5, 1).Value = "{{/ds.rows}}";
        sheet.Column(3).Width = 20;
        sheet.Column(4).Width = 26;

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        var template = new UserReportTemplate
        {
            ExcelMergeMode = ExcelMergeMode.ItemList,
            TemplateOutputFormat = TemplateOutputFormat.Excel,
            TemplateFile = new FileData { FileName = "Wizany_Yatyrmak_template.xlsx", Content = stream.ToArray() },
        };

        var output = new MemoryStream();
        await new ExcelReportGenerator(new UnusedExtractor()).GenerateAsync(
            template,
            new ApplicationProfileInstance { ApplicationProfile = new ApplicationProfile { Code = profileCode } },
            output,
            [
                new ApplicationRosterMergeLine
                {
                    Person = new Person { LastName = "Alparslan" },
                    CurrentVisa = visa,
                    CurrentWorkDuty = new WorkDuty { Description = "Güýç we paýlaýjy transformatorlary işe girizmek işleriniň gözegçisi" },
                    Address1Text = "Balkan wel.T-başy-Garabogaz awtomobil ýol-ň 6-7-nji km.günbatar tarapynda ýerleşýän Çalyk Enerji UÝJ",
                },
            ]);

        output.Position = 0;
        return new XLWorkbook(output);
    }

    [Fact]
    public void ApplyPrintFit_narrows_a_wide_list_onto_one_page_and_keeps_a_date_on_one_line()
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.AddWorksheet("Sanaw");
        sheet.PageSetup.PageOrientation = XLPageOrientation.Landscape;
        sheet.PageSetup.PaperSize = XLPaperSize.LetterPaper;

        var headers = new[]
        {
            "№", "Familiýasy", "Ady", "Doglan senesi we ýeri", "Jynsy", "Raýatlygy",
            "Pasport belgisi we möhleti", "Bilimi we okan ýeri", "Bilimine görä hünäri",
            "Wezipesi", "Milleti we gelip çykyşy", "Türkmenistanda salgysy",
            "Daşary ýurtdaky salgysy", "Berjak serhet ýakasy",
        };
        for (var column = 1; column <= headers.Length; column++)
        {
            sheet.Cell(5, column).Value = headers[column - 1];
            sheet.Cell(5, column).Style.Font.FontName = "Times New Roman";
            sheet.Cell(5, column).Style.Font.FontSize = 13;
            sheet.Cell(5, column).Style.Font.Bold = true;
            sheet.Cell(5, column).Style.Alignment.WrapText = true;
            sheet.Column(column).Width = column == 1 ? 6 : 28;
        }

        sheet.Cell(6, 1).Value = "1";
        sheet.Cell(6, 2).Value = "Aydogan";
        sheet.Cell(6, 3).Value = "Mehmet";
        sheet.Cell(6, 4).Value = "27.06.1981\nPakistan\nPakistan Yslam Respublikasy";
        sheet.Cell(6, 5).Value = "Erkek";
        sheet.Cell(6, 6).Value = "NOR";
        sheet.Cell(6, 7).Value = "CFF639170\n28.10.2027";
        sheet.Cell(6, 12).Value = "Mary welaýatynyň, Mary etraby, Şatlyk Gurbansoltan ýaşaýyş 57 öýi, Ýylgyýan Çalşyk Enerji UÝJ";
        sheet.Cell(6, 13).Value = "NOR, Sofie Roos Veg 14, 2040 Klafta, Norway";
        for (var column = 1; column <= headers.Length; column++)
        {
            sheet.Cell(6, column).Style.Font.FontName = "Times New Roman";
            sheet.Cell(6, column).Style.Font.FontSize = 13;
            sheet.Cell(6, column).Style.Alignment.WrapText = true;
        }

        sheet.Row(6).Height = 18;
        ExcelListSheetFit.Apply(sheet);
        var addressWidth = sheet.Column(12).Width;
        var heightAfterFit = sheet.Row(6).Height;
        ExcelListSheetFit.ApplyPrintFit(sheet);
        Assert.True(sheet.Column(12).Width < addressWidth, $"address column {sheet.Column(12).Width} should be narrower than {addressWidth}");
        Assert.True(sheet.Row(6).Height >= heightAfterFit, $"row height {sheet.Row(6).Height} should grow to the wrapped lines");

        var engine = DefaultGraphicEngine.Instance.Value;
        var mdw = Math.Max(1, (int)Math.Round(engine.GetMaxDigitWidth(workbook.Style.Font, 96)));
        var total = ExcelListSheetFit.ColumnPixels(sheet, headers.Length, mdw);
        var pagePx = ((297d / 25.4d) - 0.25d - 0.25d) * 96d;
        Assert.True(
            total <= pagePx + mdw,
            $"print width {total}px exceeds one A4 landscape page");

        var columnPx = Math.Truncate(((256d * sheet.Column(4).Width + Math.Truncate(128d / mdw)) / 256d) * mdw);
        var available = columnPx - mdw - 4;
        var dateWidth = engine.GetTextWidth("27.06.1981", sheet.Cell(6, 4).Style.Font, 96);
        Assert.True(dateWidth <= available, $"date {dateWidth}px does not fit in {available}px");
        Assert.True(sheet.Row(6).Height > 18, $"row height {sheet.Row(6).Height}");
        Assert.Equal(13, sheet.Cell(6, 4).Style.Font.FontSize);
        Assert.True(sheet.Cell(6, 12).Style.Alignment.WrapText);
        Assert.Equal(XLPageOrientation.Landscape, sheet.PageSetup.PageOrientation);
        Assert.Equal(XLPaperSize.A4Paper, sheet.PageSetup.PaperSize);
        Assert.Equal(1, sheet.PageSetup.PagesWide);
        Assert.Equal(0, sheet.PageSetup.PagesTall);
        Assert.Equal(0.25, sheet.PageSetup.Margins.Left, 3);
        Assert.Equal(0.25, sheet.PageSetup.Margins.Right, 3);
    }

    /// <summary>LibreOffice repeats the header on later pages only when the rows are written with <c>$</c>.</summary>
    private static string PrintTitles(byte[] xlsx)
    {
        using var zip = new ZipArchive(new MemoryStream(xlsx), ZipArchiveMode.Read);
        using var stream = zip.GetEntry("xl/workbook.xml")!.Open();
        return XDocument.Load(stream).Descendants()
            .Single(node => node.Name.LocalName == "definedName"
                && (string?)node.Attribute("name") == "_xlnm.Print_Titles")
            .Value;
    }

    private sealed class UnusedExtractor : IExcelTemplatePlaceholderExtractor
    {
        public Task<System.Collections.Generic.IList<string>> ExtractPlaceholdersAsync(Stream xlsxStream) =>
            Task.FromResult<System.Collections.Generic.IList<string>>(System.Array.Empty<string>());
    }
}
