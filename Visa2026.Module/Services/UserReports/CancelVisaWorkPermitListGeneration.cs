#nullable enable

using System.Text.RegularExpressions;
using ClosedXML.Excel;
using Visa2026.Module.Services.TemplateConvert;

namespace Visa2026.Module.Services.UserReports;

/// <summary>
/// The visa and work-permit cancellation Excel list prints stacked values without
/// <c>1)</c> or <c>2)</c>, and each work permit period as start-end on one line.
/// Other cancel lists keep the numbered blocks.
/// </summary>
internal static class CancelVisaWorkPermitListGeneration
{
    private static readonly Regex OrderPrefix = new(
        @"^\d+\)\s*",
        RegexOptions.CultureInvariant | RegexOptions.Compiled | RegexOptions.Multiline);

    public static void PrepareWorksheet(IXLWorksheet worksheet)
    {
        ArgumentNullException.ThrowIfNull(worksheet);
        if (!LooksLikeList(worksheet))
            return;

        var lastRow = worksheet.LastRowUsed()?.RowNumber() ?? 0;
        var lastColumn = worksheet.LastColumnUsed()?.ColumnNumber() ?? 0;
        for (var row = 1; row <= lastRow; row++)
        {
            if (!IsPersonRow(worksheet, row, lastColumn))
                continue;

            var headerRow = FindHeaderRow(worksheet, row);
            if (headerRow <= 0)
                continue;

            var periodColumn = FindColumn(worksheet, headerRow, lastColumn, IsPeriodHeader);
            if (periodColumn <= 0)
                continue;

            var cell = worksheet.Cell(row, periodColumn);
            var current = cell.GetFormattedString() ?? string.Empty;
            if (current.Contains("CWPB", StringComparison.OrdinalIgnoreCase))
                continue;

            cell.Value = PreserveLoopMarkers(current, "{{.CWPB}}");
        }
    }

    public static void StripOrderPrefixes(IXLWorksheet worksheet)
    {
        ArgumentNullException.ThrowIfNull(worksheet);
        if (!LooksLikeList(worksheet))
            return;

        foreach (var cell in worksheet.CellsUsed())
        {
            var text = cell.GetFormattedString();
            if (string.IsNullOrEmpty(text) || !OrderPrefix.IsMatch(text))
                continue;

            cell.Value = OrderPrefix.Replace(text, string.Empty);
        }
    }

    internal static bool LooksLikeList(IXLWorksheet worksheet)
    {
        var folded = FoldWorksheet(worksheet);
        return folded.Contains("rugsat edilen", StringComparison.Ordinal)
            && folded.Contains("wiza belgisi", StringComparison.Ordinal)
            && (folded.Contains("tassyknama", StringComparison.Ordinal)
                || folded.Contains("as-no", StringComparison.Ordinal)
                || folded.Contains("as no", StringComparison.Ordinal));
    }

    private static bool IsPersonRow(IXLWorksheet worksheet, int row, int lastColumn)
    {
        for (var column = 1; column <= lastColumn; column++)
        {
            var text = worksheet.Cell(row, column).GetFormattedString();
            if (!string.IsNullOrEmpty(text) && text.Contains("{{.", StringComparison.Ordinal))
                return true;
        }

        return false;
    }

    private static int FindHeaderRow(IXLWorksheet worksheet, int personRow)
    {
        for (var row = personRow - 1; row >= 1; row--)
        {
            var folded = FoldRow(worksheet, row);
            if (folded.Contains("familiya", StringComparison.Ordinal)
                || folded.Contains("wiza belgisi", StringComparison.Ordinal))
                return row;
        }

        return 0;
    }

    private static int FindColumn(IXLWorksheet worksheet, int headerRow, int lastColumn, Func<string, bool> match)
    {
        for (var column = 1; column <= lastColumn; column++)
        {
            var folded = TemplateTextNormalizer.NormalizeFolded(worksheet.Cell(headerRow, column).GetFormattedString());
            if (match(folded))
                return column;
        }

        return 0;
    }

    private static bool IsPeriodHeader(string folded) =>
        folded.Contains("rugsat edilen", StringComparison.Ordinal);

    private static string PreserveLoopMarkers(string current, string tokens)
    {
        var prefix = current.Contains("{{#ds.rows}}", StringComparison.Ordinal) ? "{{#ds.rows}}" : string.Empty;
        var suffix = current.Contains("{{/ds.rows}}", StringComparison.Ordinal) ? "{{/ds.rows}}" : string.Empty;
        return prefix + tokens + suffix;
    }

    private static string FoldWorksheet(IXLWorksheet worksheet)
    {
        var last = worksheet.LastRowUsed()?.RowNumber() ?? 0;
        var parts = new List<string>();
        for (var row = 1; row <= last; row++)
            parts.Add(FoldRow(worksheet, row));
        return string.Join(' ', parts);
    }

    private static string FoldRow(IXLWorksheet worksheet, int row)
    {
        var last = worksheet.LastColumnUsed()?.ColumnNumber() ?? 1;
        var parts = new List<string>();
        for (var column = 1; column <= last; column++)
        {
            var text = worksheet.Cell(row, column).GetFormattedString()?.Trim();
            if (!string.IsNullOrWhiteSpace(text))
                parts.Add(text);
        }

        return TemplateTextNormalizer.NormalizeFolded(string.Join(' ', parts));
    }
}