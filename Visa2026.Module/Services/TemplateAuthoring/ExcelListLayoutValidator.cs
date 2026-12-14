#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ClosedXML.Excel;

namespace Visa2026.Module.Services.TemplateAuthoring;

/// <summary>
/// Checks an Excel list template against the Visa2026 list page and font standard
/// (Narrow side margins, Times New Roman 11 pt / 18 pt footer).
/// </summary>
public static class ExcelListLayoutValidator
{
    /// <summary>Excel Narrow left/right margin in inches (0.64 cm).</summary>
    public const double SideMarginInches = 0.25;

    /// <summary>Allowed margin drift in inches (~0.05 cm).</summary>
    public const double MarginToleranceInches = 0.02;

    public const string RequiredFontName = "Times New Roman";

    public const double TableFontPoints = 11;

    public const double FooterFontPoints = 18;

    public const double FontSizeTolerancePoints = 0.6;

    public static ExcelListLayoutValidationResult Validate(byte[]? content)
    {
        if (content == null || content.Length == 0)
            return ExcelListLayoutValidationResult.Fail("The Excel file is empty.");

        try
        {
            using var stream = new MemoryStream(content, writable: false);
            using var workbook = new XLWorkbook(stream);
            var sheet = workbook.Worksheets.FirstOrDefault();
            if (sheet == null)
                return ExcelListLayoutValidationResult.Fail("The Excel file has no worksheet.");

            var issues = new List<string>();
            CheckMargins(sheet, issues);
            CheckFonts(sheet, issues);

            return issues.Count == 0
                ? ExcelListLayoutValidationResult.Pass()
                : new ExcelListLayoutValidationResult(false, issues);
        }
        catch (Exception ex)
        {
            return ExcelListLayoutValidationResult.Fail(
                "The Excel file could not be read for layout checks: " + ex.Message);
        }
    }

    private static void CheckMargins(IXLWorksheet sheet, List<string> issues)
    {
        var left = sheet.PageSetup.Margins.Left;
        var right = sheet.PageSetup.Margins.Right;
        if (!Near(left, SideMarginInches, MarginToleranceInches)
            || !Near(right, SideMarginInches, MarginToleranceInches))
        {
            issues.Add("Set the left and right page margins to 0.64 cm (0.25 inch).");
        }
    }

    private static void CheckFonts(IXLWorksheet sheet, List<string> issues)
    {
        var used = sheet.RangeUsed();
        if (used == null)
            return;

        var wrongFont = false;
        var wrongSize = false;
        var sawText = false;

        foreach (var cell in used.CellsUsed())
        {
            var text = cell.GetFormattedString();
            if (string.IsNullOrWhiteSpace(text))
                continue;

            sawText = true;
            var fontName = cell.Style.Font.FontName?.Trim() ?? string.Empty;
            if (!fontName.Equals(RequiredFontName, StringComparison.OrdinalIgnoreCase))
                wrongFont = true;

            var size = cell.Style.Font.FontSize;
            if (!Near(size, TableFontPoints, FontSizeTolerancePoints)
                && !Near(size, FooterFontPoints, FontSizeTolerancePoints))
            {
                wrongSize = true;
            }
        }

        if (!sawText)
            return;

        if (wrongFont)
            issues.Add("Set the font to Times New Roman on every cell with text.");
        if (wrongSize)
            issues.Add("Set the font size to 11 point on the table and rows above it, and 18 point on the footer rows.");
    }

    private static bool Near(double actual, double expected, double tolerance) =>
        Math.Abs(actual - expected) <= tolerance;
}

public sealed class ExcelListLayoutValidationResult
{
    public ExcelListLayoutValidationResult(bool isValid, IReadOnlyList<string> issues)
    {
        IsValid = isValid;
        Issues = issues ?? Array.Empty<string>();
    }

    public bool IsValid { get; }

    public IReadOnlyList<string> Issues { get; }

    public static ExcelListLayoutValidationResult Pass() =>
        new(true, Array.Empty<string>());

    public static ExcelListLayoutValidationResult Fail(string issue) =>
        new(false, new[] { issue });

    public string SummaryMessage
    {
        get
        {
            if (IsValid || Issues.Count == 0)
                return string.Empty;
            if (Issues.Count == 1)
                return Issues[0];
            return string.Join(" ", Issues);
        }
    }
}