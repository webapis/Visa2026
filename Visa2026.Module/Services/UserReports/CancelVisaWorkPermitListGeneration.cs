#nullable enable

using System.Text.RegularExpressions;
using ClosedXML.Excel;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using Visa2026.Module.Services.TemplateConvert;

namespace Visa2026.Module.Services.UserReports;

/// <summary>
/// The visa and work-permit cancellation list prints stacked values without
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

    public static void StripOrderPrefixes(IXLWorksheet worksheet, bool alreadyKnownList = false)
    {
        ArgumentNullException.ThrowIfNull(worksheet);
        if (!alreadyKnownList && !LooksLikeList(worksheet))
            return;

        foreach (var cell in worksheet.CellsUsed())
        {
            var text = cell.GetFormattedString();
            if (string.IsNullOrEmpty(text) || !OrderPrefix.IsMatch(text))
                continue;

            cell.Value = Unnumber(text);
        }
    }

    public static byte[] RewriteDocx(byte[] content)
    {
        ArgumentNullException.ThrowIfNull(content);
        if (content.Length == 0)
            return content;

        try
        {
            using var buffer = new MemoryStream();
            buffer.Write(content, 0, content.Length);
            buffer.Position = 0;

            var changed = false;
            using (var document = WordprocessingDocument.Open(buffer, true))
            {
                var body = document.MainDocumentPart?.Document?.Body;
                if (body == null || !LooksLikeListText(body.InnerText))
                    return content;

                foreach (var table in body.Elements<Table>())
                    changed |= RewriteWordTable(table);

                if (changed)
                    document.MainDocumentPart!.Document.Save();
            }

            return changed ? buffer.ToArray() : content;
        }
        catch (Exception ex) when (ex is InvalidDataException or OpenXmlPackageException or IOException)
        {
            return content;
        }
    }

    public static byte[] StripDocx(byte[] content)
    {
        ArgumentNullException.ThrowIfNull(content);
        if (content.Length == 0)
            return content;

        try
        {
            using var buffer = new MemoryStream();
            buffer.Write(content, 0, content.Length);
            buffer.Position = 0;

            var changed = false;
            using (var document = WordprocessingDocument.Open(buffer, true))
            {
                var body = document.MainDocumentPart?.Document?.Body;
                if (body == null || !LooksLikeListText(body.InnerText))
                    return content;

                foreach (var text in body.Descendants<Text>())
                {
                    if (string.IsNullOrEmpty(text.Text) || !OrderPrefix.IsMatch(text.Text))
                        continue;

                    text.Text = Unnumber(text.Text);
                    changed = true;
                }

                if (changed)
                    document.MainDocumentPart!.Document.Save();
            }

            return changed ? buffer.ToArray() : content;
        }
        catch (Exception ex) when (ex is InvalidDataException or OpenXmlPackageException or IOException)
        {
            return content;
        }
    }

    public static bool LooksLikeDocx(byte[]? content)
    {
        if (content == null || content.Length == 0)
            return false;

        try
        {
            using var stream = new MemoryStream(content, writable: false);
            using var document = WordprocessingDocument.Open(stream, false);
            return LooksLikeListText(document.MainDocumentPart?.Document?.Body?.InnerText);
        }
        catch (Exception ex) when (ex is InvalidDataException or OpenXmlPackageException or IOException)
        {
            return false;
        }
    }

    internal static bool LooksLikeList(IXLWorksheet worksheet) =>
        LooksLikeListText(FoldWorksheet(worksheet));

    internal static bool LooksLikeListText(string? text)
    {
        var folded = TemplateTextNormalizer.NormalizeFolded(text);
        return folded.Contains("rugsat edilen", StringComparison.Ordinal)
            && folded.Contains("wiza belgisi", StringComparison.Ordinal)
            && (folded.Contains("tassyknama", StringComparison.Ordinal)
                || folded.Contains("as-no", StringComparison.Ordinal)
                || folded.Contains("as no", StringComparison.Ordinal));
    }

    internal static void UnnumberRow(IDictionary<string, object> row)
    {
        ArgumentNullException.ThrowIfNull(row);
        foreach (var key in row.Keys.ToList())
        {
            if (row[key] is string text && OrderPrefix.IsMatch(text))
                row[key] = Unnumber(text);
        }
    }

    internal static string Unnumber(string? text) =>
        string.IsNullOrEmpty(text) ? string.Empty : OrderPrefix.Replace(text, string.Empty);

    private static bool RewriteWordTable(Table table)
    {
        var changed = false;
        TableRow? header = null;
        foreach (var row in table.Elements<TableRow>())
        {
            var folded = TemplateTextNormalizer.NormalizeFolded(RowText(row));
            if (header == null && LooksLikeHeader(folded))
            {
                header = row;
                continue;
            }

            if (header == null || !RowText(row).Contains("{{.", StringComparison.Ordinal))
                continue;

            var cell = FindWordCell(row, header, IsPeriodHeader);
            if (cell == null)
                continue;

            var current = CellText(cell);
            if (current.Contains("CWPB", StringComparison.OrdinalIgnoreCase))
                continue;

            SetCellText(cell, PreserveLoopMarkers(current, "{{.CWPB}}"));
            changed = true;
        }

        return changed;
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

    private static bool LooksLikeHeader(string folded) =>
        folded.Contains("familiya", StringComparison.Ordinal)
        || folded.Contains("wiza belgisi", StringComparison.Ordinal);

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

    private static TableCell? FindWordCell(TableRow row, TableRow header, Func<string, bool> headerMatch)
    {
        var headers = header.Elements<TableCell>().ToList();
        var cells = row.Elements<TableCell>().ToList();
        var count = Math.Min(headers.Count, cells.Count);
        for (var i = 0; i < count; i++)
        {
            if (headerMatch(TemplateTextNormalizer.NormalizeFolded(CellText(headers[i]))))
                return cells[i];
        }

        return null;
    }

    private static string RowText(TableRow row) =>
        string.Join(' ', row.Elements<TableCell>().Select(CellText));

    private static string CellText(TableCell cell) =>
        string.Concat(cell.Descendants<Paragraph>().Select(WordTemplateAddressing.GetParagraphText));

    private static void SetCellText(TableCell cell, string value)
    {
        var paragraph = cell.Elements<Paragraph>().FirstOrDefault();
        if (paragraph == null)
        {
            paragraph = new Paragraph();
            cell.AppendChild(paragraph);
        }

        var texts = paragraph.Descendants<Text>().ToList();
        if (texts.Count == 0)
            paragraph.AppendChild(new Run(new Text(value)));
        else
        {
            texts[0].Text = value;
            texts[0].Space = DocumentFormat.OpenXml.SpaceProcessingModeValues.Preserve;
            for (var i = 1; i < texts.Count; i++)
                texts[i].Remove();
        }

        foreach (var extra in cell.Elements<Paragraph>().Skip(1).ToList())
            extra.Remove();
    }
}