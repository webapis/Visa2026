using ClosedXML.Excel;
using PdfSharpCore.Pdf.IO;
using Visa2026.Module.Services.WordReports;
using Xunit;

namespace Visa2026.Module.Tests.Services;

public class ExcelPreviewPageLayoutTests
{
    [Fact]
    public void ShouldUseLandscape_when_page_setup_is_landscape()
    {
        Assert.True(ExcelPreviewPageLayout.ShouldUseLandscape(true, usedColumnCount: 2, usedCharacterWidth: 20));
    }

    [Fact]
    public void ShouldUseLandscape_when_used_range_is_wider_than_portrait()
    {
        Assert.True(ExcelPreviewPageLayout.ShouldUseLandscape(false, usedColumnCount: 11, usedCharacterWidth: 140));
    }

    [Fact]
    public void ShouldUseLandscape_false_for_narrow_letter_sheet()
    {
        Assert.False(ExcelPreviewPageLayout.ShouldUseLandscape(false, usedColumnCount: 3, usedCharacterWidth: 40));
    }

    [Fact]
    public void StampFromContent_sets_landscape_on_wide_sanaw()
    {
        var stamped = ExcelPreviewPageLayout.StampFromContent(WideSanawXlsx());
        using var workbook = new XLWorkbook(new MemoryStream(stamped));
        Assert.Equal(XLPageOrientation.Landscape, workbook.Worksheet(1).PageSetup.PageOrientation);
    }

    [Fact]
    public void TryConvertToPdf_ignores_stale_print_area_on_a_wide_sanaw()
    {
        var pdf = new ApplicationWordReportOfficePreviewPdfConverter()
            .TryConvertToPdf(WideSanawWithStalePrintArea(), "Dasary_yurt_rayatlarynyn_sanawy.xlsx");

        Assert.NotNull(pdf);
        using var document = PdfReader.Open(new MemoryStream(pdf!), PdfDocumentOpenMode.Import);
        var page = document.Pages[0];
        Assert.True(page.Width.Point > page.Height.Point);
        Assert.True(page.Width.Point > 400, "Stale print area must not collapse the sanaw to a narrow page.");
    }

    [Fact]
    public void TryConvertToPdf_prints_the_data_on_A4_when_formatting_extends_past_it()
    {
        var pdf = new ApplicationWordReportOfficePreviewPdfConverter()
            .TryConvertToPdf(SmallTableWithFarFormatting(), "sanaw.xlsx");

        Assert.NotNull(pdf);
        using var document = PdfReader.Open(new MemoryStream(pdf!), PdfDocumentOpenMode.Import);
        var page = document.Pages[0];
        var longSide = Math.Max(page.Width.Point, page.Height.Point);
        Assert.InRange(longSide, 800, 860);
    }

    [Fact]
    public void Prepare_keeps_merged_title_and_signatory_row_heights()
    {
        var prepared = ApplicationWordReportOfficePreviewPdfConverter.PrepareWorkbookForPreview(
            SanawWithMergedTitleAndSignatory());

        Assert.NotNull(prepared);
        using var workbook = new XLWorkbook(new MemoryStream(prepared!));
        var sheet = workbook.Worksheet(1);
        Assert.True(sheet.Row(1).Height > 30, "The merged letter heading must keep the Excel row height.");
        Assert.True(sheet.Row(9).Height > 30, "The merged signatory must keep the Excel row height.");
        Assert.True(sheet.Column(12).Width > 35, "Preview must not narrow a column the Excel file already sized.");
    }

    [Fact]
    public void TryConvertToPdf_wide_sanaw_page_is_landscape()
    {
        var pdf = new ApplicationWordReportOfficePreviewPdfConverter()
            .TryConvertToPdf(WideSanawXlsx(), "Hasaba almak sanawy.xlsx");

        Assert.NotNull(pdf);
        using var document = PdfReader.Open(new MemoryStream(pdf!), PdfDocumentOpenMode.Import);
        var page = document.Pages[0];
        Assert.True(page.Width.Point > page.Height.Point);
    }

