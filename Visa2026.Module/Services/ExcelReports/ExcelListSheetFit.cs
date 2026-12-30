using System;
using System.Collections.Generic;
using ClosedXML.Excel;
using ClosedXML.Graphics;

namespace Visa2026.Module.Services.ExcelReports;

/// <summary>
/// After a list is filled, widen each column so a date, a passport number, and each other
/// short line fits, and grow each row so wrapped text is not clipped. A long line wraps
/// at a word boundary instead of stretching the column across the page.
/// </summary>
internal static class ExcelListSheetFit
{
    /// <summary>Lines longer than this wrap. Excel column width, in default-digit widths.</summary>
    internal const double MaxUnwrappedLineWidth = 36;

    /// <summary>Gelmeginiň maksady on the letter Gurluşyk list, same width as 2196-gurlusyk.xls.</summary>
    internal const double GurlusykLetterPurposeWidth = 59.86;

    /// <summary>Gelmeginiň maksady on the Elektron Gurluşyk list, same width as 2196-ELEKTRON.xlsx.</summary>
    internal const double GurlusykElektronPurposeWidth = 68.6;

    private const double Dpi = 96;

    /// <summary>ClosedXML adds this to every column width when it saves the workbook.</summary>
    private const double SavedColumnPadding = 0.710625;

    /// <summary>
    /// Table text and the rows above the table print at 11 pt. Cells already at the
    /// 18 pt footer size stay 18 pt. Bold and alignment stay as they are.
    /// </summary>
    internal static void ApplyListFontSizes(IXLWorksheet worksheet)
    {
        ArgumentNullException.ThrowIfNull(worksheet);
        var used = worksheet.RangeUsed();
        if (used == null)
            return;

        foreach (var cell in used.Cells())
        {
            cell.Style.Font.FontName = "Times New Roman";
            if (cell.Style.Font.FontSize >= 17.5)
            {
                cell.Style.Font.FontSize = 18;
                continue;
            }

            cell.Style.Font.FontSize = 11;
        }
    }

    /// <summary>
    /// Repeat only the table-header rows (column names, and a number row when the table
    /// has one) at the top of the second page and every later page. The letter heading
    /// and the list title stay on the first page.
    /// </summary>
    internal static void RepeatHeaderRows(IXLWorksheet worksheet, int firstDataRow)
    {
        ArgumentNullException.ThrowIfNull(worksheet);
        var lastHeaderRow = firstDataRow - 1;
        while (lastHeaderRow >= 1 && RowIsBlank(worksheet, lastHeaderRow))
            lastHeaderRow--;

        if (lastHeaderRow < 1 || !IsRepeatingTableHeaderRow(worksheet, lastHeaderRow))
        {
            ClearRowsToRepeatAtTop(worksheet);
            return;
        }

        var firstHeaderRow = lastHeaderRow;
        while (firstHeaderRow > 1 && IsRepeatingTableHeaderRow(worksheet, firstHeaderRow - 1))
            firstHeaderRow--;

        worksheet.PageSetup.SetRowsToRepeatAtTop(firstHeaderRow, lastHeaderRow);
    }

    internal static bool IsRepeatingTableHeaderRow(IXLWorksheet worksheet, int row)
    {
        ArgumentNullException.ThrowIfNull(worksheet);
        if (row < 1)
            return false;

        var values = FilledCellTexts(worksheet, row);
        if (values.Count < 3)
            return false;

        return IsColumnNumberRow(values) || IsColumnNameHeaderRow(values);
    }

