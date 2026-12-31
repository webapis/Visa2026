#nullable enable

using System.Text.RegularExpressions;
using ClosedXML.Excel;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using Visa2026.Module.BusinessObjects;
using Visa2026.Module.Services.TemplateAuthoring;
using Visa2026.Module.Services.TemplateConvert;

namespace Visa2026.Module.Services.UserReports;

/// <summary>
/// Lists of the visa and work-permit cancellation profile, the invitation and
/// work-permit cancellation profile, and the invitation cancellation profile
/// print stacked values without <c>1)</c> or <c>2)</c>.
/// Only the visa and work-permit list also prints each work permit period as start-end on one line.
/// The profile decides this, because officers spell column headers freely (<c>Tassyk-nama belgisi</c>).
/// Other cancel lists keep the numbered blocks.
/// </summary>
internal static class CancelVisaWorkPermitListGeneration
{
    private const string PeriodToken = "{{.CWPB}}";

    private static readonly Regex OrderPrefix = new(
        @"(?m)^\d+\)[ \t]*",
        RegexOptions.CultureInvariant | RegexOptions.Compiled);

    private static readonly Regex LoopMarker = new(
        @"\{\{([#/])(?:ds\.)?rows\}\}",
        RegexOptions.CultureInvariant | RegexOptions.IgnoreCase | RegexOptions.Compiled);

    public static bool Applies(ApplicationProfileInstance? application) =>
        CancelVisaWorkPermitListPrompt.Applies(application?.ApplicationProfile)
        || CancelInvitationWorkPermitListPrompt.Applies(application?.ApplicationProfile)
        || CancelInvitationListPrompt.Applies(application?.ApplicationProfile);

    /// <summary>
    /// The visa and work-permit list prints each permit as start-end.
    /// The invitation and work-permit list keeps <c>CWEB</c> as the end date.
    /// </summary>
    public static bool RewritesPeriod(ApplicationProfileInstance? application) =>
        CancelVisaWorkPermitListPrompt.Applies(application?.ApplicationProfile);

    /// <summary>True for a stacked cancel placeholder, written as a short code or as its property name.</summary>
    public static bool IsCancelBlock(string? token)
    {
        var path = CanonicalPath(token);
        return path.EndsWith("Block", StringComparison.OrdinalIgnoreCase)
            && (path.StartsWith("CancelVisa_", StringComparison.OrdinalIgnoreCase)
                || path.StartsWith("CancelWorkPermit_", StringComparison.OrdinalIgnoreCase)
                || path.StartsWith("CancelInvitation_", StringComparison.OrdinalIgnoreCase));
    }

    public static string Unnumber(string? text) =>
        string.IsNullOrEmpty(text) ? string.Empty : OrderPrefix.Replace(text, string.Empty);

    /// <summary>Drops the order numbers from every stacked cancel value in one merge dictionary.</summary>
    public static void UnnumberRow(IDictionary<string, object> row)
    {
        ArgumentNullException.ThrowIfNull(row);
        foreach (var key in row.Keys.ToList())
        {
            if (row[key] is string { Length: > 0 } text && OrderPrefix.IsMatch(text) && IsCancelBlock(key))
                row[key] = Unnumber(text);
        }
    }

    public static void PrepareWorksheet(IXLWorksheet worksheet)
    {
        ArgumentNullException.ThrowIfNull(worksheet);

        foreach (var cell in worksheet.CellsUsed().ToList())
        {
            var text = cell.GetFormattedString();
            if (string.IsNullOrEmpty(text) || !text.Contains("{{", StringComparison.Ordinal))
                continue;

            if (NeedsPeriodToken(text, () => IsUnderPeriodHeader(worksheet, cell)))
                cell.Value = PreserveLoopMarkers(text, PeriodToken);
        }
    }

    /// <summary>True when a table row of the Word file prints a stacked cancel placeholder.</summary>
    public static bool IsWordList(byte[]? content)
    {
        if (content == null || content.Length == 0)
            return false;

        try
        {
            using var stream = new MemoryStream(WordOpenXmlPackage.EnsureLoadable(content), writable: false);
            using var document = WordprocessingDocument.Open(stream, false);
            var body = document.MainDocumentPart?.Document?.Body;
            return body != null && body.Descendants<TableCell>().Any(static cell =>
                Tokens(CellText(cell)).Any(IsCancelBlock));
        }
        catch (Exception ex) when (ex is InvalidDataException or OpenXmlPackageException or IOException)
        {
            return false;
        }
    }

