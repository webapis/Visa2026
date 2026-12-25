#nullable enable

using System.Text.RegularExpressions;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using Visa2026.Module.Services.TemplateConvert;

namespace Visa2026.Module.Services.UserReports;

/// <summary>
/// Yellow-marks Word sanaws are a ministry table with <c>{{.CODE}}</c> cells.
/// Direct-to-migration seeds already wrap that row with <c>{{#ds.rows}}</c> and DocxTemplater
/// expands them. Scan copies (and scan-injected wraps that DocxTemplater cannot parse) clone
/// the prototype row once per selected person, then leave header <c>{{ds.*}}</c> to DocxTemplater.
/// </summary>
internal static class WordScanTableRowExpander
{
    private static readonly Regex RowToken = new(
        @"\{\{\.([A-Za-z0-9_]+)\}\}",
        RegexOptions.Compiled);

    public static byte[] ExpandPrototypeTableRow(
        byte[] content,
        IReadOnlyList<IDictionary<string, object>> rows)
    {
        ArgumentNullException.ThrowIfNull(content);
        if (content.Length == 0 || rows == null || rows.Count == 0)
            return content;

        byte[] loadable;
        try
        {
            loadable = WordOpenXmlPackage.EnsureLoadable(content);
        }
        catch (InvalidDataException)
        {
            return content;
        }
        catch (OpenXmlPackageException)
        {
            return content;
        }

        using var buffer = new MemoryStream();
        buffer.Write(loadable, 0, loadable.Length);
        buffer.Position = 0;

        using (var document = WordprocessingDocument.Open(buffer, true))
        {
            var body = document.MainDocumentPart?.Document?.Body;
            if (body == null)
                return content;

            var prototype = FindPrototypeRow(body);
            if (prototype == null)
                return content;

            var bodyText = body.InnerText ?? string.Empty;
            var hasLoop = bodyText.Contains("{{#ds.rows}}", StringComparison.Ordinal)
                || bodyText.Contains("{{#rows}}", StringComparison.Ordinal);
            if (hasLoop)
            {
                var rowText = prototype.InnerText ?? string.Empty;
                if (!rowText.Contains("{{#ds.rows}}", StringComparison.Ordinal)
                    && !rowText.Contains("{{#rows}}", StringComparison.Ordinal))
                {
                    return content;
                }

                StripRowLoopMarkers(body);
            }

            var parent = prototype.Parent;
            if (parent == null)
                return content;

            var copies = new List<TableRow> { prototype };
            var insertAfter = prototype;
            for (var i = 1; i < rows.Count; i++)
            {
                var clone = (TableRow)prototype.CloneNode(deep: true);
                parent.InsertAfter(clone, insertAfter);
                copies.Add(clone);
                insertAfter = clone;
            }

            for (var i = 0; i < copies.Count; i++)
                FillRow(copies[i], rows[i]);

            document.MainDocumentPart!.Document.Save();
            document.Save();
        }

        return buffer.ToArray();
    }

    /// <summary>
    /// Header letters mark the people list in green. Generate wraps that line with
    /// <c>{{#ds.rows}}</c>. Clone it once per selected person, then strip the markers so
    /// DocxTemplater fills the header <c>{{ds.*}}</c> tokens only.
    /// </summary>
    public static byte[] ExpandPrototypeParagraph(
        byte[] content,
        IReadOnlyList<IDictionary<string, object>> rows)
    {
        ArgumentNullException.ThrowIfNull(content);
        if (content.Length == 0 || rows == null || rows.Count == 0)
            return content;

        byte[] loadable;
        try
        {
            loadable = WordOpenXmlPackage.EnsureLoadable(content);
        }
        catch (InvalidDataException)
        {
            return content;
        }
        catch (OpenXmlPackageException)
        {
            return content;
        }

        using var buffer = new MemoryStream();
        buffer.Write(loadable, 0, loadable.Length);
        buffer.Position = 0;

        using (var document = WordprocessingDocument.Open(buffer, true))
        {
            var body = document.MainDocumentPart?.Document?.Body;
            if (body == null)
                return content;

            var prototype = FindPrototypeParagraph(body);
            if (prototype?.Parent == null)
                return content;

            var copies = new List<Paragraph> { prototype };
            var insertAfter = prototype;
            for (var i = 1; i < rows.Count; i++)
            {
                var clone = (Paragraph)prototype.CloneNode(deep: true);
                prototype.Parent.InsertAfter(clone, insertAfter);
                copies.Add(clone);
                insertAfter = clone;
            }

            for (var i = 0; i < copies.Count; i++)
            {
                var row = StampRowNumber(rows[i], i + 1);
                FillParagraph(copies[i], row);
            }

            document.MainDocumentPart!.Document.Save();
            document.Save();
        }

        return buffer.ToArray();
    }

    private static Paragraph? FindPrototypeParagraph(Body body)
    {
        foreach (var paragraph in body.Descendants<Paragraph>())
        {
            if (paragraph.Ancestors<TableRow>().FirstOrDefault()?.Elements<TableCell>().Count() >= 2)
                continue;

            var text = WordTemplateAddressing.GetParagraphText(paragraph);
            if (text.Contains("{{#ds.rows}}", StringComparison.Ordinal)
                && text.Contains("{{.", StringComparison.Ordinal))
            {
                return paragraph;
            }
        }

        return null;
    }

