using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Threading.Tasks;
using DevExpress.Spreadsheet;
using DevExpress.XtraPrinting;
using DevExpress.XtraRichEdit;
using Visa2026.Module.Services;

namespace Visa2026.Module.Services.WordReports;

/// <summary>Converts generated Resminamalar Word/Excel bytes to PDF via DevExpress Office File API for in-app preview.</summary>
public sealed class ApplicationWordReportOfficePreviewPdfConverter
{
    public byte[]? TryConvertToPdf(byte[] officeContent, string fileName)
    {
        if (officeContent == null || officeContent.Length == 0 || string.IsNullOrWhiteSpace(fileName))
            return null;

        // LibreOffice (Docker runtime image) converts by extension. DevExpress on a workstation
        // sniffs the zip, so the same Excel bytes named .docx preview correctly only off Docker.
        fileName = AlignDownloadFileName(fileName, officeContent);

        // Nested catalog filename bugs used to label Excel bytes as .docx. ZIP parts win over
        // the extension so Preview still uses Spreadsheet ExportToPdf.
        if (LooksLikeOpenXmlExcel(officeContent))
            return ConvertExcelPreferringLibreOffice(officeContent, fileName);
        if (LooksLikeOpenXmlWord(officeContent))
            return ConvertPreferringLibreOffice(officeContent, fileName, ConvertWordToPdf);

        return Path.GetExtension(fileName).ToLowerInvariant() switch
        {
            ".docx" => ConvertPreferringLibreOffice(officeContent, fileName, ConvertWordToPdf),
            ".xlsx" or ".xlsm" => ConvertExcelPreferringLibreOffice(officeContent, fileName),
            _ => null
        };
    }

    internal static bool LooksLikeOpenXmlExcel(byte[] content) =>
        OpenXmlPackageHasEntryPrefix(content, "xl/");

    internal static bool LooksLikeOpenXmlWord(byte[] content) =>
        OpenXmlPackageHasEntryPrefix(content, "word/");

    /// <summary>Download and LibreOffice need an extension that matches the package, not the catalog label.</summary>
    internal static string AlignDownloadFileName(string fileName, byte[] content)
    {
        if (string.IsNullOrWhiteSpace(fileName) || content == null || content.Length == 0)
            return fileName ?? string.Empty;

        if (LooksLikeOpenXmlExcel(content))
            return WithExtension(fileName, ".xlsx");
        if (LooksLikeOpenXmlWord(content))
            return WithExtension(fileName, ".docx");
        return fileName;
    }

    private static string WithExtension(string fileName, string extension)
    {
        if (Path.GetExtension(fileName).Equals(extension, StringComparison.OrdinalIgnoreCase))
            return fileName;

        var stem = Path.GetFileNameWithoutExtension(fileName);
        if (string.IsNullOrWhiteSpace(stem))
            stem = "report";
        return stem + extension;
    }

