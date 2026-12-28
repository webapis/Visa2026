#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;

namespace Visa2026.Module.Services.UserReports;

/// <summary>
/// Keeps the signatory of a Word list from standing alone on the last page. "Keep with next" on the
/// last person moves that person to the next page when the signatory does not fit under the table.
/// This runs after the merge: on the template's single person row the setting would be copied to
/// every person, and Word would try to keep the whole table together.
/// </summary>
internal static class WordListLastPage
{
    /// <summary>A longer text under the table is a letter, not a signatory. Only its first line stays with the table.</summary>
    private const int MaxSignatoryLines = 8;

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

                foreach (var table in body.Elements<Table>().ToList())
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

    private static bool ApplyToTable(Table table)
    {
        var rows = table.Elements<TableRow>().ToList();
        var headers = WordListRepeatingHeader.FindHeaderRowIndexes(rows);
        if (headers.Count == 0)
            return false;

        var people = rows.Skip(headers.Max() + 1).Where(HasText).ToList();

        // Moving the only person would leave an empty table on page 1.
        if (people.Count < 2)
            return false;

        var lines = LinesBelow(table);
        var last = lines.FindLastIndex(HasText);
        if (last < 0)
            return false;

        if (lines.Count(HasText) > MaxSignatoryLines)
            last = lines.FindIndex(HasText);

        foreach (var row in people.SkipLast(1))
            SetKeepWithNext(row, keep: false);

        KeepTogether(people[^1]);
        foreach (var line in lines.Take(last))
            KeepTogether(line);

        return true;
    }

    /// <summary>Paragraphs and signatory-table rows below the list, up to the next list, page break, or section.</summary>
    private static List<OpenXmlElement> LinesBelow(Table table)
    {
        var lines = new List<OpenXmlElement>();
        foreach (var element in table.ElementsAfter())
        {
            if (element is Paragraph paragraph)
            {
                if (paragraph.Descendants<Break>().Any(static item => item.Type?.Value == BreakValues.Page)
                    || paragraph.ParagraphProperties?.PageBreakBefore != null)
                    break;

                lines.Add(paragraph);
                if (paragraph.ParagraphProperties?.SectionProperties != null)
                    break;
            }
            else if (element is Table next)
            {
                var rows = next.Elements<TableRow>().ToList();
                if (WordListRepeatingHeader.FindHeaderRowIndexes(rows).Count > 0)
                    break;

                lines.AddRange(rows);
            }
        }

        return lines;
    }

    private static void KeepTogether(OpenXmlElement line)
    {
        SetKeepWithNext(line, keep: true);
        if (line is not TableRow row)
            return;

        var properties = row.TableRowProperties ?? row.InsertAt(new TableRowProperties(), RowPropertiesIndex(row));
        if (!properties.Elements<CantSplit>().Any())
            properties.PrependChild(new CantSplit());
    }

    private static int RowPropertiesIndex(TableRow row) =>
        row.GetFirstChild<TablePropertyExceptions>() == null ? 0 : 1;

    private static void SetKeepWithNext(OpenXmlElement line, bool keep)
    {
        IEnumerable<Paragraph> paragraphs = line is Paragraph single ? [single] : line.Descendants<Paragraph>();
        foreach (var paragraph in paragraphs)
        {
            if (keep)
                (paragraph.ParagraphProperties ??= new ParagraphProperties()).KeepNext = new KeepNext();
            else if (paragraph.ParagraphProperties?.KeepNext != null)
                paragraph.ParagraphProperties.KeepNext = null;
        }
    }

    private static bool HasText(OpenXmlElement line) => !string.IsNullOrWhiteSpace(line.InnerText);
}