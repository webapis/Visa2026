#nullable enable

using System.Text.RegularExpressions;
using ClosedXML.Excel;
using Visa2026.Module.BusinessObjects;
using Visa2026.Module.Services.TemplateAuthoring;
using Visa2026.Module.Services.TemplateConvert;
using Visa2026.Module.Services.UserReports;

namespace Visa2026.Module.Services.ExcelReports;

/// <summary>
/// The visa cancellation list prints a short purpose of arrival, so <c>Gelmeginiň maksady</c>
/// stays narrower than on the Gurluşyk lists and the address column takes part of that room.
/// Both widths come from the officer's sample. Column 0 means the list has no such column.
/// </summary>
internal readonly record struct CancelVisaListColumns(int PurposeColumn, int AddressColumn)
{
    internal const double PurposeWidth = 28;

    internal const double AddressWidth = 32;

    private static readonly Regex PurposeHeader = new(
        @"gelmegin?(in)?maksad",
        RegexOptions.CultureInvariant | RegexOptions.Compiled);

    private static readonly Regex AddressHeader = new(
        @"turkmenistanda(ky)?(yasayan)?salgy",
        RegexOptions.CultureInvariant | RegexOptions.Compiled);

    // Cyrillic С and О look the same as Latin C and O in a typed header.
    private static readonly Regex CoNumberHeader = new(
        @"^[cс][oо0](belg[ei]si|№|no|nomeri)?$",
        RegexOptions.CultureInvariant | RegexOptions.Compiled);

    /// <summary>
    /// A saved list that still holds a typed sample number under <c>CO-belgesi</c> prints
    /// each person's own CO number. A cell that already has a placeholder stays.
    /// </summary>
    public static void FillTypedCoNumber(ApplicationProfileInstance? application, IXLWorksheet worksheet, int dataRow)
    {
        if (dataRow < 2 || !CancelVisaListPrompt.Applies(application?.ApplicationProfile))
            return;

        var lastColumn = worksheet.LastColumnUsed()?.ColumnNumber() ?? 0;
        var column = FindByHeader(worksheet, dataRow, lastColumn, CoNumberHeader);
        if (column == 0)
            return;

        var cell = worksheet.Cell(dataRow, column);
        var text = cell.GetString();
        var typed = text.Replace("{{#ds.rows}}", string.Empty).Replace("{{/ds.rows}}", string.Empty).Trim();
        if (typed.Length == 0 || typed.Contains("{{", StringComparison.Ordinal) || !typed.Any(char.IsDigit))
            return;

        cell.Value = text.Replace(typed, "{{.VCON}}");
    }

    /// <summary>Finds the columns before the merge replaces the placeholders. Null for any other profile.</summary>
    public static CancelVisaListColumns? Find(
        ApplicationProfileInstance? application,
        IXLWorksheet worksheet,
        int dataRow)
    {
        if (!CancelVisaListPrompt.Applies(application?.ApplicationProfile))
            return null;

        var lastColumn = worksheet.LastColumnUsed()?.ColumnNumber() ?? 0;
        var purpose = FindByPlaceholder(worksheet, dataRow, lastColumn, IsPurpose)
            ?? FindByHeader(worksheet, dataRow, lastColumn, PurposeHeader);
        if (purpose == 0)
            return new CancelVisaListColumns(0, 0);

        var address = FindByPlaceholder(worksheet, dataRow, lastColumn, IsAddress)
            ?? FindByHeader(worksheet, dataRow, lastColumn, AddressHeader);
        return new CancelVisaListColumns(purpose, address == purpose ? 0 : address);
    }

    /// <summary>A word longer than the fixed width still widens the column, so no word is split.</summary>
    public void ApplyWidths(IXLWorksheet worksheet)
    {
        Widen(worksheet, PurposeColumn, PurposeWidth);
        Widen(worksheet, AddressColumn, AddressWidth);
    }

    private static void Widen(IXLWorksheet worksheet, int column, double width)
    {
        if (column > 0 && worksheet.Column(column).Width < width)
            worksheet.Column(column).Width = width;
    }

    private static bool IsPurpose(string path) =>
        Is(path, nameof(ApplicationRosterMergeLine.Registration_GelmeginMaksadyTm))
        || Is(path, nameof(ApplicationRosterMergeLine.WorkDuty_Description));

    private static bool IsAddress(string path) =>
        Is(path, nameof(ApplicationRosterMergeLine.Address_FullAddress))
        || Is(path, nameof(ApplicationRosterMergeLine.Address1_FullAddress))
        || Is(path, nameof(ApplicationRosterMergeLine.Address2_FullAddress));

    private static bool Is(string path, string property) =>
        string.Equals(path, property, StringComparison.OrdinalIgnoreCase);

    private static int? FindByPlaceholder(IXLWorksheet worksheet, int dataRow, int lastColumn, Func<string, bool> match)
    {
        if (dataRow < 1)
            return null;

        for (var column = 1; column <= lastColumn; column++)
        {
            foreach (Match token in UserReportPlaceholderPatterns.PlaceholderRegex.Matches(worksheet.Cell(dataRow, column).GetString()))
            {
                var key = UserReportMergeDataHelper.StripDocxModelPrefix(token.Groups[1].Value.Trim().TrimStart('.'));
                if (key.StartsWith("rows.", StringComparison.OrdinalIgnoreCase))
                    key = key[5..];
                if (match(UserReportPlaceholderAliasRegistry.ResolveCanonicalPropertyPath(key)))
                    return column;
            }
        }

        return null;
    }

    private static int FindByHeader(IXLWorksheet worksheet, int dataRow, int lastColumn, Regex header)
    {
        for (var row = dataRow - 1; row >= 1; row--)
        {
            for (var column = 1; column <= lastColumn; column++)
            {
                var cell = worksheet.Cell(row, column);
                if (cell.IsMerged() && cell.MergedRange().ColumnCount() > 1)
                    continue;
                if (header.IsMatch(TemplateTextNormalizer.NormalizeIdentifier(cell.GetString())))
                    return column;
            }
        }

        return 0;
    }
}