    private static bool OpenXmlPackageHasEntryPrefix(byte[] content, string prefix)
    {
        if (content == null || content.Length < 4)
            return false;

        try
        {
            using var input = new MemoryStream(content, writable: false);
            using var zip = new ZipArchive(input, ZipArchiveMode.Read, leaveOpen: true);
            return zip.Entries.Any(entry =>
                entry.FullName.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
        }
        catch (InvalidDataException)
        {
            return false;
        }
        catch (IOException)
        {
            return false;
        }
    }

    /// <summary>
    /// Excel preview uses LibreOffice wherever <c>soffice</c> is installed, including local F5,
    /// so the PDF matches Docker. DevExpress Spreadsheet is the fallback when LibreOffice is absent.
    /// </summary>
    private static byte[]? ConvertExcelPreferringLibreOffice(byte[] officeContent, string fileName)
    {
        if (LibreOfficePreviewPdfConverter.IsAvailable())
        {
            var fromLibreOffice = TryLibreOfficePreparedExcel(officeContent, fileName);
            if (fromLibreOffice != null && fromLibreOffice.Length > 0)
                return fromLibreOffice;
        }

        return ConvertExcelToPdf(officeContent);
    }

    private static byte[]? TryLibreOfficePreparedExcel(byte[] officeContent, string fileName)
    {
        var prepared = SavePreparedExcel(officeContent) ?? officeContent;
        prepared = ExcelPreviewEvaluationNotice.RemoveInjectedSheet(prepared);
        // Linux DevExpress save pins automatic rows to the default height. Restore those
        // rows so LibreOffice can grow them to the wrapped text.
        prepared = ExcelPreviewPageLayout.RestoreAutomaticRowHeights(officeContent, prepared);
        // ClosedXML A4 + FitToPages(1,0) + print area — LibreOffice ignores DevExpress-only setup.
        prepared = ExcelPreviewPageLayout.PersistForLibreOffice(prepared);
        return LibreOfficePreviewPdfConverter.TryConvertToPdf(
            prepared,
            AlignDownloadFileName(fileName, prepared));
    }

    private static bool IsCleanPreviewPdf(byte[]? pdf) =>
        pdf != null && pdf.Length > 0 && !OfficePreviewEvaluationStamp.ContainsStamp(pdf);

    private static byte[]? ConvertPreferringLibreOffice(
        byte[] officeContent,
        string fileName,
        Func<byte[], byte[]?> convertWithOfficeFileApi)
    {
        if (LibreOfficePreviewPdfConverter.IsAvailable())
        {
            var fromLibreOffice = LibreOfficePreviewPdfConverter.TryConvertToPdf(officeContent, fileName);
            if (fromLibreOffice != null && fromLibreOffice.Length > 0)
                return fromLibreOffice;
        }

        var fromOfficeFileApi = convertWithOfficeFileApi(officeContent);
        if (fromOfficeFileApi != null
            && OfficePreviewEvaluationStamp.ContainsStamp(fromOfficeFileApi)
            && LibreOfficePreviewPdfConverter.IsAvailable())
        {
            var retry = LibreOfficePreviewPdfConverter.TryConvertToPdf(officeContent, fileName);
            if (retry != null && retry.Length > 0)
                return retry;
        }

        return fromOfficeFileApi;
    }

    private static byte[]? ConvertWordToPdf(byte[] content)
    {
        using var input = new MemoryStream(content, writable: false);
        using var server = new RichEditDocumentServer();
        server.LoadDocument(input, DevExpress.XtraRichEdit.DocumentFormat.OpenXml);
        server.Options.Printing.EnablePageBackgroundOnPrint = true;

        using var output = new MemoryStream();
        server.ExportToPdf(output);
        return ToByteArray(output);
    }

    private static byte[]? ConvertExcelToPdf(byte[] content)
    {
        using var workbook = OpenPreparedExcel(content);
        if (workbook == null)
            return null;

        var worksheet = workbook.Worksheets[0];
        using var output = new MemoryStream();
        workbook.ExportToPdf(output, new PdfExportOptions(), worksheet.Name);
        return ToByteArray(output);
    }

    /// <summary>Same print area and page fit as <see cref="ConvertExcelToPdf"/>, saved for the LibreOffice fallback.</summary>
    private static byte[]? SavePreparedExcel(byte[] content)
    {
        using var workbook = OpenPreparedExcel(content);
        if (workbook == null)
            return null;

        using var output = new MemoryStream();
        workbook.SaveDocument(output, DevExpress.Spreadsheet.DocumentFormat.Xlsx);
        return ToByteArray(output);
    }

    private static Workbook? OpenPreparedExcel(byte[] content)
    {
        using var input = new MemoryStream(content, writable: false);
        var workbook = new Workbook();
        try
        {
            workbook.LoadDocument(input);
            workbook.CalculateFull();
        }
        catch
        {
            workbook.Dispose();
            throw;
        }

        if (workbook.Worksheets.Count == 0)
        {
            workbook.Dispose();
            return null;
        }

        // Match merge + yellow-mark scan: preview only the first worksheet. Drop extras so
        // DevExpress does not emit blank leading pages from unused sheets.
        while (workbook.Worksheets.Count > 1)
            workbook.Worksheets.RemoveAt(workbook.Worksheets.Count - 1);

        var worksheet = workbook.Worksheets[0];
        workbook.Worksheets.ActiveWorksheet = worksheet;

        // Officer sanaw files often keep a stale Print_Area (empty col A after insert, or a
        // blank extra sheet). Each print area becomes its own PDF page — first page looks empty.
        // ApplyToWorksheet prints the used cells on the page and leaves column widths and row
        // heights as they are in the workbook, so preview matches the Excel file.
        worksheet.ClearPrintRange();
        ExcelPreviewPageLayout.ApplyToWorksheet(worksheet);
        return workbook;
    }

    /// <summary>Workbook bytes after the same print setup preview uses, for layout checks.</summary>
    internal static byte[]? PrepareWorkbookForPreview(byte[] content)
    {
        using var workbook = OpenPreparedExcel(content);
        if (workbook == null)
            return null;

        using var output = new MemoryStream();
        workbook.SaveDocument(output, DevExpress.Spreadsheet.DocumentFormat.Xlsx);
        return ToByteArray(output);
    }

    private static byte[]? ToByteArray(MemoryStream stream)
    {
        if (stream.Length == 0)
            return null;

        return stream.ToArray();
    }

    /// <summary>Converts each office file to PDF and merges pages in order (multi-item per-person preview).</summary>
    public byte[]? TryConvertManyToMergedPdf(IReadOnlyList<(byte[] Content, string FileName)> officeFiles)
    {
        if (officeFiles == null || officeFiles.Count == 0)
            return null;

        if (officeFiles.Count == 1)
            return TryConvertToPdf(officeFiles[0].Content, officeFiles[0].FileName);

        var pdfs = new byte[officeFiles.Count][];
        Parallel.For(0, officeFiles.Count, index =>
        {
            var (content, fileName) = officeFiles[index];
            pdfs[index] = TryConvertToPdf(content, fileName) ?? Array.Empty<byte>();
        });

        var pdfStreams = new List<MemoryStream>(officeFiles.Count);
        try
        {
            foreach (var pdf in pdfs)
            {
                if (pdf == null || pdf.Length == 0)
                    return null;

                pdfStreams.Add(new MemoryStream(pdf, writable: false));
            }

            using var merged = new MemoryStream();
            SupportingDocumentsPdfSharpHelper.MergePdfStreams(pdfStreams, merged);
            return ToByteArray(merged);
        }
        finally
        {
            foreach (var stream in pdfStreams)
                stream.Dispose();
        }
    }
}

public sealed class ApplicationWordReportPackagePreviewBundle
{
    public required IReadOnlyList<ApplicationWordReportGeneratedFile> Originals { get; init; }

