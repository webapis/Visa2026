using System;
using System.IO;
using System.Linq;
using ClosedXML.Excel;
using DevExpress.Drawing.Printing;
using DevExpress.Spreadsheet;

namespace Visa2026.Module.Services.WordReports;

/// <summary>
/// Custom Resminamalar / preview-slot Excel→PDF page size. No officer control:
/// use the workbook PageSetup when set, otherwise the used range width.
/// </summary>
public static class ExcelPreviewPageLayout
{
    /// <summary>A4 portrait printable width in Excel default character units.</summary>
    public const double PortraitMaxCharacterWidth = 80;

    public const int WideColumnCount = 8;

    public static bool ShouldUseLandscape(
        bool pageSetupIsLandscape,
        int usedColumnCount,
        double usedCharacterWidth)
    {
        if (pageSetupIsLandscape)
            return true;

        if (usedCharacterWidth > PortraitMaxCharacterWidth)
            return true;

        return usedColumnCount >= WideColumnCount && usedCharacterWidth >= 55;
    }

    public static void ApplyToWorksheet(Worksheet worksheet)
    {
        ArgumentNullException.ThrowIfNull(worksheet);

        // Formatting past the last value (a styled column, a tall empty row) is not part of
        // the sanaw. Fitting that area onto the page shrinks the table into the middle.
        var range = worksheet.GetDataRange();
        if (range == null || range.RowCount <= 0 || range.ColumnCount <= 0)
            range = worksheet.GetUsedRange();

        var columns = 0;
        var width = 0d;
        if (range != null)
        {
            worksheet.SetPrintRange(range);
            // Keep the workbook's column widths, row heights, font, and wrap. The officer's
            // Excel file is the layout. Resizing here makes merged title and signatory rows
            // shorter than the file, because AutoFit ignores a merged cell.
            columns = range.ColumnCount;
            for (var column = range.LeftColumnIndex; column <= range.RightColumnIndex; column++)
                width += worksheet.Columns[column].Width;
        }

        var landscape = ShouldUseLandscape(
            worksheet.ActiveView.Orientation == PageOrientation.Landscape,
            columns,
            width);

        worksheet.ActiveView.Orientation = landscape
            ? PageOrientation.Landscape
            : PageOrientation.Portrait;
        worksheet.ActiveView.PaperKind = DXPaperKind.A4;

        var printOptions = worksheet.PrintOptions;
        printOptions.FitToPage = true;
        printOptions.FitToWidth = 1;
        printOptions.FitToHeight = 0;
        printOptions.CenterHorizontally = false;
        printOptions.CenterVertically = false;
    }

    public static byte[] StampFromContent(byte[] content)
    {
        if (content == null || content.Length == 0)
            return content ?? Array.Empty<byte>();

        try
        {
            using var input = new MemoryStream(content, writable: false);
            using var workbook = new XLWorkbook(input);
            var sheet = workbook.Worksheets.FirstOrDefault();
            if (sheet == null)
                return content;

            var used = sheet.RangeUsed();
            var columns = used?.ColumnCount() ?? 0;
            var width = 0d;
            if (used != null)
            {
                for (var column = used.FirstColumn().ColumnNumber(); column <= used.LastColumn().ColumnNumber(); column++)
                    width += sheet.Column(column).Width;
            }

            var landscape = ShouldUseLandscape(
                sheet.PageSetup.PageOrientation == XLPageOrientation.Landscape,
                columns,
                width);
            if (!landscape || sheet.PageSetup.PageOrientation == XLPageOrientation.Landscape)
                return content;

            sheet.PageSetup.PageOrientation = XLPageOrientation.Landscape;
            sheet.PageSetup.PaperSize = XLPaperSize.A4Paper;
            using var output = new MemoryStream();
            workbook.SaveAs(output);
            return output.ToArray();
        }
        catch (Exception)
        {
            return content;
        }
    }

    /// <summary>
    /// LibreOffice (Docker Preview fallback) reads ClosedXML page setup more reliably than
    /// DevExpress Spreadsheet save alone. Same idea as Report Dashboard Excel print layout:
    /// A4, fit width once, unlimited height, used-range print area, narrow side margins.
    /// Column widths and row heights stay as in the workbook.
    /// </summary>
    public static byte[] PersistForLibreOffice(byte[] content)
    {
        if (content == null || content.Length == 0)
            return content ?? Array.Empty<byte>();

        try
        {
            using var input = new MemoryStream(content, writable: false);
            using var workbook = new XLWorkbook(input);
            var sheet = workbook.Worksheets.FirstOrDefault();
            if (sheet == null)
                return content;

            ApplyLibreOfficePrintLayout(sheet);

            using var output = new MemoryStream();
            workbook.SaveAs(output);
            return output.ToArray();
        }
        catch (Exception)
        {
            return content;
        }
    }

    internal static void ApplyLibreOfficePrintLayout(IXLWorksheet sheet)
    {
        ArgumentNullException.ThrowIfNull(sheet);

        var used = sheet.RangeUsed();
        var columns = used?.ColumnCount() ?? 0;
        var width = 0d;
        if (used != null)
        {
            for (var column = used.FirstColumn().ColumnNumber(); column <= used.LastColumn().ColumnNumber(); column++)
                width += sheet.Column(column).Width;

            sheet.PageSetup.PrintAreas.Clear();
            sheet.PageSetup.PrintAreas.Add(used.RangeAddress.ToString());
        }

        var landscape = ShouldUseLandscape(
            sheet.PageSetup.PageOrientation == XLPageOrientation.Landscape,
            columns,
            width);

        sheet.PageSetup.PageOrientation = landscape
            ? XLPageOrientation.Landscape
            : XLPageOrientation.Portrait;
        sheet.PageSetup.PaperSize = XLPaperSize.A4Paper;
        // Explicit 1×0 — LibreOffice often treats bare fitToPage as fit width and height.
        sheet.PageSetup.FitToPages(1, 0);
        sheet.PageSetup.CenterHorizontally = false;
        sheet.PageSetup.CenterVertically = false;
        // Excel Narrow left/right (0.25 in / 0.64 cm); keep top/bottom unless empty.
        sheet.PageSetup.Margins.Left = 0.25;
        sheet.PageSetup.Margins.Right = 0.25;
        if (sheet.PageSetup.Margins.Top <= 0)
            sheet.PageSetup.Margins.Top = 0.75;
        if (sheet.PageSetup.Margins.Bottom <= 0)
            sheet.PageSetup.Margins.Bottom = 0.75;
        sheet.SheetView.View = XLSheetViewOptions.PageBreakPreview;
    }
}