    private static Dictionary<string, object> StampRowNumber(IDictionary<string, object> source, int rowNo)
    {
        var copy = new Dictionary<string, object>(source, StringComparer.OrdinalIgnoreCase)
        {
            ["RowNumber"] = rowNo,
            ["RowNo"] = rowNo,
            ["RNUM"] = rowNo,
        };
        UserReportPlaceholderAliasRegistry.EnrichDictionary(copy);
        return copy;
    }

    private static void FillParagraph(Paragraph paragraph, IDictionary<string, object> data)
    {
        var source = WordTemplateAddressing.GetParagraphText(paragraph);
        if (string.IsNullOrEmpty(source))
            return;

        RewriteLines(paragraph, line => FillTokens(StripLoopMarkers(line), data));
    }

    private static string FillTokens(string line, IDictionary<string, object> data) =>
        RowToken.Replace(line, match => Resolve(match.Groups[1].Value, data));

    private static string StripLoopMarkers(string line) =>
        line.Replace("{{#ds.rows}}", string.Empty, StringComparison.Ordinal)
            .Replace("{{/ds.rows}}", string.Empty, StringComparison.Ordinal)
            .Replace("{{#rows}}", string.Empty, StringComparison.Ordinal)
            .Replace("{{/rows}}", string.Empty, StringComparison.Ordinal);

    private static TableRow? FindPrototypeRow(Body body)
    {
        TableRow? best = null;
        var bestCells = 0;
        foreach (var row in body.Descendants<TableRow>())
        {
            var cells = row.Elements<TableCell>().Count(CellHasRowToken);
            if (cells < 2 || cells < bestCells)
                continue;
            bestCells = cells;
            best = row;
        }

        return best;
    }

    private static bool CellHasRowToken(TableCell cell) =>
        cell.Descendants<Paragraph>().Any(static p =>
            WordTemplateAddressing.GetParagraphText(p).Contains("{{.", StringComparison.Ordinal));

    private static void StripRowLoopMarkers(Body body)
    {
        foreach (var paragraph in body.Descendants<Paragraph>())
        {
            RewriteLines(paragraph, StripLoopMarkers);
        }
    }

    private static void FillRow(TableRow row, IDictionary<string, object> data)
    {
        foreach (var paragraph in row.Descendants<Paragraph>())
        {
            var source = WordTemplateAddressing.GetParagraphText(paragraph);
            if (!source.Contains("{{.", StringComparison.Ordinal))
                continue;

            RewriteLines(paragraph, line => FillTokens(line, data));
        }
    }

    private static string Resolve(string code, IDictionary<string, object> data)
    {
        foreach (var key in CandidateKeys(code))
        {
            if (data.TryGetValue(key, out var value) && !IsMissing(value))
                return Convert.ToString(value) ?? string.Empty;
        }

        return string.Empty;
    }

    private static IEnumerable<string> CandidateKeys(string code)
    {
        yield return code;

        var canonical = UserReportPlaceholderAliasRegistry.ResolveCanonicalPropertyPath(code);
        if (!string.Equals(canonical, code, StringComparison.OrdinalIgnoreCase))
            yield return canonical;

        if (IsRowNumberKey(code) || IsRowNumberKey(canonical))
        {
            yield return "RNUM";
            yield return "RowNumber";
            yield return "RowNo";
        }
    }

    private static bool IsRowNumberKey(string code) =>
        code.Equals("RNUM", StringComparison.OrdinalIgnoreCase)
        || code.Equals("RowNumber", StringComparison.OrdinalIgnoreCase)
        || code.Equals("RowNo", StringComparison.OrdinalIgnoreCase);

    private static bool IsMissing(object? value) =>
        value == null || (value is string text && string.IsNullOrWhiteSpace(text));

    /// <summary>
    /// Rewrites each line of a paragraph on its own. Text between two line breaks (or tabs) is one line,
    /// so a cell that stacks several tokens keeps every value on its own line. A token split across runs
    /// inside a line is still joined before it is resolved.
    /// </summary>
    private static void RewriteLines(Paragraph paragraph, Func<string, string> rewrite)
    {
        var lines = new List<List<Text>> { new() };
        foreach (var element in paragraph.Descendants())
        {
            if (element is Text text)
                lines[^1].Add(text);
            else if (element is Break or CarriageReturn or TabChar)
                lines.Add([]);
        }

        foreach (var texts in lines.Where(static l => l.Count > 0))
        {
            var source = string.Concat(texts.Select(static t => t.Text ?? string.Empty));
            var value = rewrite(source);
            if (value == source)
                continue;

            for (var i = 1; i < texts.Count; i++)
                texts[i].Remove();

            SetText(texts[0], value);
        }
    }

    /// <summary>Word shows a newline inside <c>w:t</c> as a space, so a multi-line value gets real breaks.</summary>
    private static void SetText(Text target, string value)
    {
        var parts = value.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');
        target.Text = parts[0];
        target.Space = SpaceProcessingModeValues.Preserve;

        OpenXmlElement last = target;
        foreach (var part in parts.Skip(1))
        {
            last = last.InsertAfterSelf(new Break());
            last = last.InsertAfterSelf(new Text(part) { Space = SpaceProcessingModeValues.Preserve });
        }
    }
}