    [Fact]
    public void RestoreAutomaticRowHeights_clears_a_default_height_stamped_on_an_automatic_row()
    {
        byte[] original;
        using (var workbook = new XLWorkbook())
        {
            var sheet = workbook.AddWorksheet("Sanaw");
            sheet.Cell(1, 1).Value = "Heading";
            sheet.Row(1).Height = 28;
            sheet.Cell(2, 1).Value = "A wrapped line that needs more than the default row height";
            using var stream = new MemoryStream();
            workbook.SaveAs(stream);
            original = stream.ToArray();
        }

        byte[] stamped;
        using (var workbook = new XLWorkbook(new MemoryStream(original)))
        {
            workbook.Worksheet(1).Row(2).Height = 15;
            using var stream = new MemoryStream();
            workbook.SaveAs(stream);
            stamped = stream.ToArray();
        }

        var restored = ExcelPreviewPageLayout.RestoreAutomaticRowHeights(original, stamped);
        var persisted = ExcelPreviewPageLayout.PersistForLibreOffice(restored);

        using var check = new XLWorkbook(new MemoryStream(persisted));
        Assert.Equal(28, check.Worksheet(1).Row(1).Height, 1);
        Assert.False(RowHasStoredHeight(persisted, 2), "An automatic row must stay automatic after preview preparation.");
        Assert.True(RowHasStoredHeight(persisted, 1), "A row with its own height must keep that height.");
    }

    private static bool RowHasStoredHeight(byte[] xlsx, int rowNumber)
    {
        using var zip = new System.IO.Compression.ZipArchive(new MemoryStream(xlsx), System.IO.Compression.ZipArchiveMode.Read);
        var entry = zip.GetEntry("xl/worksheets/sheet1.xml");
        Assert.NotNull(entry);
        using var reader = new StreamReader(entry!.Open());
        var xml = reader.ReadToEnd();
        var match = System.Text.RegularExpressions.Regex.Match(xml, "<(?:\\w+:)?row r=\"" + rowNumber + "\"[^>]*>");
        Assert.True(match.Success, "Row " + rowNumber + " is missing.");
        return match.Value.Contains("customHeight", StringComparison.Ordinal) || match.Value.Contains(" ht=", StringComparison.Ordinal);
    }

    [Fact]
    public void PersistForLibreOffice_wide_sanaw_sets_a4_fit_width_and_print_area()
    {
        var letterWide = WideSanawLetterPaper();
        var persisted = ExcelPreviewPageLayout.PersistForLibreOffice(letterWide);

        using var workbook = new XLWorkbook(new MemoryStream(persisted));
        var sheet = workbook.Worksheet(1);
        Assert.Equal(XLPageOrientation.Landscape, sheet.PageSetup.PageOrientation);
        Assert.Equal(XLPaperSize.A4Paper, sheet.PageSetup.PaperSize);
        Assert.Equal(1, sheet.PageSetup.PagesWide);
        Assert.Equal(0, sheet.PageSetup.PagesTall);
        Assert.False(sheet.PageSetup.CenterHorizontally);
        Assert.False(sheet.PageSetup.CenterVertically);
        Assert.Equal(0.25, sheet.PageSetup.Margins.Left, 3);
        Assert.Equal(0.25, sheet.PageSetup.Margins.Right, 3);
        Assert.Equal(0.25, sheet.PageSetup.Margins.Bottom, 3);
        Assert.Equal(0.25, sheet.PageSetup.Margins.Top, 3);
        Assert.NotEmpty(sheet.PageSetup.PrintAreas);
        var printArea = sheet.PageSetup.PrintAreas.First().RangeAddress;
        Assert.Equal(1, printArea.FirstAddress.RowNumber);
        Assert.Equal(1, printArea.FirstAddress.ColumnNumber);
        Assert.Equal(2, printArea.LastAddress.RowNumber);
        Assert.Equal(11, printArea.LastAddress.ColumnNumber);
    }