    public static byte[] RewriteDocx(byte[] content)
    {
        ArgumentNullException.ThrowIfNull(content);
        if (content.Length == 0)
            return content;

        try
        {
            var loadable = WordOpenXmlPackage.EnsureLoadable(content);
            using var buffer = new MemoryStream();
            buffer.Write(loadable, 0, loadable.Length);
            buffer.Position = 0;

            var changed = false;
            using (var document = WordprocessingDocument.Open(buffer, true))
            {
                var body = document.MainDocumentPart?.Document?.Body;
                if (body == null)
                    return content;

                foreach (var table in body.Descendants<Table>())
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

    private static bool RewriteWordTable(Table table)
    {
        var changed = false;
        var periodColumns = new HashSet<int>();
        foreach (var row in table.Elements<TableRow>())
        {
            var cells = row.Elements<TableCell>().ToList();
            var texts = cells.Select(CellText).ToList();
            if (!texts.Any(static text => text.Contains("{{", StringComparison.Ordinal)))
            {
                for (var i = 0; i < texts.Count; i++)
                {
                    if (IsPeriodHeader(texts[i]))
                        periodColumns.Add(i);
                }

                continue;
            }

            for (var i = 0; i < cells.Count; i++)
            {
                var index = i;
                if (!NeedsPeriodToken(texts[i], () => periodColumns.Contains(index)))
                    continue;

                SetCellText(cells[i], PreserveLoopMarkers(texts[i], PeriodToken));
                changed = true;
            }
        }

        return changed;
    }

    /// <summary>
    /// One cell that holds both the start dates and the end dates becomes one period per permit.
    /// Under <c>Rugsat edilen möhleti</c> any other work-permit date placeholder does too.
    /// Separate start and end columns of an older list stay as they are.
    /// </summary>
    private static bool NeedsPeriodToken(string text, Func<bool> underPeriodHeader)
    {
        var paths = Tokens(text).Select(CanonicalPath).ToList();
        if (paths.Count == 0 || !paths.All(IsWorkPermitDate))
            return false;

        var hasStart = paths.Any(static path =>
            Is(path, nameof(ApplicationRosterMergeLine.CancelWorkPermit_StartDateBlock))
            || Is(path, nameof(ApplicationRosterMergeLine.WorkPermit_StartDateText)));
        var hasEnd = paths.Any(static path =>
            Is(path, nameof(ApplicationRosterMergeLine.CancelWorkPermit_ExpirationDateBlock))
            || Is(path, nameof(ApplicationRosterMergeLine.WorkPermit_ExpirationDateText)));

        return (hasStart && hasEnd) || underPeriodHeader();
    }

    private static bool IsWorkPermitDate(string path) =>
        Is(path, nameof(ApplicationRosterMergeLine.CancelWorkPermit_StartDateBlock))
        || Is(path, nameof(ApplicationRosterMergeLine.CancelWorkPermit_ExpirationDateBlock))
        || Is(path, nameof(ApplicationRosterMergeLine.WorkPermit_StartDateText))
        || Is(path, nameof(ApplicationRosterMergeLine.WorkPermit_ExpirationDateText));

    private static bool Is(string path, string property) =>
        string.Equals(path, property, StringComparison.OrdinalIgnoreCase);

    private static bool IsUnderPeriodHeader(IXLWorksheet worksheet, IXLCell cell)
    {
        var column = cell.Address.ColumnNumber;
        for (var row = cell.Address.RowNumber - 1; row >= 1; row--)
        {
            if (IsPeriodHeader(worksheet.Cell(row, column).GetFormattedString()))
                return true;
        }

        return false;
    }

    private static bool IsPeriodHeader(string? text) =>
        TemplateTextNormalizer.NormalizeFolded(text).Contains("rugsat edilen", StringComparison.Ordinal);

    private static IEnumerable<string> Tokens(string text) =>
        UserReportPlaceholderPatterns.PlaceholderRegex.Matches(text)
            .Select(static match => match.Groups[1].Value.Trim())
            .Where(static token => token.Length > 0 && token[0] != '#' && token[0] != '/');

    private static string CanonicalPath(string? token)
    {
        if (string.IsNullOrWhiteSpace(token))
            return string.Empty;

        var key = UserReportPlaceholderBindingHelper.StripFormatterSuffix(token.Trim()).TrimStart('.');
        key = UserReportMergeDataHelper.StripDocxModelPrefix(key);
        if (key.StartsWith("rows.", StringComparison.OrdinalIgnoreCase))
            key = key[5..];
        return UserReportPlaceholderAliasRegistry.ResolveCanonicalPropertyPath(key);
    }

    private static string PreserveLoopMarkers(string current, string tokens)
    {
        var prefix = string.Empty;
        var suffix = string.Empty;
        foreach (Match marker in LoopMarker.Matches(current))
        {
            if (marker.Groups[1].Value == "#")
                prefix = marker.Value;
            else
                suffix = marker.Value;
        }

        return prefix + tokens + suffix;
    }

    private static string CellText(TableCell cell) =>
        string.Join(' ', cell.Descendants<Paragraph>().Select(WordTemplateAddressing.GetParagraphText));

    private static void SetCellText(TableCell cell, string value)
    {
        var paragraphs = cell.Elements<Paragraph>().ToList();
        var paragraph = paragraphs.FirstOrDefault(static p => p.Descendants<Text>().Any()) ?? paragraphs.FirstOrDefault();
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

        foreach (var lineBreak in paragraph.Descendants<Break>().ToList())
            lineBreak.Remove();
        foreach (var extra in paragraphs.Where(p => p != paragraph))
            extra.Remove();
    }
}
