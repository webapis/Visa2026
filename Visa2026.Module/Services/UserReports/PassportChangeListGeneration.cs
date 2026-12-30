#nullable enable

using System.Text.RegularExpressions;
using ClosedXML.Excel;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using Visa2026.Module.Services.TemplateConvert;

namespace Visa2026.Module.Services.UserReports;

/// <summary>
/// Saved passport-change lists can miss the new-passport birth line, the visa number,
/// or the child specialty. Generation rewrites those person-row cells before the merge.
/// </summary>
internal static class PassportChangeListGeneration
{
    private const string BirthTokens = "{{.PDBT}}, {{.PCBT}}, {{.PBPL}}";
    private const string VisaTokens = "{{.VSTD}}, {{.VEDT}}, {{.VNUM}}";
    private const string SpecialtyToken = "{{.FMESP}}";

    public static void PrepareWorksheet(IXLWorksheet worksheet)
    {
        ArgumentNullException.ThrowIfNull(worksheet);
        if (!LooksLikePassportChange(FoldWorksheet(worksheet)))
            return;

        var lastRow = worksheet.LastRowUsed()?.RowNumber() ?? 0;
        var lastColumn = worksheet.LastColumnUsed()?.ColumnNumber() ?? 0;
        for (var row = 1; row <= lastRow; row++)
        {
            if (!IsPersonRow(worksheet, row, lastColumn))
                continue;

            var previous = PassportChangeSanawSection.IsPreviousBand(worksheet, row);
            var next = PassportChangeSanawSection.IsNewBand(worksheet, row);
            if (!previous && !next)
                continue;

            var headerRow = FindHeaderRow(worksheet, row);
            if (headerRow <= 0)
                continue;

            RewriteExcelCell(worksheet, row, FindColumn(worksheet, headerRow, lastColumn, IsBirthHeader), BirthTokens, keepLoopMarkers: true);
            RewriteExcelCell(worksheet, row, FindColumn(worksheet, headerRow, lastColumn, IsSpecialtyHeader), SpecialtyToken, keepLoopMarkers: true, replaceCode: "EGSP");

            var visaColumn = FindColumn(worksheet, headerRow, lastColumn, IsVisaHeader);
            if (previous)
                RewriteExcelCell(worksheet, row, visaColumn, VisaTokens, keepLoopMarkers: true);
            else if (visaColumn > 0)
                worksheet.Cell(row, visaColumn).Value = string.Empty;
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
                if (body == null || !LooksLikePassportChange(FoldWord(body.InnerText)))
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

    public static byte[] ExpandDocx(byte[] content, IReadOnlyList<IDictionary<string, object>> rows)
    {
        ArgumentNullException.ThrowIfNull(content);
        ArgumentNullException.ThrowIfNull(rows);
        if (content.Length == 0 || rows.Count == 0)
            return content;

        try
        {
            var loadable = WordOpenXmlPackage.EnsureLoadable(content);
            using var buffer = new MemoryStream();
            buffer.Write(loadable, 0, loadable.Length);
            buffer.Position = 0;

            using (var document = WordprocessingDocument.Open(buffer, true))
            {
                var body = document.MainDocumentPart?.Document?.Body;
                if (body == null || !LooksLikePassportChange(FoldWord(body.InnerText)))
                    return content;

                var prototypes = FindWordPrototypeRows(body);
                if (prototypes.Count == 0)
                    return content;

                StripWordLoopMarkers(body);
                for (var index = prototypes.Count - 1; index >= 0; index--)
                    ExpandWordPrototype(prototypes[index], rows);

                document.MainDocumentPart!.Document.Save();
            }

            return buffer.ToArray();
        }
        catch (Exception ex) when (ex is InvalidDataException or OpenXmlPackageException or IOException)
        {
            return content;
        }
    }

    public static bool LooksLikePassportChange(string? folded)
    {
        var text = folded ?? string.Empty;
        return (PassportChangeSanawSection.LooksLikePreviousPassportTitle(text)
                || text.Contains("kone pasport", StringComparison.Ordinal)
                || text.Contains("kicirak", StringComparison.Ordinal))
            && PassportChangeSanawSection.LooksLikeNewPassportTitle(text);
    }

    private static bool RewriteWordTable(Table table)
    {
        var changed = false;
        var band = Band.None;
        TableRow? header = null;
        foreach (var row in table.Elements<TableRow>())
        {
            var folded = FoldWord(RowText(row));
            if (PassportChangeSanawSection.LooksLikePreviousPassportTitle(folded))
            {
                band = Band.Previous;
                header = null;
                continue;
            }

            if (PassportChangeSanawSection.LooksLikeNewPassportTitle(folded))
            {
                band = Band.New;
                header = null;
                continue;
            }

            if (band == Band.None)
                continue;

            if (header == null && LooksLikeHeader(folded))
            {
                header = row;
                continue;
            }

            if (!RowText(row).Contains("{{.", StringComparison.Ordinal) && !LooksLikeEmptyPersonCandidate(row, header))
                continue;

            if (header == null)
                continue;

            changed |= SetWordCell(row, header, IsBirthHeader, BirthTokens);
            changed |= SetWordSpecialty(row, header);
            if (band == Band.Previous)
                changed |= SetWordCell(row, header, IsVisaHeader, VisaTokens);
            else
                changed |= ClearWordCell(row, header, IsVisaHeader);
        }

        return changed;
    }

    private static List<(TableRow Row, Band Band)> FindWordPrototypeRows(Body body)
    {
        var found = new List<(TableRow Row, Band Band)>();
        foreach (var table in body.Elements<Table>())
        {
            var band = Band.None;
            foreach (var row in table.Elements<TableRow>())
            {
                var folded = FoldWord(RowText(row));
                if (PassportChangeSanawSection.LooksLikePreviousPassportTitle(folded))
                {
                    band = Band.Previous;
                    continue;
                }

                if (PassportChangeSanawSection.LooksLikeNewPassportTitle(folded))
                {
                    band = Band.New;
                    continue;
                }

                if (band != Band.None && RowText(row).Contains("{{.", StringComparison.Ordinal))
                    found.Add((row, band));
            }
        }

        return found;
    }

    private static void ExpandWordPrototype((TableRow Row, Band Band) prototype, IReadOnlyList<IDictionary<string, object>> rows)
    {
        var parent = prototype.Row.Parent;
        if (parent == null)
            return;

        var copies = new List<TableRow> { prototype.Row };
        var insertAfter = prototype.Row;
        for (var i = 1; i < rows.Count; i++)
        {
            var clone = (TableRow)prototype.Row.CloneNode(true);
            parent.InsertAfter(clone, insertAfter);
            copies.Add(clone);
            insertAfter = clone;
        }

        for (var i = 0; i < copies.Count; i++)
        {
            var data = new Dictionary<string, object>(rows[i], StringComparer.OrdinalIgnoreCase);
            if (prototype.Band == Band.Previous)
                PassportChangeSanawSection.OverlayCurrentPassportFromPrevious(data);
            FillWordRow(copies[i], data);
        }
    }

    private static void FillWordRow(TableRow row, IDictionary<string, object> data)
    {
        foreach (var paragraph in row.Descendants<Paragraph>())
        {
            var source = WordTemplateAddressing.GetParagraphText(paragraph);
            if (!source.Contains("{{.", StringComparison.Ordinal))
                continue;

            var filled = Regex.Replace(
                source,
                @"\{\{\.([A-Za-z0-9_]+)\}\}",
                match => Resolve(match.Groups[1].Value, data));
            SetParagraphText(paragraph, filled);
        }
    }

    private static string Resolve(string code, IDictionary<string, object> data)
    {
        if (data.TryGetValue(code, out var value) && value != null && Convert.ToString(value) is { Length: > 0 } text)
            return text;

        var canonical = UserReportPlaceholderAliasRegistry.ResolveCanonicalPropertyPath(code);
        if (data.TryGetValue(canonical, out value) && value != null)
            return Convert.ToString(value) ?? string.Empty;

        return string.Empty;
    }

    private static void StripWordLoopMarkers(Body body)
    {
        foreach (var text in body.Descendants<Text>())
        {
            if (string.IsNullOrEmpty(text.Text))
                continue;

            text.Text = text.Text
                .Replace("{{#ds.rows}}", string.Empty, StringComparison.Ordinal)
                .Replace("{{/ds.rows}}", string.Empty, StringComparison.Ordinal)
                .Replace("{{#rows}}", string.Empty, StringComparison.Ordinal)
                .Replace("{{/rows}}", string.Empty, StringComparison.Ordinal);
        }
    }

    private static bool SetWordCell(TableRow row, TableRow header, Func<string, bool> headerMatch, string tokens)
    {
        var cell = FindWordCell(row, header, headerMatch);
        if (cell == null)
            return false;

        var current = CellText(cell);
        if (current.Contains(tokens, StringComparison.Ordinal))
            return false;

        SetCellText(cell, PreserveLoopMarkers(current, tokens));
        return true;
    }

    private static bool SetWordSpecialty(TableRow row, TableRow header)
    {
        var cell = FindWordCell(row, header, IsSpecialtyHeader);
        if (cell == null)
            return false;

        var current = CellText(cell);
        if (current.Contains("FMESP", StringComparison.OrdinalIgnoreCase))
            return false;

        SetCellText(cell, PreserveLoopMarkers(current, SpecialtyToken));
        return true;
    }

    private static bool ClearWordCell(TableRow row, TableRow header, Func<string, bool> headerMatch)
    {
        var cell = FindWordCell(row, header, headerMatch);
        if (cell == null)
            return false;

        var current = CellText(cell);
        if (string.IsNullOrWhiteSpace(current))
            return false;

        SetCellText(cell, PreserveLoopMarkers(current, string.Empty));
        return true;
    }

    private static TableCell? FindWordCell(TableRow row, TableRow header, Func<string, bool> headerMatch)
    {
        var headers = header.Elements<TableCell>().ToList();
        var cells = row.Elements<TableCell>().ToList();
        var count = Math.Min(headers.Count, cells.Count);
        for (var i = 0; i < count; i++)
        {
            if (headerMatch(FoldWord(CellText(headers[i]))))
                return cells[i];
        }

        return null;
    }

    private static void RewriteExcelCell(
        IXLWorksheet worksheet,
        int row,
        int column,
        string tokens,
        bool keepLoopMarkers,
        string? replaceCode = null)
    {
        if (column <= 0)
            return;

        var cell = worksheet.Cell(row, column);
        var current = cell.GetFormattedString() ?? string.Empty;
        if (replaceCode != null
            && current.Contains(tokens, StringComparison.OrdinalIgnoreCase))
            return;

        if (replaceCode == null && current.Contains(tokens, StringComparison.Ordinal))
            return;

        cell.Value = keepLoopMarkers ? PreserveLoopMarkers(current, tokens) : tokens;
    }

    private static string PreserveLoopMarkers(string current, string tokens)
    {
        var prefix = current.Contains("{{#ds.rows}}", StringComparison.Ordinal) ? "{{#ds.rows}}" : string.Empty;
        var suffix = current.Contains("{{/ds.rows}}", StringComparison.Ordinal) ? "{{/ds.rows}}" : string.Empty;
        return prefix + tokens + suffix;
    }

    private static bool IsPersonRow(IXLWorksheet worksheet, int row, int lastColumn)
    {
        for (var column = 1; column <= lastColumn; column++)
        {
            var text = worksheet.Cell(row, column).GetFormattedString();
            if (!string.IsNullOrEmpty(text) && text.Contains("{{.", StringComparison.Ordinal))
                return true;
        }

        return PassportChangeSanawSection.IsRosterBand(worksheet, row)
            && FindHeaderRow(worksheet, row) == row - 1;
    }

    private static int FindHeaderRow(IXLWorksheet worksheet, int personRow)
    {
        for (var row = personRow - 1; row >= 1; row--)
        {
            var folded = PassportChangeSanawSection.FoldRow(worksheet, row);
            if (LooksLikeHeader(folded))
                return row;
            if (PassportChangeSanawSection.LooksLikePreviousPassportTitle(folded)
                || PassportChangeSanawSection.LooksLikeNewPassportTitle(folded))
                return 0;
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
        || folded.Contains("doglan", StringComparison.Ordinal);

    private static bool IsBirthHeader(string folded) =>
        folded.Contains("doglan", StringComparison.Ordinal);

    private static bool IsVisaHeader(string folded) =>
        folded.Contains("gezek", StringComparison.Ordinal)
        || (folded.Contains("mohleti", StringComparison.Ordinal)
            && !folded.Contains("pasport", StringComparison.Ordinal));

    private static bool IsSpecialtyHeader(string folded) =>
        folded.Contains("hunari", StringComparison.Ordinal)
        || folded.Contains("bilimine", StringComparison.Ordinal);

    private static bool LooksLikeEmptyPersonCandidate(TableRow row, TableRow? header) =>
        header != null && row.Elements<TableCell>().Count() == header.Elements<TableCell>().Count();

    private static string FoldWorksheet(IXLWorksheet worksheet)
    {
        var last = worksheet.LastRowUsed()?.RowNumber() ?? 0;
        var parts = new List<string>();
        for (var row = 1; row <= last; row++)
            parts.Add(PassportChangeSanawSection.FoldRow(worksheet, row));
        return string.Join(' ', parts);
    }

    private static string FoldWord(string? text) =>
        TemplateTextNormalizer.NormalizeFolded(text);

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

        SetParagraphText(paragraph, value);
        foreach (var extra in cell.Elements<Paragraph>().Skip(1).ToList())
            extra.Remove();
    }

    private static void SetParagraphText(Paragraph paragraph, string value)
    {
        var texts = paragraph.Descendants<Text>().ToList();
        if (texts.Count == 0)
        {
            paragraph.AppendChild(new Run(new Text(value)));
            return;
        }

        texts[0].Text = value;
        texts[0].Space = DocumentFormat.OpenXml.SpaceProcessingModeValues.Preserve;
        for (var i = 1; i < texts.Count; i++)
            texts[i].Remove();
    }

    private enum Band
    {
        None,
        Previous,
        New,
    }
}