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

    private const double Dpi = 96;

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
