#nullable enable

using System;
using ClosedXML.Excel;

namespace Visa2026.Module.Services.ExcelReports;

/// <summary>
/// Keeps the signatory from standing alone on the last page. When it does not fit under the
/// table, the last person moves to the next page with it, under the repeated table header.
/// The scales below were measured on the production list templates (LibreOffice 26.8, Excel 365).
/// </summary>
internal static class ExcelListLastPage
{
    private const double PointsPerInch = 72;

    /// <summary>LibreOffice (Preview) prints at a whole percent, a little under the page-width ratio.</summary>
    private const double PreviewFit = 0.946;

    /// <summary>LibreOffice shrinks the sheet by up to this many percent more when that saves a page.</summary>
    private const int PreviewExtraShrink = 2;

    /// <summary>Excel also prints at a whole percent. Its column widths follow the workbook's normal font.</summary>
    private const double ExcelFitCalibri = 0.9296;

    private const double ExcelFitOtherFonts = 0.95;

    /// <summary>Close to the next whole percent, Excel can print one percent larger than calculated.</summary>
    private const double ExcelFitRounding = 0.006;

    /// <summary>Excel prints a row slightly shorter than its height, also at 100%.</summary>
    private const double ExcelRowScale = 0.9682;

    /// <summary>Excel keeps row heights in whole pixels.</summary>
    private const double ExcelRowStep = 0.75;

    /// <summary>Room for rounding.</summary>
    private const double Tolerance = 0.003;

    /// <summary>
    /// Call after row heights, margins, and the rows to repeat are set.
    /// <paramref name="firstDataRow"/> and <paramref name="lastDataRow"/> are the people of the last table on the sheet.
    /// Returns false when the table header must not repeat on later pages.
    /// </summary>
    internal static bool Apply(IXLWorksheet worksheet, int firstDataRow, int lastDataRow)
    {
        ArgumentNullException.ThrowIfNull(worksheet);

        var lastRow = ExcelListSheetFit.UsedRangeIncludingMerges(worksheet)?.LastRow().RowNumber() ?? 0;
        if (firstDataRow < 1 || lastDataRow < firstDataRow || lastRow <= lastDataRow)
            return true;

        var previewPercent = Percent(worksheet, PreviewFit);

        // Moving the only person would leave an empty table on page 1. The signatory page then has no header.
        if (lastDataRow == firstDataRow)
            return HeightOf(worksheet, 1, lastDataRow, PreviewRow) > PageHeight(worksheet, previewPercent / 100d);

        // LibreOffice does not start a page for the empty rows of a merged signatory. Excel does.
        var lastTextRow = worksheet.LastRowUsed(XLCellsUsedOptions.Contents)?.RowNumber() ?? lastRow;
        var aloneInPreview =
            SignatoryIsAlone(worksheet, lastDataRow, lastTextRow, previewPercent / 100d, PreviewRow)
            && SignatoryIsAlone(worksheet, lastDataRow, lastTextRow, (previewPercent - PreviewExtraShrink) / 100d, PreviewRow);

        var calibri = string.Equals(worksheet.Workbook.Style.Font.FontName, "Calibri", StringComparison.OrdinalIgnoreCase);
        var excelFit = calibri ? ExcelFitCalibri : ExcelFitOtherFonts;
        if (aloneInPreview || AloneInExcel(excelFit) || AloneInExcel(excelFit + ExcelFitRounding))
            worksheet.PageSetup.AddHorizontalPageBreak(lastDataRow - 1);

        return true;

        bool AloneInExcel(double fit) =>
            SignatoryIsAlone(worksheet, lastDataRow, lastRow, Percent(worksheet, fit) / 100d * ExcelRowScale, ExcelRow);
    }

    /// <summary>True when the page that holds <paramref name="lastRow"/> starts below the last person.</summary>
    private static bool SignatoryIsAlone(
        IXLWorksheet worksheet,
        int lastDataRow,
        int lastRow,
        double scale,
        Func<double, double> printedHeight)
    {
        var pageHeight = PageHeight(worksheet, scale);
        var setup = worksheet.PageSetup;
        var repeated = setup.FirstRowToRepeatAtTop > 0
            ? HeightOf(worksheet, setup.FirstRowToRepeatAtTop, setup.LastRowToRepeatAtTop, printedHeight)
            : 0;

        var start = 1;
        var used = 0d;
        for (var row = 1; row <= lastRow; row++)
        {
            var height = HeightOf(worksheet, row, row, printedHeight);
            if (row > start && used + height > pageHeight)
            {
                start = row;
                used = repeated;
            }

            used += height;
        }

        return start > lastDataRow;
    }

    /// <summary>The whole percent a program prints at when the sheet is fitted to one page wide.</summary>
    private static int Percent(IXLWorksheet worksheet, double fit) =>
        Math.Min(100, (int)Math.Floor(ExcelListSheetFit.PageWidthRatio(worksheet, IsLandscape(worksheet)) * fit * 100));

    /// <summary>Printable page height, measured in the row heights of the sheet before it is scaled.</summary>
    private static double PageHeight(IXLWorksheet worksheet, double scale)
    {
        var inches = (IsLandscape(worksheet) ? 210d : 297d) / 25.4d
            - worksheet.PageSetup.Margins.Top
            - worksheet.PageSetup.Margins.Bottom;
        return inches * PointsPerInch / Math.Max(0.1, scale) * (1 - Tolerance);
    }

    private static bool IsLandscape(IXLWorksheet worksheet) =>
        worksheet.PageSetup.PageOrientation == XLPageOrientation.Landscape;

    private static double PreviewRow(double height) => height;

    private static double ExcelRow(double height) => Math.Floor(height / ExcelRowStep) * ExcelRowStep;

    private static double HeightOf(IXLWorksheet worksheet, int firstRow, int lastRow, Func<double, double> printedHeight)
    {
        var total = 0d;
        for (var number = firstRow; number <= lastRow; number++)
        {
            var row = worksheet.Row(number);
            if (!row.IsHidden)
                total += printedHeight(row.Height);
        }

        return total;
    }
}