    /// <summary>
    /// Template-level Word/Excel name. Open in Word uses this when several per-person
    /// files are joined into one document. Preview download still uses <see cref="Originals"/>.
    /// </summary>
    public string? CatalogOutputFileName { get; init; }

    public ApplicationWordReportGeneratedFile Original => Originals[0];

    public byte[]? PdfContent { get; init; }

    public string PdfFileName
    {
        get
        {
            if (Originals.Count > 1)
                return "report-preview.pdf";

            return string.IsNullOrWhiteSpace(Original.FileName)
                ? "report-preview.pdf"
                : Path.ChangeExtension(Original.FileName, ".pdf");
        }
    }

    /// <summary>
    /// Appends <c>_dd.MM.yyyy_HH-mm-ss</c> before the extension when downloading a Word or Excel
    /// file from report preview, so it never collides with an open template file of the same name.
    /// </summary>
    public static string BuildTimestampedOfficeDownloadFileName(string? fileName, DateTime? timestamp = null)
    {
        var candidate = string.IsNullOrWhiteSpace(fileName) ? "report.docx" : fileName.Trim();
        var sanitized = ZipEntryFileNameSanitizer.Sanitize(candidate, maxLength: 240);
        var ext = Path.GetExtension(sanitized);
        var baseName = Path.GetFileNameWithoutExtension(sanitized).TrimEnd('_', ' ');
        if (string.IsNullOrWhiteSpace(baseName))
            baseName = "report";

        var stamp = (timestamp ?? DateTime.Now).ToString("dd.MM.yyyy_HH-mm-ss", CultureInfo.InvariantCulture);
        var suffix = "_" + stamp + ext;

        const int maxLength = 120;
        var maxBase = Math.Max(8, maxLength - suffix.Length);
        if (baseName.Length > maxBase)
            baseName = baseName[..maxBase].TrimEnd('_', ' ');
        if (string.IsNullOrWhiteSpace(baseName))
            baseName = "report";

        return baseName + suffix;
    }
}
