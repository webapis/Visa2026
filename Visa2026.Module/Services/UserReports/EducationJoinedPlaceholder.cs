#nullable enable

using System.Text.RegularExpressions;
using ClosedXML.Excel;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;

namespace Visa2026.Module.Services.UserReports;

/// <summary>
/// A list cell that joins the education level with the joined education value prints a leading comma
/// when the level is empty. A child then shows ", Çaga". Generation keeps one joined placeholder,
/// <c>EGIY</c>, which already prints the level and the institution, or Çaga for a child.
/// Newline-separated education lines, such as the Gurluşyk list, stay as written.
/// </summary>
internal static class EducationJoinedPlaceholder
{
    private static readonly Regex Pair = new(
        @"\{\{\s*(?<prefix>\.|ds\.rows\.)?(?<first>EGLV|EGIY|EGIN|Education_LevelTm|Education_LevelAndInstitutionTm|Education_InstitutionName)\s*\}\}\s*,\s*\{\{\s*(?:\k<prefix>)?(?<second>EGLV|EGIY|EGIN|Education_LevelTm|Education_LevelAndInstitutionTm|Education_InstitutionName)\s*\}\}",
        RegexOptions.CultureInvariant | RegexOptions.IgnoreCase | RegexOptions.Compiled);

    public static string Rewrite(string? text)
    {
        if (string.IsNullOrEmpty(text) || !text.Contains("{{", StringComparison.Ordinal))
            return text ?? string.Empty;

        return Pair.Replace(text, ReplacePair);
    }

    public static void RewriteWorksheet(IXLWorksheet worksheet)
    {
        ArgumentNullException.ThrowIfNull(worksheet);
        foreach (var cell in worksheet.CellsUsed())
        {
            if (!string.IsNullOrEmpty(cell.FormulaA1))
                continue;

            var text = cell.GetFormattedString();
            var rewritten = Rewrite(text);
            if (!string.Equals(text, rewritten, StringComparison.Ordinal))
                cell.Value = rewritten;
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
                var main = document.MainDocumentPart;
                if (main?.Document?.Body != null)
                    changed |= RewriteContainer(main.Document.Body);

                if (main != null)
                {
                    foreach (var header in main.HeaderParts)
                    {
                        if (header.Header != null)
                            changed |= RewriteContainer(header.Header);
                    }

                    foreach (var footer in main.FooterParts)
                    {
                        if (footer.Footer != null)
                            changed |= RewriteContainer(footer.Footer);
                    }
                }

                if (changed)
                    main?.Document?.Save();
            }

            return changed ? buffer.ToArray() : content;
        }
        catch (Exception ex) when (ex is InvalidDataException or OpenXmlPackageException or IOException)
        {
            return content;
        }
    }

    private static bool RewriteContainer(DocumentFormat.OpenXml.OpenXmlElement container)
    {
        var changed = false;
        foreach (var paragraph in container.Descendants<Paragraph>())
            changed |= RewriteParagraph(paragraph);
        return changed;
    }

    private static bool RewriteParagraph(Paragraph paragraph)
    {
        var changed = false;
        var lines = new List<List<Text>> { new() };
        foreach (var element in paragraph.Descendants())
        {
            if (element is Text text)
                lines[^1].Add(text);
            else if (element is Break or CarriageReturn or TabChar)
                lines.Add([]);
        }

        foreach (var texts in lines.Where(static line => line.Count > 0))
        {
            var source = string.Concat(texts.Select(static text => text.Text ?? string.Empty));
            var rewritten = Rewrite(source);
            if (string.Equals(source, rewritten, StringComparison.Ordinal))
                continue;

            for (var i = 1; i < texts.Count; i++)
                texts[i].Remove();

            texts[0].Text = rewritten;
            texts[0].Space = DocumentFormat.OpenXml.SpaceProcessingModeValues.Preserve;
            changed = true;
        }

        return changed;
    }

    private static string ReplacePair(Match match)
    {
        var first = match.Groups["first"].Value;
        var second = match.Groups["second"].Value;
        if (!IsEducationPair(first, second))
            return match.Value;

        var prefix = match.Groups["prefix"].Success ? match.Groups["prefix"].Value : string.Empty;
        return "{{" + prefix + "EGIY}}";
    }

    private static bool IsEducationPair(string first, string second)
    {
        var leftLevel = IsLevel(first);
        var rightLevel = IsLevel(second);
        var leftJoined = IsJoinedOrInstitution(first);
        var rightJoined = IsJoinedOrInstitution(second);
        return (leftLevel && rightJoined) || (rightLevel && leftJoined);
    }

    private static bool IsLevel(string code) =>
        code.Equals("EGLV", StringComparison.OrdinalIgnoreCase)
        || code.Equals("Education_LevelTm", StringComparison.OrdinalIgnoreCase);

    private static bool IsJoinedOrInstitution(string code) =>
        code.Equals("EGIY", StringComparison.OrdinalIgnoreCase)
        || code.Equals("EGIN", StringComparison.OrdinalIgnoreCase)
        || code.Equals("Education_LevelAndInstitutionTm", StringComparison.OrdinalIgnoreCase)
        || code.Equals("Education_InstitutionName", StringComparison.OrdinalIgnoreCase);
}