#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using Visa2026.Module.Services;
using DW = DocumentFormat.OpenXml.Drawing.Wordprocessing;

namespace Visa2026.Module.Services.WordReports;

/// <summary>
/// Joins per-person Word files into one document for Open in Word.
/// Each person starts on a new page. Preview download and the package ZIP keep one file per person.
/// </summary>
public static class WordPerPersonDocumentMerger
{
    private const string RelationshipsNamespace =
        "http://schemas.openxmlformats.org/officeDocument/2006/relationships";

    public static bool IsWordFile(ApplicationWordReportGeneratedFile file) =>
        file != null
        && file.Content.Length > 0
        && (file.FileName.EndsWith(".docx", StringComparison.OrdinalIgnoreCase)
            || ApplicationWordReportOfficePreviewPdfConverter.LooksLikeOpenXmlWord(file.Content));

    /// <summary>
    /// When Open in Word receives several per-person Word files, return one combined file.
    /// A single file, or any Excel file, is returned unchanged.
    /// </summary>
    public static IReadOnlyList<ApplicationWordReportGeneratedFile> CombineForOfficeOpen(
        IReadOnlyList<ApplicationWordReportGeneratedFile> originals,
        string? catalogOutputFileName)
    {
        if (originals == null || originals.Count <= 1)
            return originals ?? Array.Empty<ApplicationWordReportGeneratedFile>();

        if (originals.Any(file => !IsWordFile(file)))
            return originals;

        var merged = Merge(originals.Select(file => file.Content).ToList());
        var fileName = string.IsNullOrWhiteSpace(catalogOutputFileName)
            ? originals[0].FileName
            : catalogOutputFileName.Trim();
        if (!fileName.EndsWith(".docx", StringComparison.OrdinalIgnoreCase))
            fileName = Path.GetFileNameWithoutExtension(fileName) + ".docx";

        return
        [
            new ApplicationWordReportGeneratedFile
            {
                FileName = ZipEntryFileNameSanitizer.BuildReportEntryName(
                    Path.GetFileNameWithoutExtension(fileName),
                    ".docx"),
                Content = merged,
                ContentType = "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
            }
        ];
    }

    public static byte[] Merge(IReadOnlyList<byte[]> documents)
    {
        ArgumentNullException.ThrowIfNull(documents);
        if (documents.Count == 0)
            throw new ArgumentException("At least one Word document is required.", nameof(documents));
        if (documents.Count == 1)
            return documents[0] ?? Array.Empty<byte>();

        using var output = new MemoryStream();
        output.Write(documents[0], 0, documents[0].Length);
        output.Position = 0;

        using (var destination = WordprocessingDocument.Open(output, true))
        {
            var destMain = destination.MainDocumentPart
                ?? throw new InvalidOperationException("Word document has no main document part.");
            var destBody = destMain.Document?.Body
                ?? throw new InvalidOperationException("Word document has no body.");

            EnsureBodySection(destBody);
            CopyMissingStyles(destMain, documents);
            EnsureNumbering(destMain, documents);

            for (var index = 1; index < documents.Count; index++)
            {
                using var sourceStream = new MemoryStream(documents[index], writable: false);
                using var source = WordprocessingDocument.Open(sourceStream, false);
                var sourceMain = source.MainDocumentPart
                    ?? throw new InvalidOperationException("Word document has no main document part.");
                var sourceBody = sourceMain.Document?.Body
                    ?? throw new InvalidOperationException("Word document has no body.");

                CloseSectionWithNextPage(destBody);
                AppendBody(destMain, destBody, sourceMain, sourceBody);
            }

            UniquifyDrawingIds(destMain);
            destMain.Document!.Save();
            destination.Save();
        }

        return output.ToArray();
    }

    private static void EnsureBodySection(Body body)
    {
        if (body.GetFirstChild<SectionProperties>() != null)
            return;

        body.AppendChild(new SectionProperties(
            new PageSize { Width = 11906, Height = 16838 },
            new PageMargin
            {
                Top = 1134,
                Right = 567,
                Bottom = 1134,
                Left = 1701,
                Header = 567,
                Footer = 567,
                Gutter = 0,
            }));
    }

