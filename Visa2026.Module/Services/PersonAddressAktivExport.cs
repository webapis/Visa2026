using System.Globalization;
using ClosedXML.Excel;
using Visa2026.Module.BusinessObjects;
using Visa2026.Module.Services.ExcelReports;

namespace Visa2026.Module.Services;

/// <summary>
/// Company aktiv personeller / aktiv aile üyeleri workbook for the address lists.
/// One download writes both sheets. Tab, search, and column filters apply to employees and family members.
/// NOT is Yurt Dışında, in yellow, when the last country movement is Leave.
/// </summary>
public static class PersonAddressAktivExport
{
    public const string ContentType =
        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    public const string AbroadNote = "Yurt Dışında";

    public static readonly string[] Headers =
    [
        "S.No",
        "Adı Soyadı",
        "Doğum Tarihi",
        "Mevcut Pasaport No",
        "Mevcut Görevi",
        "Vize Süresi",
        "Çalışma İzni bitiş tarihi",
        "Vize Numarası",
        "Vize bitiş tarihi",
        "Vize bitimine kalan süre",
        "Mevcut Adresi",
        "NOT",
    ];

    public static string SheetName(bool familyMembers) =>
        familyMembers ? "aktiv aile üyeleri" : "aktiv personeller";

    public static string FileName() =>
        "aktiv personeller " + DateTime.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + ".xlsx";

    public static string ButtonLabel()
    {
        var name = CultureInfo.CurrentUICulture.Name ?? string.Empty;
        if (name.StartsWith("tr", StringComparison.OrdinalIgnoreCase))
            return "Excel indir";
        if (name.StartsWith("tk", StringComparison.OrdinalIgnoreCase))
            return "Excel ýükle";
        if (name.StartsWith("ru", StringComparison.OrdinalIgnoreCase))
            return "Скачать Excel";
        return "Download Excel";
    }

    public static string BusyLabel()
    {
        var name = CultureInfo.CurrentUICulture.Name ?? string.Empty;
        if (name.StartsWith("tr", StringComparison.OrdinalIgnoreCase))
            return "Excel hazırlanıyor…";
        if (name.StartsWith("tk", StringComparison.OrdinalIgnoreCase))
            return "Excel taýýarlanýar…";
        if (name.StartsWith("ru", StringComparison.OrdinalIgnoreCase))
            return "Подготовка Excel…";
        return "Preparing Excel…";
    }

    public static byte[] BuildBoth(IEnumerable<Person>? employees, IEnumerable<Person>? familyMembers) =>
        BuildWorkbook(FromPeople(employees), FromPeople(familyMembers));

    public static IReadOnlyList<PersonAddressAktivExportRow> FromPeople(IEnumerable<Person>? people)
    {
        var ordered = (people ?? Array.Empty<Person>())
            .Where(person => person != null)
            .OrderBy(SortVisaEnd)
            .ThenBy(person => person.FullName, StringComparer.CurrentCultureIgnoreCase)
            .ToList();

        var rows = new List<PersonAddressAktivExportRow>(ordered.Count);
        for (var index = 0; index < ordered.Count; index++)
            rows.Add(FromPerson(ordered[index], index + 1));
        return rows;
    }

    public static PersonAddressAktivExportRow FromPerson(Person person, int serial)
    {
        ArgumentNullException.ThrowIfNull(person);
        var abroad = person.LastTravelMovement == MovementType.Exit;
        return new PersonAddressAktivExportRow
        {
            Serial = serial,
            FullName = person.FullName?.Trim() ?? string.Empty,
            BirthDate = FormatDay(person.DateOfBirth),
            PassportNumber = PersonAddressListColumns.PassportNumber(person),
            Position = PersonAddressListColumns.Position(person),
            VisaDuration = PersonAddressListColumns.VisaDuration(person),
            WorkPermitEnd = PersonAddressListColumns.WorkPermitEnd(person),
            VisaNumber = PersonAddressListColumns.VisaNumber(person),
            VisaEnd = PersonAddressListColumns.VisaEnd(person),
            DaysRemaining = PersonAddressListColumns.VisaDaysRemaining(person),
            Address = person.Address1Text?.Trim() ?? string.Empty,
            Note = abroad ? AbroadNote : string.Empty,
            Abroad = abroad,
        };
    }

    public static byte[] Build(IReadOnlyList<PersonAddressAktivExportRow> rows, bool familyMembers) =>
        familyMembers
            ? BuildWorkbook(Array.Empty<PersonAddressAktivExportRow>(), rows)
            : BuildWorkbook(rows, Array.Empty<PersonAddressAktivExportRow>());

