using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Xml.Linq;
using ClosedXML.Excel;
using DevExpress.Drawing.Printing;
using DevExpress.Spreadsheet;
using Visa2026.Module.Services.ExcelReports;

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
        range = ExpandPrintRangeToMergedCells(worksheet, range);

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

    private static CellRange? ExpandPrintRangeToMergedCells(Worksheet worksheet, CellRange? range)
    {
        if (range == null)
            return null;

        var top = range.TopRowIndex;
        var bottom = range.BottomRowIndex;
        var left = range.LeftColumnIndex;
        var right = range.RightColumnIndex;
        foreach (var merged in range.GetMergedRanges())
        {
            top = Math.Min(top, merged.TopRowIndex);
            bottom = Math.Max(bottom, merged.BottomRowIndex);
            left = Math.Min(left, merged.LeftColumnIndex);
            right = Math.Max(right, merged.RightColumnIndex);
        }

        return worksheet.Range.FromLTRB(left, top, right, bottom);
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

            var used = ExcelListSheetFit.UsedRangeIncludingMerges(sheet);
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
    /// Linux DevExpress save writes the default height onto rows that Excel left automatic.
    /// LibreOffice then keeps that short height and clips wrapped text. Put those rows back
    /// to automatic height, matching the workbook that was generated.
    /// </summary>
    public static byte[] RestoreAutomaticRowHeights(byte[] original, byte[] prepared)
    {
        if (original == null || original.Length == 0 || prepared == null || prepared.Length == 0)
            return prepared ?? Array.Empty<byte>();

        try
        {
            var automatic = ReadRowsWithoutStoredHeight(original);
            if (automatic.Count == 0)
                return prepared;

            using var input = new MemoryStream(prepared, writable: false);
            using var copy = new MemoryStream();
            input.CopyTo(copy);
            copy.Position = 0;

            using (var zip = new ZipArchive(copy, ZipArchiveMode.Update, leaveOpen: true))
            {
                var sheetPath = FirstWorksheetPath(zip);
                var entry = sheetPath == null ? null : zip.GetEntry(sheetPath);
                if (entry == null)
                    return prepared;

                XDocument document;
                using (var stream = entry.Open())
                    document = XDocument.Load(stream);

                var changed = false;
                foreach (var row in document.Descendants().Where(node => node.Name.LocalName == "row"))
                {
                    var numberText = (string?)row.Attribute("r");
                    if (!int.TryParse(numberText, out var number) || !automatic.Contains(number))
                        continue;

                    var height = row.Attribute("ht");
                    var custom = row.Attribute("customHeight");
                    if (height == null && custom == null)
                        continue;

                    height?.Remove();
                    custom?.Remove();
                    changed = true;
                }

                if (!changed)
                    return prepared;

                var fullName = entry.FullName;
                entry.Delete();
                var replacement = zip.CreateEntry(fullName);
                using var output = replacement.Open();
                document.Save(output);
            }

            return copy.ToArray();
        }
        catch (Exception)
        {
            return prepared;
        }
    }

    private static HashSet<int> ReadRowsWithoutStoredHeight(byte[] xlsx)
    {
        var rows = new HashSet<int>();
        using var zip = new ZipArchive(new MemoryStream(xlsx, writable: false), ZipArchiveMode.Read);
        var sheetPath = FirstWorksheetPath(zip);
        var entry = sheetPath == null ? null : zip.GetEntry(sheetPath);
        if (entry == null)
            return rows;

        using var stream = entry.Open();
        var document = XDocument.Load(stream);
        foreach (var row in document.Descendants().Where(node => node.Name.LocalName == "row"))
        {
            if (row.Attribute("ht") != null)
                continue;
            if (int.TryParse((string?)row.Attribute("r"), out var number))
                rows.Add(number);
        }

        return rows;
    }

    private static string? FirstWorksheetPath(ZipArchive zip)
    {
        var workbook = zip.GetEntry("xl/workbook.xml");
        var rels = zip.GetEntry("xl/_rels/workbook.xml.rels");
        if (workbook == null || rels == null)
            return zip.GetEntry("xl/worksheets/sheet1.xml") == null ? null : "xl/worksheets/sheet1.xml";

        XDocument workbookXml;
        using (var stream = workbook.Open())
            workbookXml = XDocument.Load(stream);

        var sheet = workbookXml.Descendants().FirstOrDefault(node => node.Name.LocalName == "sheet");
        var relationId = sheet?.Attributes().FirstOrDefault(attribute => attribute.Name.LocalName == "id")?.Value;
        if (string.IsNullOrWhiteSpace(relationId))
            return null;

        XDocument relsXml;
        using (var stream = rels.Open())
            relsXml = XDocument.Load(stream);

        var target = relsXml.Descendants()
            .FirstOrDefault(node => node.Name.LocalName == "Relationship" && (string?)node.Attribute("Id") == relationId)
            ?.Attribute("Target")?.Value;
        if (string.IsNullOrWhiteSpace(target))
            return null;

        target = target.Replace('\\', '/').TrimStart('/');
        return target.StartsWith("xl/", StringComparison.OrdinalIgnoreCase) ? target : "xl/" + target;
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
            return ExcelPrintTitles.MakeAbsolute(output.ToArray());
        }
        catch (Exception)
        {
            return content;
        }
    }

    internal static void ApplyLibreOfficePrintLayout(IXLWorksheet sheet)
    {
        ArgumentNullException.ThrowIfNull(sheet);

        var used = ExcelListSheetFit.UsedRangeIncludingMerges(sheet);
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