    private static void CloseSectionWithNextPage(Body body)
    {
        var sectPr = body.GetFirstChild<SectionProperties>();
        SectionProperties clone;
        if (sectPr != null)
        {
            clone = (SectionProperties)sectPr.CloneNode(true);
            sectPr.Remove();
        }
        else
        {
            clone = new SectionProperties();
        }

        clone.RemoveAllChildren<SectionType>();
        clone.PrependChild(new SectionType { Val = SectionMarkValues.NextPage });
        body.AppendChild(new Paragraph(new ParagraphProperties(clone)));
    }

    private static void AppendBody(
        MainDocumentPart destMain,
        Body destBody,
        MainDocumentPart sourceMain,
        Body sourceBody)
    {
        var cache = new Dictionary<string, string>(StringComparer.Ordinal);
        var bookmarkOffset = NextBookmarkId(destMain);

        foreach (var child in sourceBody.ChildElements.ToList())
        {
            if (child is SectionProperties)
                continue;

            var clone = child.CloneNode(true);
            RemapRelationships(destMain, sourceMain, clone, cache);
            ShiftBookmarkIds(clone, bookmarkOffset);
            destBody.AppendChild(clone);
        }

        var sourceSect = sourceBody.GetFirstChild<SectionProperties>();
        var destSect = sourceSect != null
            ? (SectionProperties)sourceSect.CloneNode(true)
            : new SectionProperties();
        RemapRelationships(destMain, sourceMain, destSect, cache);
        destBody.GetFirstChild<SectionProperties>()?.Remove();
        destBody.AppendChild(destSect);
    }

    private static void CopyMissingStyles(MainDocumentPart destMain, IReadOnlyList<byte[]> documents)
    {
        var stylePart = destMain.StyleDefinitionsPart ?? destMain.AddNewPart<StyleDefinitionsPart>();
        stylePart.Styles ??= new Styles();
        var destStyles = stylePart.Styles;
        var known = destStyles.Elements<Style>()
            .Select(style => style.StyleId?.Value)
            .Where(id => !string.IsNullOrWhiteSpace(id))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        for (var index = 1; index < documents.Count; index++)
        {
            using var stream = new MemoryStream(documents[index], writable: false);
            using var source = WordprocessingDocument.Open(stream, false);
            var sourceStyles = source.MainDocumentPart?.StyleDefinitionsPart?.Styles;
            if (sourceStyles == null)
                continue;

            foreach (var style in sourceStyles.Elements<Style>())
            {
                var id = style.StyleId?.Value;
                if (string.IsNullOrWhiteSpace(id) || !known.Add(id))
                    continue;
                destStyles.AppendChild(style.CloneNode(true));
            }
        }

        destStyles.Save();
    }

    private static void EnsureNumbering(MainDocumentPart destMain, IReadOnlyList<byte[]> documents)
    {
        if (destMain.NumberingDefinitionsPart != null)
            return;

        for (var index = 1; index < documents.Count; index++)
        {
            using var stream = new MemoryStream(documents[index], writable: false);
            using var source = WordprocessingDocument.Open(stream, false);
            var sourceNumbering = source.MainDocumentPart?.NumberingDefinitionsPart;
            if (sourceNumbering?.Numbering == null)
                continue;

            var destNumbering = destMain.AddNewPart<NumberingDefinitionsPart>();
            destNumbering.Numbering = (Numbering)sourceNumbering.Numbering.CloneNode(true);
            destNumbering.Numbering.Save();
            return;
        }
    }

    private static void RemapRelationships(
        OpenXmlPart destPart,
        OpenXmlPart sourcePart,
        OpenXmlElement root,
        Dictionary<string, string> cache)
    {
        foreach (var element in root.Descendants().Prepend(root))
        {
            foreach (var attribute in element.GetAttributes())
            {
                if (!string.Equals(attribute.NamespaceUri, RelationshipsNamespace, StringComparison.Ordinal))
                    continue;
                if (attribute.LocalName is not ("id" or "embed" or "link"))
                    continue;
                if (string.IsNullOrWhiteSpace(attribute.Value))
                    continue;

                var mapped = MapRelationship(destPart, sourcePart, attribute.Value, cache);
                element.SetAttribute(new OpenXmlAttribute(
                    attribute.Prefix,
                    attribute.LocalName,
                    attribute.NamespaceUri,
                    mapped));
            }
        }
    }

