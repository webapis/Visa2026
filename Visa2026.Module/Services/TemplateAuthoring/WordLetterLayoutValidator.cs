#nullable enable

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using Visa2026.Module.Services.TemplateConvert;

namespace Visa2026.Module.Services.TemplateAuthoring;

/// <summary>
/// Checks a Word letter against the Visa2026 letter page and font standard
/// (A4 portrait, letter margins, Times New Roman 16 pt).
/// </summary>
public static class WordLetterLayoutValidator
{
    /// <summary>A4 width in twentieths of a point.</summary>
    public const int A4WidthTwips = 11906;

    /// <summary>A4 height in twentieths of a point.</summary>
    public const int A4HeightTwips = 16838;

    /// <summary>Allowed page-size drift in twips (~0.5 mm).</summary>
    public const int PageSizeToleranceTwips = 28;

    /// <summary>Left margin 3 cm.</summary>
    public const int LeftMarginTwips = 1701;

    /// <summary>Right margin 1 cm.</summary>
    public const int RightMarginTwips = 567;

    /// <summary>Top margin 2 cm.</summary>
    public const int TopMarginTwips = 1134;

    /// <summary>Bottom margin 2.65 cm.</summary>
    public const int BottomMarginTwips = 1500;

    /// <summary>Allowed margin drift (~0.1 cm).</summary>
    public const int MarginToleranceTwips = 57;

    /// <summary>16 pt as Open XML half-points.</summary>
    public const int FontSizeHalfPoints = 32;

    public const string RequiredFontName = "Times New Roman";

    public static WordLetterLayoutValidationResult Validate(byte[]? content)
    {
        if (content == null || content.Length == 0)
            return WordLetterLayoutValidationResult.Fail("The Word file is empty.");

        try
        {
            using var document = WordOpenXmlPackage.OpenRead(content);
            var body = document.MainDocumentPart?.Document?.Body;
            if (body == null)
                return WordLetterLayoutValidationResult.Fail("The Word file has no document body.");

            var issues = new List<string>();
            var section = body.Elements<SectionProperties>().LastOrDefault()
                ?? body.Descendants<SectionProperties>().LastOrDefault();
            CheckPage(section, issues);
            CheckMargins(section, issues);
            CheckFonts(document, body, issues);

            return issues.Count == 0
                ? WordLetterLayoutValidationResult.Pass()
                : new WordLetterLayoutValidationResult(false, issues);
        }
        catch (Exception ex)
        {
            return WordLetterLayoutValidationResult.Fail(
                "The Word file could not be read for layout checks: " + ex.Message);
        }
    }

    private static void CheckPage(SectionProperties? section, List<string> issues)
    {
        var size = section?.GetFirstChild<PageSize>();
        if (size == null)
        {
            issues.Add("Set the page size to A4 portrait.");
            return;
        }

        if (size.Orient?.Value == PageOrientationValues.Landscape)
            issues.Add("Set the page orientation to portrait.");

        var width = (int)(size.Width?.Value ?? 0);
        var height = (int)(size.Height?.Value ?? 0);
        if (width > height)
            issues.Add("Set the page orientation to portrait.");

        if (!Near(width, A4WidthTwips, PageSizeToleranceTwips)
            || !Near(height, A4HeightTwips, PageSizeToleranceTwips))
        {
            issues.Add("Set the page size to A4.");
        }
    }

    private static void CheckMargins(SectionProperties? section, List<string> issues)
    {
        var margins = section?.GetFirstChild<PageMargin>();
        if (margins == null)
        {
            issues.Add("Set the page margins to left 3 cm, right 1 cm, top 2 cm, and bottom 2.65 cm.");
            return;
        }

        if (!Near((int)(margins.Left?.Value ?? 0), LeftMarginTwips, MarginToleranceTwips)
            || !Near((int)(margins.Right?.Value ?? 0), RightMarginTwips, MarginToleranceTwips)
            || !Near((int)(margins.Top?.Value ?? 0), TopMarginTwips, MarginToleranceTwips)
            || !Near((int)(margins.Bottom?.Value ?? 0), BottomMarginTwips, MarginToleranceTwips))
        {
            issues.Add("Set the page margins to left 3 cm, right 1 cm, top 2 cm, and bottom 2.65 cm.");
        }
    }

    private static void CheckFonts(WordprocessingDocument document, Body body, List<string> issues)
    {
        var defaults = ReadDocumentDefaults(document);
        var wrongFont = false;
        var wrongSize = false;
        var sawText = false;

        foreach (var run in body.Descendants<Run>())
        {
            var text = run.InnerText;
            if (string.IsNullOrWhiteSpace(text))
                continue;

            sawText = true;
            var props = run.RunProperties;
            var font = FirstFontName(props)
                ?? defaults.FontName
                ?? string.Empty;
            var size = ParseHalfPoints(props?.FontSize?.Val?.Value)
                ?? defaults.SizeHalfPoints;

            if (!IsTimesNewRoman(font))
                wrongFont = true;
            if (size != FontSizeHalfPoints)
                wrongSize = true;
        }

        if (!sawText)
            return;

        if (wrongFont)
            issues.Add("Set the font to Times New Roman on every text.");
        if (wrongSize)
            issues.Add("Set the font size to 16 point on every text.");
    }

    private static (string? FontName, int? SizeHalfPoints) ReadDocumentDefaults(WordprocessingDocument document)
    {
        var defaults = document.MainDocumentPart?.StyleDefinitionsPart?.Styles?.DocDefaults?.RunPropertiesDefault
            ?.RunPropertiesBaseStyle;
        if (defaults == null)
            return (null, null);

        return (FirstFontName(defaults), ParseHalfPoints(defaults.FontSize?.Val?.Value));
    }

    private static string? FirstFontName(RunPropertiesBaseStyle? props)
    {
        if (props?.RunFonts == null)
            return null;

        return FirstNonEmpty(
            props.RunFonts.Ascii?.Value,
            props.RunFonts.HighAnsi?.Value,
            props.RunFonts.ComplexScript?.Value,
            props.RunFonts.EastAsia?.Value);
    }

    private static string? FirstFontName(RunProperties? props)
    {
        if (props?.RunFonts == null)
            return null;

        return FirstNonEmpty(
            props.RunFonts.Ascii?.Value,
            props.RunFonts.HighAnsi?.Value,
            props.RunFonts.ComplexScript?.Value,
            props.RunFonts.EastAsia?.Value);
    }

    private static string? FirstNonEmpty(params string?[] values)
    {
        foreach (var value in values)
        {
            if (!string.IsNullOrWhiteSpace(value))
                return value.Trim();
        }

        return null;
    }

    private static int? ParseHalfPoints(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;
        return int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var half)
            ? half
            : null;
    }

    private static bool IsTimesNewRoman(string fontName) =>
        fontName.Equals(RequiredFontName, StringComparison.OrdinalIgnoreCase);

    private static bool Near(int actual, int expected, int tolerance) =>
        Math.Abs(actual - expected) <= tolerance;
}

public sealed class WordLetterLayoutValidationResult
{
    public WordLetterLayoutValidationResult(bool isValid, IReadOnlyList<string> issues)
    {
        IsValid = isValid;
        Issues = issues ?? Array.Empty<string>();
    }

    public bool IsValid { get; }

    public IReadOnlyList<string> Issues { get; }

    public static WordLetterLayoutValidationResult Pass() =>
        new(true, Array.Empty<string>());

    public static WordLetterLayoutValidationResult Fail(string issue) =>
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