    private static bool IsColumnNameHeaderRow(IReadOnlyList<string> values)
    {
        if (LooksLikeColumnHeaderLabel(values[0]))
            return true;

        foreach (var value in values)
        {
            if (value.Contains("Familiýasy", StringComparison.OrdinalIgnoreCase)
                || value.Contains("Familiyasy", StringComparison.OrdinalIgnoreCase)
                || value.Contains("Doglan", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return values.Count >= 5 && values.All(static value => !LooksLikePersonDataCell(value));
    }

    private static bool IsColumnNumberRow(IReadOnlyList<string> values)
    {
        if (values.Count < 3)
            return false;

        var numbers = new List<int>(values.Count);
        foreach (var value in values)
        {
            if (!int.TryParse(value, out var number) || number < 1 || number > 40)
                return false;
            numbers.Add(number);
        }

        return numbers.Distinct().Count() == numbers.Count;
    }

    private static bool LooksLikeColumnHeaderLabel(string value)
    {
        var trimmed = value.Trim();
        return trimmed is "№" or "No" or "T/N" or "T/n" or "S.No" or "S.№"
            || trimmed.StartsWith("№", StringComparison.Ordinal);
    }

    private static bool LooksLikePersonDataCell(string value) =>
        value.Contains("{{", StringComparison.Ordinal)
        || value.Any(char.IsDigit) && value.Length >= 8;

    private static bool RowIsBlank(IXLWorksheet worksheet, int row) =>
        FilledCellTexts(worksheet, row).Count == 0;

    private static List<string> FilledCellTexts(IXLWorksheet worksheet, int row)
    {
        var lastColumn = worksheet.LastColumnUsed()?.ColumnNumber() ?? 0;
        var values = new List<string>();
        for (var column = 1; column <= lastColumn; column++)
        {
            var text = worksheet.Cell(row, column).GetFormattedString()?.Trim();
            if (!string.IsNullOrWhiteSpace(text))
                values.Add(text);
        }

        return values;
    }

    /// <summary>
    /// ClosedXML <see cref="IXLWorksheet.RangeUsed"/> stops at the first row of a merge.
    /// A signatory merged across two rows must stay inside the print area, or Preview
    /// clips the second line while Excel still shows the full cell.
    /// </summary>
    internal static IXLRange? UsedRangeIncludingMerges(IXLWorksheet worksheet)
    {
        ArgumentNullException.ThrowIfNull(worksheet);
        var used = worksheet.RangeUsed();
        if (used == null)
            return null;

        var firstRow = used.FirstRow().RowNumber();
        var lastRow = used.LastRow().RowNumber();
        var firstColumn = used.FirstColumn().ColumnNumber();
        var lastColumn = used.LastColumn().ColumnNumber();

        foreach (var merged in worksheet.MergedRanges)
        {
            var mergeFirstRow = merged.FirstRow().RowNumber();
            var mergeLastRow = merged.LastRow().RowNumber();
            var mergeFirstColumn = merged.FirstColumn().ColumnNumber();
            var mergeLastColumn = merged.LastColumn().ColumnNumber();
            var intersects = mergeLastRow >= firstRow
                && mergeFirstRow <= lastRow
                && mergeLastColumn >= firstColumn
                && mergeFirstColumn <= lastColumn;
            if (!intersects)
                continue;

            firstRow = Math.Min(firstRow, mergeFirstRow);
            lastRow = Math.Max(lastRow, mergeLastRow);
            firstColumn = Math.Min(firstColumn, mergeFirstColumn);
            lastColumn = Math.Max(lastColumn, mergeLastColumn);
        }

        return worksheet.Range(firstRow, firstColumn, lastRow, lastColumn);
    }

    /// <summary>
    /// The Gurluşyk lists keep Gelmeginiň maksady as wide as the source file.
    /// The longest-word fit would otherwise shrink that long text into a tall row.
    /// </summary>
    private static void WidenGurlusykPurposeColumn(IXLWorksheet worksheet)
    {
        var lastColumn = worksheet.LastColumnUsed()?.ColumnNumber() ?? 0;
        var lastRow = worksheet.LastRowUsed()?.RowNumber() ?? 0;
        var purposeColumn = 0;
        var letter = false;
        for (var row = 1; row <= Math.Min(lastRow, 20); row++)
        {
            for (var column = 1; column <= lastColumn; column++)
            {
                var text = CollapseHeader(worksheet.Cell(row, column).GetString());
                if (purposeColumn == 0 && text.Contains("Gelmeginiň maksady", StringComparison.OrdinalIgnoreCase))
                    purposeColumn = column;
                if (text.Contains("Çagyrýan Tarap", StringComparison.OrdinalIgnoreCase))
                    letter = true;
            }
        }

        if (purposeColumn == 0)
            return;

        var width = letter ? GurlusykLetterPurposeWidth : GurlusykElektronPurposeWidth;
        if (worksheet.Column(purposeColumn).Width < width)
            worksheet.Column(purposeColumn).Width = width;
    }

    /// <summary>A header split across lines, or with a Windows line break, is one phrase.</summary>
    private static string CollapseHeader(string text) =>
        string.Join(" ", text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    private static void ClearRowsToRepeatAtTop(IXLWorksheet worksheet)
    {
        var defined = worksheet.Workbook.DefinedNames
            .Where(static name => name.Name.Contains("Print_Titles", StringComparison.OrdinalIgnoreCase))
            .ToList();
        foreach (var name in defined)
            worksheet.Workbook.DefinedNames.Delete(name.Name);
    }

    public static void Apply(IXLWorksheet worksheet)
    {
        ArgumentNullException.ThrowIfNull(worksheet);
        var used = worksheet.RangeUsed();
        if (used == null)
            return;

        var engine = DefaultGraphicEngine.Instance.Value;
        var mdw = Math.Max(1, (int)Math.Round(engine.GetMaxDigitWidth(worksheet.Workbook.Style.Font, Dpi)));
        var lastColumn = used.LastColumn().ColumnNumber();
        var lastRow = used.LastRow().RowNumber();

        for (var column = 1; column <= lastColumn; column++)
            WidenColumn(worksheet, column, lastRow, engine, mdw);

        for (var row = 1; row <= lastRow; row++)
            GrowRow(worksheet, row, lastColumn, engine, mdw);
    }

    /// <summary>
    /// Keep each column at the width of its longest word, wrap the rest, and increase
    /// the row height so every wrapped line stays visible. Narrower columns keep print
    /// closer to the 11 pt print size.
    /// </summary>
    internal static void ApplyPrintFit(IXLWorksheet worksheet, CancelVisaListColumns? cancelVisaColumns = null)
    {
        ArgumentNullException.ThrowIfNull(worksheet);
        var used = worksheet.RangeUsed();
        if (used == null)
            return;

        var engine = DefaultGraphicEngine.Instance.Value;
        var mdw = Math.Max(1, (int)Math.Round(engine.GetMaxDigitWidth(worksheet.Workbook.Style.Font, Dpi)));
        var lastColumn = used.LastColumn().ColumnNumber();
        var lastRow = used.LastRow().RowNumber();

        var contentPx = 0d;
        for (var column = 1; column <= lastColumn; column++)
        {
            var currentPx = NoCToPixels(worksheet.Column(column).Width, mdw);
            contentPx += currentPx;
            var minPx = MinimumWordPx(worksheet, column, lastRow, engine, mdw, currentPx);
            worksheet.Column(column).Width = PixelToNoC((int)Math.Max(1, Math.Round(minPx)), mdw);
            EnsureLongestWordFits(worksheet, column, lastRow, engine, mdw);
        }

        if (cancelVisaColumns is { } columns)
            columns.ApplyWidths(worksheet);
        else
            WidenGurlusykPurposeColumn(worksheet);

        var smallestPx = ColumnPixels(worksheet, lastColumn, mdw);
        var portraitTarget = PrintablePixels(landscape: false);
        var landscape = worksheet.PageSetup.PageOrientation == XLPageOrientation.Landscape
            || contentPx > portraitTarget
            || smallestPx > portraitTarget;

        // Columns stay at the longest word. Extra height shows the lines that wrap
        // inside that narrower width.
        for (var row = 1; row <= lastRow; row++)
            FitRowHeight(worksheet, row, lastColumn, engine, mdw);

        var usedAfter = UsedRangeIncludingMerges(worksheet) ?? used;
        worksheet.PageSetup.PrintAreas.Clear();
        worksheet.PageSetup.PrintAreas.Add(usedAfter.RangeAddress.ToString());
        worksheet.PageSetup.PageOrientation = landscape
            ? XLPageOrientation.Landscape
            : XLPageOrientation.Portrait;
        worksheet.PageSetup.PaperSize = XLPaperSize.A4Paper;
        worksheet.PageSetup.FitToPages(1, 0);
        worksheet.PageSetup.Margins.Left = 0.25;
        worksheet.PageSetup.Margins.Right = 0.25;
        // A 1 inch top or bottom margin pushes a row that would fit onto the next page.
        worksheet.PageSetup.Margins.Top = 0.25;
        worksheet.PageSetup.Margins.Bottom = 0.25;
        CapPageHeaderMargins(worksheet);
    }

    /// <summary>
    /// Page-header text (the company label many templates carry) starts at its own margin.
    /// Left at 0.5 inch it would start below the top of the table.
    /// </summary>
    internal static void CapPageHeaderMargins(IXLWorksheet worksheet)
    {
        ArgumentNullException.ThrowIfNull(worksheet);
        var margins = worksheet.PageSetup.Margins;
        margins.Header = Math.Min(margins.Header, 0.25);
        margins.Footer = Math.Min(margins.Footer, 0.25);
    }

    /// <summary>A4 printable width divided by the width of the used columns, with the padding Excel adds to each column.</summary>
    internal static double PageWidthRatio(IXLWorksheet worksheet, bool landscape)
    {
        ArgumentNullException.ThrowIfNull(worksheet);
        var used = UsedRangeIncludingMerges(worksheet);
        if (used == null)
            return 1;

        var engine = DefaultGraphicEngine.Instance.Value;
        var mdw = Math.Max(1, (int)Math.Round(engine.GetMaxDigitWidth(worksheet.Workbook.Style.Font, Dpi)));
        var columnsPx = 0d;
        for (var column = 1; column <= used.LastColumn().ColumnNumber(); column++)
            columnsPx += NoCToPixels(worksheet.Column(column).Width + SavedColumnPadding, mdw);

        var pagePx = ((landscape ? 297d : 210d) / 25.4d - 0.5d) * Dpi;
        return columnsPx <= 0 ? 1 : pagePx / columnsPx;
    }

    private static void EnsureLongestWordFits(
        IXLWorksheet worksheet,
        int columnNumber,
        int lastRow,
        IXLGraphicEngine engine,
        int mdw)
    {
        for (var step = 0; step < 8; step++)
        {
            var columnPx = NoCToPixels(worksheet.Column(columnNumber).Width, mdw);
            var available = Math.Max(mdw, columnPx - mdw - 4);
            var fits = true;
            for (var row = 1; row <= lastRow && fits; row++)
            {
                var cell = worksheet.Cell(row, columnNumber);
                if (!CountsTowardColumnWidth(cell))
                    continue;

                foreach (var line in SplitLines(cell.GetString()))
                {
                    foreach (var word in SplitWords(line))
                    {
                        var bare = word.Trim();
                        if (bare.Length == 0)
                            continue;
                        if (engine.GetTextWidth(bare, cell.Style.Font, Dpi) > available)
                        {
                            fits = false;
                            break;
                        }
                    }

                    if (!fits)
                        break;
                }
            }

            if (fits)
                return;

            worksheet.Column(columnNumber).Width = PixelToNoC((int)columnPx + mdw, mdw);
        }
    }

    private static void FitRowHeight(
        IXLWorksheet worksheet,
        int rowNumber,
        int lastColumn,
        IXLGraphicEngine engine,
        int mdw)
    {
        var neededPt = 0d;
        for (var column = 1; column <= lastColumn; column++)
        {
            var cell = worksheet.Cell(rowNumber, column);
            if (!IsMergeMaster(cell))
                continue;

            var text = cell.GetString();
            if (string.IsNullOrEmpty(text))
                continue;

            cell.Style.Alignment.WrapText = true;
            var availablePx = AvailableTextPx(worksheet, cell, mdw);
            var lines = CountWrappedLines(engine, cell.Style.Font, text, availablePx);
            var linePx = engine.GetTextHeight(cell.Style.Font, Dpi);
            // Extra height keeps the last wrapped line visible after the column is narrowed.
            var heightPt = (lines * linePx + lines) * 72.0 / Dpi + 6;
            if (heightPt > neededPt)
                neededPt = heightPt;
        }

        if (neededPt <= 0)
            return;

        worksheet.Row(rowNumber).Height = neededPt;
    }

    /// <summary>A4 printable width in pixels, inside the 0.25 inch side margins.</summary>
    internal static double PrintablePixels(bool landscape)
    {
        var mm = landscape ? 297d : 210d;
        var inches = mm / 25.4d - 0.25d - 0.25d;
        // Leave a few pixels so fit-to-width stays at 100% after column-width rounding.
        return inches * Dpi - 8d;
    }

    internal static double ColumnPixels(IXLWorksheet worksheet, int lastColumn, int mdw)
    {
        var total = 0d;
        for (var column = 1; column <= lastColumn; column++)
            total += NoCToPixels(worksheet.Column(column).Width, mdw);
        return total;
    }

    private static double MinimumWordPx(
        IXLWorksheet worksheet,
        int columnNumber,
        int lastRow,
        IXLGraphicEngine engine,
        int mdw,
        double currentPx)
    {
        var longest = 0d;
        for (var row = 1; row <= lastRow; row++)
        {
            var cell = worksheet.Cell(row, columnNumber);
            if (!CountsTowardColumnWidth(cell))
                continue;

            var font = cell.Style.Font;
            foreach (var line in SplitLines(cell.GetString()))
            {
                foreach (var word in SplitWords(line))
                {
                    var bare = word.Trim();
                    if (bare.Length == 0)
                        continue;
                    longest = Math.Max(longest, engine.GetTextWidth(bare, font, Dpi));
                }
            }
        }

        if (longest <= 0)
            return Math.Min(currentPx, mdw * 3);

        // Smallest width that keeps the longest word on one line, including the padding
        // Excel leaves inside the cell.
        var needed = Math.Ceiling(longest) + mdw + 6;
        return Math.Max(needed, mdw * 3);
    }

    private static void WidenColumn(
        IXLWorksheet worksheet,
        int columnNumber,
        int lastRow,
        IXLGraphicEngine engine,
        int mdw)
    {
        var neededPx = 0;
        for (var row = 1; row <= lastRow; row++)
        {
            var cell = worksheet.Cell(row, columnNumber);
            if (!CountsTowardColumnWidth(cell))
                continue;

            var font = cell.Style.Font;
            foreach (var line in SplitLines(cell.GetString()))
            {
                if (line.Length == 0)
                    continue;

                var linePx = engine.GetTextWidth(line, font, Dpi);
                var capPx = NoCToPixels(MaxUnwrappedLineWidth, mdw);
                var usePx = linePx <= capPx ? linePx : LongestWordWidth(engine, font, line);
                var cellPx = PaddedWidthPx(usePx, mdw);
                if (cellPx > neededPx)
                    neededPx = cellPx;
            }
        }

        if (neededPx <= 0)
            return;

        var column = worksheet.Column(columnNumber);
        var neededWidth = PixelToNoC(neededPx, mdw);
        if (neededWidth > column.Width)
            column.Width = neededWidth;
    }

    private static void GrowRow(
        IXLWorksheet worksheet,
        int rowNumber,
        int lastColumn,
        IXLGraphicEngine engine,
        int mdw)
    {
        var neededPt = 0d;
        for (var column = 1; column <= lastColumn; column++)
        {
            var cell = worksheet.Cell(rowNumber, column);
            if (!IsMergeMaster(cell))
                continue;

            var text = cell.GetString();
            if (string.IsNullOrEmpty(text))
                continue;

            cell.Style.Alignment.WrapText = true;
            var availablePx = AvailableTextPx(worksheet, cell, mdw);
            var lines = CountWrappedLines(engine, cell.Style.Font, text, availablePx);
            var linePx = engine.GetTextHeight(cell.Style.Font, Dpi);
            var heightPt = (lines * linePx + lines) * 72.0 / Dpi + 4;
            if (heightPt > neededPt)
                neededPt = heightPt;
        }

        if (neededPt <= 0)
            return;

        var row = worksheet.Row(rowNumber);
        if (neededPt > row.Height)
            row.Height = neededPt;
    }

    private static bool CountsTowardColumnWidth(IXLCell cell)
    {
        if (!cell.IsMerged())
            return true;

        var range = cell.MergedRange();
        return range != null
            && range.ColumnCount() == 1
            && cell.Address.RowNumber == range.FirstRow().RowNumber()
            && cell.Address.ColumnNumber == range.FirstColumn().ColumnNumber();
    }

    private static bool IsMergeMaster(IXLCell cell)
    {
        if (!cell.IsMerged())
            return true;

        var range = cell.MergedRange();
        return range != null
            && cell.Address.RowNumber == range.FirstRow().RowNumber()
            && cell.Address.ColumnNumber == range.FirstColumn().ColumnNumber();
    }

    private static double AvailableTextPx(IXLWorksheet worksheet, IXLCell cell, int mdw)
    {
        var range = cell.IsMerged() ? cell.MergedRange() : null;
        var first = range?.FirstColumn().ColumnNumber() ?? cell.Address.ColumnNumber;
        var last = range?.LastColumn().ColumnNumber() ?? cell.Address.ColumnNumber;
        var widthPx = 0d;
        for (var column = first; column <= last; column++)
            widthPx += NoCToPixels(worksheet.Column(column).Width, mdw);

        return Math.Max(mdw, widthPx - mdw - 4);
    }

    private static int CountWrappedLines(IXLGraphicEngine engine, IXLFontBase font, string text, double availablePx)
    {
        var count = 0;
        foreach (var line in SplitLines(text))
        {
            if (line.Length == 0)
            {
                count++;
                continue;
            }

            var used = 0d;
            var lineCount = 1;
            foreach (var word in SplitWords(line))
            {
                var wordPx = engine.GetTextWidth(word, font, Dpi);
                if (used > 0 && used + wordPx > availablePx)
                {
                    lineCount++;
                    used = engine.GetTextWidth(word.TrimStart(' '), font, Dpi);
                }
                else
                    used += wordPx;
            }

            count += lineCount;
        }

        return Math.Max(count, 1);
    }

    private static double LongestWordWidth(IXLGraphicEngine engine, IXLFontBase font, string line)
    {
        var longest = 0d;
        foreach (var word in SplitWords(line))
        {
            var bare = word.Trim();
            if (bare.Length == 0)
                continue;
            longest = Math.Max(longest, engine.GetTextWidth(bare, font, Dpi));
        }

        return longest;
    }

    /// <summary>Excel column width to pixels. Width is in units of the normal font's widest digit.</summary>
    private static double NoCToPixels(double width, int mdw) =>
        Math.Truncate(((256d * width + Math.Truncate(128d / mdw)) / 256d) * mdw);

    private static double PixelToNoC(int px, int mdw)
    {
        var width = (px / (double)mdw * 256d - Math.Truncate(128d / mdw)) / 256d;
        return Math.Round(Math.Max(0, width), 2);
    }

    private static int PaddedWidthPx(double textPx, int mdw)
    {
        var oneSide = Math.Ceiling(textPx * 0.03 + mdw / 4.0);
        // Extra pixels cover the round trip through Excel's column-width unit, so the last digit stays on the line.
        return (int)Math.Ceiling(textPx + 2 * oneSide + 1) + 8;
    }

    private static IEnumerable<string> SplitLines(string text)
    {
        return text.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n').Split('\n');
    }

    private static IEnumerable<string> SplitWords(string line)
    {
        var parts = line.Split(' ');
        for (var i = 0; i < parts.Length; i++)
        {
            if (parts[i].Length == 0)
            {
                yield return " ";
                continue;
            }

            yield return i == 0 ? parts[i] : " " + parts[i];
        }
    }
}