    [Fact]
    public void PersistForLibreOffice_includes_the_second_row_of_a_merged_signatory()
    {
        byte[] source;
        using (var workbook = new XLWorkbook())
        {
            var sheet = workbook.AddWorksheet("Sanaw");
            sheet.Cell(1, 1).Value = "Daşary ýurt raýatlarynyň sanawy";
            sheet.Cell(3, 1).Value = "Familiýasy";
            sheet.Cell(4, 1).Value = "Başkurt";
            sheet.Cell(6, 2).Value = "“Türkmengaz” döwlet konserniniň\nbaşlygynyň orunbasary";
            sheet.Range("B6:F7").Merge();
            sheet.Cell(6, 11).Value = "M.Arçaýew";
            sheet.Range("K6:M7").Merge();
            sheet.PageSetup.PrintAreas.Add("A1:O6");
            using var stream = new MemoryStream();
            workbook.SaveAs(stream);
            source = stream.ToArray();
        }

        var persisted = ExcelPreviewPageLayout.PersistForLibreOffice(source);
        using var check = new XLWorkbook(new MemoryStream(persisted));
        var printArea = check.Worksheet(1).PageSetup.PrintAreas.Single().RangeAddress;
        Assert.Equal(7, printArea.LastAddress.RowNumber);
    }

    private static byte[] WideSanawLetterPaper()
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.AddWorksheet("Sanaw");
        for (var i = 1; i <= 11; i++)
        {
            sheet.Cell(1, i).Value = "H" + i;
            sheet.Cell(2, i).Value = "x";
            sheet.Column(i).Width = 14;
        }

        sheet.PageSetup.PageOrientation = XLPageOrientation.Landscape;
        sheet.PageSetup.PaperSize = XLPaperSize.LetterPaper;
        sheet.PageSetup.FitToPages(1, 1);
        sheet.PageSetup.CenterHorizontally = true;
        sheet.PageSetup.CenterVertically = true;
        sheet.PageSetup.Margins.Left = 1;
        sheet.PageSetup.Margins.Right = 1;
        sheet.PageSetup.Margins.Top = 1;
        sheet.PageSetup.Margins.Bottom = 1;

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    private static byte[] WideSanawXlsx()
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.AddWorksheet("Sanaw");
        var headers = new[]
        {
            "No", "Familiyasy", "Ady", "Doglan senesi", "Jynsy", "Milleti",
            "Pasport", "Berlen senesi", "Girelgi", "Hasaba alnan", "Bellik",
        };
        for (var i = 0; i < headers.Length; i++)
        {
            sheet.Cell(1, i + 1).Value = headers[i];
            sheet.Cell(2, i + 1).Value = "x";
            sheet.Column(i + 1).Width = 14;
        }

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    private static byte[] SmallTableWithFarFormatting()
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.AddWorksheet("Sanaw");
        sheet.Cell(1, 1).Value = "No";
        sheet.Cell(1, 2).Value = "Familiyasy";
        sheet.Cell(1, 3).Value = "Ady";
        sheet.Cell(2, 1).Value = "1";
        sheet.Cell(2, 2).Value = "Berdiyew";
        sheet.Cell(2, 3).Value = "Aman";
        sheet.Column(30).Width = 40;
        sheet.Row(80).Height = 80;
        sheet.PageSetup.FitToPages(1, 1);

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    private static byte[] SanawWithMergedTitleAndSignatory()
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.AddWorksheet("Sanaw");
        sheet.Cell("H1").Value = "\"Türkmengaz\" döwlet konserniniň\n2026-nji ýylyň belgili hatynyň goşundysy";
        sheet.Range("H1:N1").Merge();
        sheet.Row(1).Height = 45;
        sheet.Cell("A3").Value = "Daşary ýurt raýatynyň sanawy";
        sheet.Range("A3:N3").Merge();
        sheet.Cell("A5").Value = "Familiýasy";
        sheet.Cell("L5").Value = "Türkmenistandaky salgysy";
        sheet.Cell("A6").Value = "Östündağ";
        sheet.Cell("L6").Value = "Ahal welaýaty";
        sheet.Cell("A9").Value = "\"Türkmengaz\" döwlet konserniniň\nbaşlygynyň orunbasary";
        sheet.Range("A9:E9").Merge();
        sheet.Row(9).Height = 40;
        sheet.Cell("K9").Value = "M.Arçaýew";
        sheet.Column(12).Width = 40;
        sheet.PageSetup.PageOrientation = XLPageOrientation.Landscape;

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    private static byte[] WideSanawWithStalePrintArea()
    {
        var bytes = WideSanawXlsx();
        using var workbook = new XLWorkbook(new MemoryStream(bytes));
        var sheet = workbook.Worksheet(1);
        sheet.PageSetup.PrintAreas.Clear();
        sheet.PageSetup.PrintAreas.Add("A1");
        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }
}