    private static string MapRelationship(
        OpenXmlPart destPart,
        OpenXmlPart sourcePart,
        string oldId,
        Dictionary<string, string> cache)
    {
        var cacheKey = sourcePart.Uri + "|" + oldId;
        if (cache.TryGetValue(cacheKey, out var existing))
            return existing;

        var hyperlink = sourcePart.HyperlinkRelationships.FirstOrDefault(rel => rel.Id == oldId);
        if (hyperlink != null)
        {
            var added = destPart.AddHyperlinkRelationship(hyperlink.Uri, hyperlink.IsExternal);
            cache[cacheKey] = added.Id;
            return added.Id;
        }

        OpenXmlPart? sourceRelated = null;
        try
        {
            sourceRelated = sourcePart.GetPartById(oldId);
        }
        catch (ArgumentOutOfRangeException)
        {
            sourceRelated = null;
        }

        if (sourceRelated == null)
        {
            cache[cacheKey] = oldId;
            return oldId;
        }
        OpenXmlPart destRelated;
        if (sourceRelated is ImagePart sourceImage)
        {
            var destImage = destPart.AddNewPart<ImagePart>(sourceImage.ContentType);
            using (var sourceBytes = sourceImage.GetStream(FileMode.Open, FileAccess.Read))
                destImage.FeedData(sourceBytes);
            destRelated = destImage;
        }
        else if (sourceRelated is HeaderPart sourceHeader)
        {
            var destHeader = destPart.AddNewPart<HeaderPart>();
            destHeader.Header = sourceHeader.Header != null
                ? (Header)sourceHeader.Header.CloneNode(true)
                : new Header();
            RemapRelationships(destHeader, sourceHeader, destHeader.Header, cache);
            destHeader.Header.Save();
            destRelated = destHeader;
        }
        else if (sourceRelated is FooterPart sourceFooter)
        {
            var destFooter = destPart.AddNewPart<FooterPart>();
            destFooter.Footer = sourceFooter.Footer != null
                ? (Footer)sourceFooter.Footer.CloneNode(true)
                : new Footer();
            RemapRelationships(destFooter, sourceFooter, destFooter.Footer, cache);
            destFooter.Footer.Save();
            destRelated = destFooter;
        }
        else
        {
            cache[cacheKey] = oldId;
            return oldId;
        }

        var newId = destPart.GetIdOfPart(destRelated);
        cache[cacheKey] = newId;
        return newId;
    }

    private static int NextBookmarkId(MainDocumentPart mainPart)
    {
        var max = 0;
        foreach (var start in mainPart.Document!.Descendants<BookmarkStart>())
        {
            if (int.TryParse(start.Id?.Value, out var id) && id > max)
                max = id;
        }

        return max + 1;
    }

    private static void ShiftBookmarkIds(OpenXmlElement root, int offset)
    {
        if (offset <= 0)
            return;

        foreach (var start in root.Descendants<BookmarkStart>().Prepend(root as BookmarkStart).Where(item => item != null))
        {
            if (int.TryParse(start!.Id?.Value, out var id))
                start.Id = (id + offset).ToString();
        }

        foreach (var end in root.Descendants<BookmarkEnd>().Prepend(root as BookmarkEnd).Where(item => item != null))
        {
            if (int.TryParse(end!.Id?.Value, out var id))
                end.Id = (id + offset).ToString();
        }
    }

    private static void UniquifyDrawingIds(MainDocumentPart mainPart)
    {
        uint next = 1;
        foreach (var properties in mainPart.Document!.Descendants<DW.DocProperties>())
        {
            properties.Id = next;
            next++;
        }
    }
}