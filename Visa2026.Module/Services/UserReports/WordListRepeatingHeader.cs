using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;

namespace Visa2026.Module.Services.UserReports;

/// <summary>
/// Word lists keep the letter heading and the list title on the first page.
/// Later pages repeat only the table-header rows (column names, and a number row
/// when the table has one). Data rows never carry Repeat Header Rows.
/// </summary>
internal static class WordListRepeatingHeader
{
    public static byte[] Apply(byte[] content)
    {
        if (content == null || content.Length == 0)
            return content ?? Array.Empty<byte>();

        try
        {
            using var buffer = new MemoryStream();
            buffer.Write(content, 0, content.Length);
            buffer.Position = 0;

            var changed = false;
            using (var document = WordprocessingDocument.Open(buffer, true))
            {
                var body = document.MainDocumentPart?.Document?.Body;
                if (body == null)
                    return content;

                foreach (var table in body.Elements<Table>())
                    changed |= ApplyToTable(table);

                if (changed)
                    document.MainDocumentPart!.Document.Save();
            }

            return changed ? buffer.ToArray() : content;
        }
        catch (Exception)
        {
            return content;
        }
    }

    internal static bool ApplyToTable(Table table)
    {
        ArgumentNullException.ThrowIfNull(table);
        var rows = table.Elements<TableRow>().ToList();
        if (rows.Count == 0)
            return false;

        var headerIndexes = FindHeaderRowIndexes(rows);
        if (headerIndexes.Count == 0)
            return false;

        var changed = false;
        for (var i = 0; i < rows.Count; i++)
            changed |= SetRepeatingHeader(rows[i], headerIndexes.Contains(i));

        return changed;
    }

    internal static HashSet<int> FindHeaderRowIndexes(IReadOnlyList<TableRow> rows)
    {
        var indexes = new HashSet<int>();
        var seenHeader = false;
        for (var i = 0; i < rows.Count; i++)
        {
            var values = CellTexts(rows[i]);
            if (IsColumnNameHeaderRow(values) || (seenHeader && IsColumnNumberRow(values)))
            {
                indexes.Add(i);
                seenHeader = true;
                continue;
            }

            if (!seenHeader && IsTitleRow(values))
                continue;

            break;
        }

        return indexes;
    }

    private static bool SetRepeatingHeader(TableRow row, bool repeat)
    {
        var properties = row.TableRowProperties;
        var existing = properties?.Elements<TableHeader>().ToList() ?? [];
        if (repeat)
        {
            if (existing.Count > 0)
                return false;

            properties ??= row.PrependChild(new TableRowProperties());
            properties.AppendChild(new TableHeader());
            return true;
        }

        if (existing.Count == 0)
            return false;

        foreach (var header in existing)
            header.Remove();
        return true;
    }

    private static bool IsColumnNameHeaderRow(IReadOnlyList<string> values)
    {
        if (values.Count < 3)
            return false;

        if (LooksLikeColumnHeaderLabel(values[0]))
            return true;

        return values.Any(static value =>
            value.Contains("Familiýasy", StringComparison.OrdinalIgnoreCase)
            || value.Contains("Familiyasy", StringComparison.OrdinalIgnoreCase)
            || value.Contains("Doglan", StringComparison.OrdinalIgnoreCase));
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

    private static bool IsTitleRow(IReadOnlyList<string> values) =>
        values.Count > 0 && values.Count < 3;

    private static bool LooksLikeColumnHeaderLabel(string value)
    {
        var trimmed = value.Trim();
        return trimmed is "№" or "No" or "T/N" or "T/n" or "S.No" or "S.№"
            || trimmed.StartsWith("№", StringComparison.Ordinal);
    }

    private static List<string> CellTexts(TableRow row) =>
        row.Elements<TableCell>()
            .Select(static cell => (cell.InnerText ?? string.Empty).Trim())
            .Where(static text => text.Length > 0)
            .ToList();
}
