using System.IO;
using System.IO.Compression;
using ClosedXML.Excel;
using Visa2026.Module.Services.ExcelReports;
using Xunit;

namespace Visa2026.Module.Tests.Services.ExcelReports;

public class ExcelListLastPageTests
{
    private const int HeaderRow = 3;
    private const int FirstDataRow = 4;

    [Fact]
    public void Last_person_moves_with_the_signatory_when_every_person_fits_on_the_first_page()
    {
        using var workbook = new XLWorkbook();
        var sheet = Sheet(workbook, people: 4, rowHeight: 120, signatoryHeight: 60);

        Assert.True(ExcelListLastPage.Apply(sheet, FirstDataRow, FirstDataRow + 3));
        Assert.Equal(FirstDataRow + 2, Assert.Single(sheet.PageSetup.RowBreaks));
    }

    [Fact]
    public void Signatory_that_fits_under_the_table_stays_on_the_same_page()
    {
        using var workbook = new XLWorkbook();
        var sheet = Sheet(workbook, people: 3, rowHeight: 120, signatoryHeight: 60);

        ExcelListLastPage.Apply(sheet, FirstDataRow, FirstDataRow + 2);
        Assert.Empty(sheet.PageSetup.RowBreaks);
    }

    [Fact]
    public void Signatory_stays_when_Preview_fits_it_by_shrinking_the_sheet()
    {
        using var workbook = new XLWorkbook();
        var sheet = Sheet(workbook, people: 4, rowHeight: 115.5, signatoryHeight: 48);

        ExcelListLastPage.Apply(sheet, FirstDataRow, FirstDataRow + 3);
        Assert.Empty(sheet.PageSetup.RowBreaks);
    }

    [Fact]
    public void Empty_row_of_a_merged_signatory_does_not_move_the_last_person()
    {
        using var workbook = new XLWorkbook();
        var sheet = Sheet(workbook, people: 4, rowHeight: 115.5, signatoryHeight: 48);
        var signatoryRow = FirstDataRow + 5;
        sheet.Range(signatoryRow, 2, signatoryRow + 1, 3).Merge();
        sheet.Row(signatoryRow + 1).Height = 9;

        ExcelListLastPage.Apply(sheet, FirstDataRow, FirstDataRow + 3);
        Assert.Empty(sheet.PageSetup.RowBreaks);
    }

    [Fact]
    public void One_person_stays_on_the_first_page_and_the_header_does_not_repeat()
    {
        using var workbook = new XLWorkbook();
        var sheet = Sheet(workbook, people: 1, rowHeight: 480, signatoryHeight: 60);

        Assert.False(ExcelListLastPage.Apply(sheet, FirstDataRow, FirstDataRow));
        Assert.Empty(sheet.PageSetup.RowBreaks);
    }

    [Fact]
    public void Last_person_moves_to_the_signatory_page_on_a_longer_list()
    {
        // Page 1 holds the heading and 4 people. Page 2 holds the header and 4 people, and then no signatory.
        using var workbook = new XLWorkbook();
        var sheet = Sheet(workbook, people: 8, rowHeight: 120, signatoryHeight: 60);
        var lastDataRow = FirstDataRow + 7;

        Assert.True(ExcelListLastPage.Apply(sheet, FirstDataRow, lastDataRow));
        Assert.Equal(lastDataRow - 1, Assert.Single(sheet.PageSetup.RowBreaks));
    }

    [Fact]
    public void Longer_list_keeps_its_pages_when_a_person_already_shares_the_signatory_page()
    {
        using var workbook = new XLWorkbook();
        var sheet = Sheet(workbook, people: 6, rowHeight: 120, signatoryHeight: 60);

        Assert.True(ExcelListLastPage.Apply(sheet, FirstDataRow, FirstDataRow + 5));
        Assert.Empty(sheet.PageSetup.RowBreaks);
    }

    [Fact]
    public void List_without_a_signatory_keeps_the_repeated_header()
    {
        using var workbook = new XLWorkbook();
        var sheet = Sheet(workbook, people: 8, rowHeight: 120, signatoryHeight: 0);

        Assert.True(ExcelListLastPage.Apply(sheet, FirstDataRow, FirstDataRow + 7));
        Assert.Empty(sheet.PageSetup.RowBreaks);
    }

    [Fact]
    public void RemoveFromFirstSheet_clears_a_header_saved_in_the_template_and_keeps_the_print_area()
    {
        using var workbook = new XLWorkbook();
        var sheet = Sheet(workbook, people: 1, rowHeight: 40, signatoryHeight: 60);
        sheet.PageSetup.PrintAreas.Add("A1:C6");
        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        Assert.Contains("Print_Titles", WorkbookXml(stream.ToArray()));

        var cleared = ExcelPrintTitles.RemoveFromFirstSheet(stream.ToArray());

        Assert.DoesNotContain("Print_Titles", WorkbookXml(cleared));
        Assert.Contains("Print_Area", WorkbookXml(cleared));
        using var reopened = new XLWorkbook(new MemoryStream(cleared));
        Assert.Equal("1", reopened.Worksheet(1).Cell(FirstDataRow, 1).GetString());
    }

    /// <summary>A4 landscape, 0.25 inch margins: about 559 points of rows on a page.</summary>
    private static IXLWorksheet Sheet(XLWorkbook workbook, int people, double rowHeight, double signatoryHeight)
    {
        var sheet = workbook.AddWorksheet("Sanaw");
        sheet.PageSetup.PageOrientation = XLPageOrientation.Landscape;
        sheet.PageSetup.Margins.Top = 0.25;
        sheet.PageSetup.Margins.Bottom = 0.25;
        sheet.Cell(1, 1).Value = "Daşary ýurt raýatlarynyň sanawy";
        sheet.Cell(HeaderRow, 1).Value = "№";
        sheet.Cell(HeaderRow, 2).Value = "Familiýasy";
        sheet.Cell(HeaderRow, 3).Value = "Ady";
        sheet.Row(1).Height = 15;
        sheet.Row(2).Height = 5;
        sheet.Row(HeaderRow).Height = 20;
        sheet.PageSetup.SetRowsToRepeatAtTop(HeaderRow, HeaderRow);
        for (var index = 0; index < people; index++)
        {
            sheet.Cell(FirstDataRow + index, 1).Value = (index + 1).ToString();
            sheet.Row(FirstDataRow + index).Height = rowHeight;
        }

        if (signatoryHeight > 0)
        {
            var row = FirstDataRow + people + 1;
            sheet.Cell(row, 2).Value = "M.Arçaýew";
            sheet.Row(row).Height = signatoryHeight;
        }

        return sheet;
    }

    private static string WorkbookXml(byte[] xlsx)
    {
        using var zip = new ZipArchive(new MemoryStream(xlsx), ZipArchiveMode.Read);
        using var reader = new StreamReader(zip.GetEntry("xl/workbook.xml")!.Open());
        return reader.ReadToEnd();
    }
}