    private static byte[] BuildWorkbook(
        IReadOnlyList<PersonAddressAktivExportRow>? employees,
        IReadOnlyList<PersonAddressAktivExportRow>? familyMembers)
    {
        using var workbook = new XLWorkbook();
        workbook.Style.Font.FontName = "Times New Roman";
        workbook.Style.Font.FontSize = 11;

        WriteSheet(workbook, employees ?? Array.Empty<PersonAddressAktivExportRow>(), familyMembers: false);
        WriteSheet(workbook, familyMembers ?? Array.Empty<PersonAddressAktivExportRow>(), familyMembers: true);

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    private static void WriteSheet(
        XLWorkbook workbook,
        IReadOnlyList<PersonAddressAktivExportRow> rows,
        bool familyMembers)
    {
        var sheet = workbook.Worksheets.Add(SheetName(familyMembers));
        var columnCount = Headers.Length;
        for (var column = 0; column < columnCount; column++)
        {
            var cell = sheet.Cell(1, column + 1);
            cell.Value = Headers[column];
            cell.Style.Font.Bold = true;
            cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#D9D9D9");
            cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            cell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
            cell.Style.Alignment.WrapText = true;
            cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        }

        for (var index = 0; index < rows.Count; index++)
        {
            var row = rows[index];
            var excelRow = index + 2;
            Write(sheet, excelRow, 1, row.Serial);
            Write(sheet, excelRow, 2, row.FullName);
            Write(sheet, excelRow, 3, row.BirthDate);
            Write(sheet, excelRow, 4, row.PassportNumber);
            Write(sheet, excelRow, 5, row.Position);
            Write(sheet, excelRow, 6, row.VisaDuration);
            Write(sheet, excelRow, 7, row.WorkPermitEnd);
            Write(sheet, excelRow, 8, row.VisaNumber);
            Write(sheet, excelRow, 9, row.VisaEnd);
            WriteDays(sheet, excelRow, 10, row.DaysRemaining);
            Write(sheet, excelRow, 11, row.Address);
            Write(sheet, excelRow, 12, row.Note);
            if (row.Abroad)
                sheet.Cell(excelRow, 12).Style.Fill.BackgroundColor = XLColor.Yellow;
        }

        var lastRow = Math.Max(1, rows.Count + 1);
        sheet.SheetView.FreezeRows(1);
        sheet.Range(1, 1, lastRow, columnCount).SetAutoFilter();

        ExcelListSheetFit.ApplyListFontSizes(sheet);
        ExcelListSheetFit.Apply(sheet);
        ExcelListSheetFit.ApplyPrintFit(sheet);
        ExcelListSheetFit.RepeatHeaderRows(sheet, 2);
    }

    private static void Write(IXLWorksheet sheet, int row, int column, string? value)
    {
        var cell = sheet.Cell(row, column);
        cell.Value = value ?? string.Empty;
        StyleData(cell);
    }

    private static void Write(IXLWorksheet sheet, int row, int column, int value)
    {
        var cell = sheet.Cell(row, column);
        cell.Value = value;
        StyleData(cell);
        cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
    }

    private static void WriteDays(IXLWorksheet sheet, int row, int column, string? value)
    {
        var cell = sheet.Cell(row, column);
        if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var days))
            cell.Value = days;
        else
            cell.Value = value ?? string.Empty;
        StyleData(cell);
        cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
    }

    private static void StyleData(IXLCell cell)
    {
        cell.Style.Alignment.WrapText = true;
        cell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
    }

    private static DateTime SortVisaEnd(Person person)
    {
        var end = PersonCurrentItems.GetCurrentVisa(person)?.ExpirationDate;
        if (end is { } value && value.Year > 1900)
            return value.Date;
        return DateTime.MaxValue;
    }

    private static string FormatDay(DateTime date) =>
        date.Year <= 1900 ? string.Empty : date.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture);
}

public sealed class PersonAddressAktivExportRow
{
    public int Serial { get; init; }
    public string FullName { get; init; } = string.Empty;
    public string BirthDate { get; init; } = string.Empty;
    public string PassportNumber { get; init; } = string.Empty;
    public string Position { get; init; } = string.Empty;
    public string VisaDuration { get; init; } = string.Empty;
    public string WorkPermitEnd { get; init; } = string.Empty;
    public string VisaNumber { get; init; } = string.Empty;
    public string VisaEnd { get; init; } = string.Empty;
    public string DaysRemaining { get; init; } = string.Empty;
    public string Address { get; init; } = string.Empty;
    public string Note { get; init; } = string.Empty;
    public bool Abroad { get; init; }
}