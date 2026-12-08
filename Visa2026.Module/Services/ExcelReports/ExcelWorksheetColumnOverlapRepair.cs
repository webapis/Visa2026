using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Xml;
using System.Xml.Linq;

namespace Visa2026.Module.Services.ExcelReports;

/// <summary>
/// Some officer workbooks define a column twice (a wide <c>col</c> range, then a narrower one
/// for a column inside that range). ClosedXML loads them, then <c>SaveAs</c> throws
/// "An item with the same key has already been added." Preview shows that as a failed report.
/// </summary>
public static class ExcelWorksheetColumnOverlapRepair
{
    private static readonly XNamespace SpreadsheetNs =
        "http://schemas.openxmlformats.org/spreadsheetml/2006/main";

    public static byte[] Repair(byte[] content)
    {
        if (content == null || content.Length < 4)
            return content ?? Array.Empty<byte>();

        try
        {
            using var input = new MemoryStream(content, writable: false);
            using var zip = new ZipArchive(input, ZipArchiveMode.Read, leaveOpen: true);
            var replacements = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);
            foreach (var entry in zip.Entries)
            {
                if (!IsWorksheetPart(entry.FullName))
                    continue;

                var original = ReadEntry(entry);
                var repaired = RepairSheetXml(original);
                if (repaired != null)
                    replacements[entry.FullName] = repaired;
            }

            if (replacements.Count == 0)
                return content;

            using var output = new MemoryStream();
            using (var outZip = new ZipArchive(output, ZipArchiveMode.Create, leaveOpen: true))
            {
                foreach (var entry in zip.Entries)
                {
                    var created = outZip.CreateEntry(entry.FullName, CompressionLevel.Optimal);
                    using var target = created.Open();
                    if (replacements.TryGetValue(entry.FullName, out var bytes))
                        target.Write(bytes, 0, bytes.Length);
                    else
                    {
                        using var source = entry.Open();
                        source.CopyTo(target);
                    }
                }
            }

            return output.ToArray();
        }
        catch (InvalidDataException)
        {
            return content;
        }
        catch (IOException)
        {
            return content;
        }
        catch (XmlException)
        {
            return content;
        }
    }

    private static bool IsWorksheetPart(string fullName) =>
        fullName.StartsWith("xl/worksheets/sheet", StringComparison.OrdinalIgnoreCase)
        && fullName.EndsWith(".xml", StringComparison.OrdinalIgnoreCase);

    private static byte[] ReadEntry(ZipArchiveEntry entry)
    {
        using var source = entry.Open();
        using var buffer = new MemoryStream();
        source.CopyTo(buffer);
        return buffer.ToArray();
    }

    private static byte[]? RepairSheetXml(byte[] xmlBytes)
    {
        var document = XDocument.Load(new MemoryStream(xmlBytes));
        var cols = document.Root?.Element(SpreadsheetNs + "cols");
        if (cols == null)
            return null;

        var parsed = new List<ColSpan>();
        foreach (var element in cols.Elements(SpreadsheetNs + "col"))
        {
            if (!TryReadSpan(element, out var min, out var max))
                return null;

            parsed.Add(new ColSpan(min, max, element, parsed.Count));
        }

        if (!Overlaps(parsed))
            return null;

        var high = parsed.Max(span => span.Max);
        cols.RemoveNodes();
        for (var index = 1; index <= high; index++)
        {
            var covering = parsed.Where(span => span.Min <= index && span.Max >= index).ToList();
            if (covering.Count == 0)
                continue;

            var winner = covering
                .OrderBy(span => span.Max - span.Min)
                .ThenByDescending(span => span.Order)
                .First();
            var copy = new XElement(winner.Element);
            copy.SetAttributeValue("min", index);
            copy.SetAttributeValue("max", index);
            cols.Add(copy);
        }

        using var output = new MemoryStream();
        document.Save(output);
        return output.ToArray();
    }

    private static bool TryReadSpan(XElement element, out int min, out int max)
    {
        min = 0;
        max = 0;
        var minText = element.Attribute("min")?.Value;
        var maxText = element.Attribute("max")?.Value;
        if (!int.TryParse(minText, out min) || min < 1)
            return false;

        if (string.IsNullOrEmpty(maxText))
            max = min;
        else if (!int.TryParse(maxText, out max) || max < min)
            return false;

        return true;
    }

    private static bool Overlaps(IReadOnlyList<ColSpan> spans)
    {
        for (var i = 0; i < spans.Count; i++)
        {
            for (var j = i + 1; j < spans.Count; j++)
            {
                if (spans[i].Min <= spans[j].Max && spans[j].Min <= spans[i].Max)
                    return true;
            }
        }

        return false;
    }

    private sealed class ColSpan
    {
        public ColSpan(int min, int max, XElement element, int order)
        {
            Min = min;
            Max = max;
            Element = element;
            Order = order;
        }

        public int Min { get; }

        public int Max { get; }

        public XElement Element { get; }

        public int Order { get; }
    }
}
