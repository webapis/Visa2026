#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace Visa2026.Module.Services.ExcelReports;

/// <summary>
/// ClosedXML saves the rows to repeat at the top as <c>Sheet!1:3</c>. LibreOffice, which draws the preview,
/// ignores that form and prints the header on the first page only. Excel itself writes <c>Sheet!$1:$3</c>.
/// </summary>
internal static class ExcelPrintTitles
{
    private static readonly Regex RelativeSpan = new(@"!(\w+):(\w+)", RegexOptions.Compiled);

    /// <summary>Call on the bytes after every ClosedXML save. A later ClosedXML save undoes it.</summary>
    internal static byte[] MakeAbsolute(byte[] xlsx) =>
        EditWorkbook(xlsx, static document =>
        {
            var changed = false;
            foreach (var name in PrintTitles(document))
            {
                var absolute = RelativeSpan.Replace(name.Value, "!$$$1:$$$2");
                if (absolute == name.Value)
                    continue;

                name.Value = absolute;
                changed = true;
            }

            return changed;
        });

    /// <summary>
    /// The list sheet repeats no rows. ClosedXML can change the rows to repeat but cannot clear them,
    /// including rows an officer saved in the template.
    /// </summary>
    internal static byte[] RemoveFromFirstSheet(byte[] xlsx) =>
        EditWorkbook(xlsx, static document =>
        {
            var names = PrintTitles(document)
                .Where(static name => (string?)name.Attribute("localSheetId") is null or "0")
                .ToList();
            foreach (var name in names)
            {
                var parent = name.Parent;
                name.Remove();
                if (parent is { HasElements: false })
                    parent.Remove();
            }

            return names.Count > 0;
        });

    private static IEnumerable<XElement> PrintTitles(XDocument document) =>
        document.Descendants()
            .Where(static node => node.Name.LocalName == "definedName"
                && (string?)node.Attribute("name") == "_xlnm.Print_Titles");

    private static byte[] EditWorkbook(byte[] xlsx, Func<XDocument, bool> edit)
    {
        ArgumentNullException.ThrowIfNull(xlsx);

        using var buffer = new MemoryStream();
        buffer.Write(xlsx, 0, xlsx.Length);
        buffer.Position = 0;

        using (var zip = new ZipArchive(buffer, ZipArchiveMode.Update, leaveOpen: true))
        {
            var entry = zip.GetEntry("xl/workbook.xml");
            if (entry == null)
                return xlsx;

            XDocument document;
            using (var stream = entry.Open())
                document = XDocument.Load(stream);

            if (!edit(document))
                return xlsx;

            entry.Delete();
            using var output = zip.CreateEntry("xl/workbook.xml").Open();
            document.Save(output);
        }

        return buffer.ToArray();
    }
}
