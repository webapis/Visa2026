#nullable enable

using System.IO;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using Visa2026.Module.Services.TemplateAuthoring;
using Xunit;

namespace Visa2026.Module.Tests.TemplateAuthoring;

public sealed class WordLetterLayoutValidatorTests
{
    [Fact]
    public void Validate_passes_a4_letter_margins_and_times_16pt()
    {
        var bytes = BuildLetter(
            width: WordLetterLayoutValidator.A4WidthTwips,
            height: WordLetterLayoutValidator.A4HeightTwips,
            left: WordLetterLayoutValidator.LeftMarginTwips,
            right: WordLetterLayoutValidator.RightMarginTwips,
            top: WordLetterLayoutValidator.TopMarginTwips,
            bottom: WordLetterLayoutValidator.BottomMarginTwips,
            fontName: WordLetterLayoutValidator.RequiredFontName,
            sizeHalfPoints: WordLetterLayoutValidator.FontSizeHalfPoints);

        var result = WordLetterLayoutValidator.Validate(bytes);

        Assert.True(result.IsValid, result.SummaryMessage);
        Assert.Empty(result.Issues);
    }

    [Fact]
    public void Validate_fails_non_a4_page_size()
    {
        var bytes = BuildLetter(
            width: 12240,
            height: 15840,
            left: WordLetterLayoutValidator.LeftMarginTwips,
            right: WordLetterLayoutValidator.RightMarginTwips,
            top: WordLetterLayoutValidator.TopMarginTwips,
            bottom: WordLetterLayoutValidator.BottomMarginTwips,
            fontName: WordLetterLayoutValidator.RequiredFontName,
            sizeHalfPoints: WordLetterLayoutValidator.FontSizeHalfPoints);

        var result = WordLetterLayoutValidator.Validate(bytes);

        Assert.False(result.IsValid);
        Assert.Contains(result.Issues, i => i.Contains("A4", System.StringComparison.Ordinal));
    }

    [Fact]
    public void Validate_fails_wrong_font_size()
    {
        var bytes = BuildLetter(
            width: WordLetterLayoutValidator.A4WidthTwips,
            height: WordLetterLayoutValidator.A4HeightTwips,
            left: WordLetterLayoutValidator.LeftMarginTwips,
            right: WordLetterLayoutValidator.RightMarginTwips,
            top: WordLetterLayoutValidator.TopMarginTwips,
            bottom: WordLetterLayoutValidator.BottomMarginTwips,
            fontName: WordLetterLayoutValidator.RequiredFontName,
            sizeHalfPoints: 24);

        var result = WordLetterLayoutValidator.Validate(bytes);

        Assert.False(result.IsValid);
        Assert.Contains(result.Issues, i => i.Contains("16 point", System.StringComparison.Ordinal));
    }

    [Fact]
    public void Validate_fails_wrong_font_name()
    {
        var bytes = BuildLetter(
            width: WordLetterLayoutValidator.A4WidthTwips,
            height: WordLetterLayoutValidator.A4HeightTwips,
            left: WordLetterLayoutValidator.LeftMarginTwips,
            right: WordLetterLayoutValidator.RightMarginTwips,
            top: WordLetterLayoutValidator.TopMarginTwips,
            bottom: WordLetterLayoutValidator.BottomMarginTwips,
            fontName: "Arial",
            sizeHalfPoints: WordLetterLayoutValidator.FontSizeHalfPoints);

        var result = WordLetterLayoutValidator.Validate(bytes);

        Assert.False(result.IsValid);
        Assert.Contains(result.Issues, i => i.Contains("Times New Roman", System.StringComparison.Ordinal));
    }

    [Fact]
    public void Validate_accepts_margin_within_tolerance()
    {
        var bytes = BuildLetter(
            width: WordLetterLayoutValidator.A4WidthTwips,
            height: WordLetterLayoutValidator.A4HeightTwips,
            left: WordLetterLayoutValidator.LeftMarginTwips + 40,
            right: WordLetterLayoutValidator.RightMarginTwips,
            top: WordLetterLayoutValidator.TopMarginTwips,
            bottom: WordLetterLayoutValidator.BottomMarginTwips,
            fontName: WordLetterLayoutValidator.RequiredFontName,
            sizeHalfPoints: WordLetterLayoutValidator.FontSizeHalfPoints);

        var result = WordLetterLayoutValidator.Validate(bytes);

        Assert.True(result.IsValid, result.SummaryMessage);
    }

    private static byte[] BuildLetter(
        int width,
        int height,
        int left,
        int right,
        int top,
        int bottom,
        string fontName,
        int sizeHalfPoints)
    {
        using var stream = new MemoryStream();
        using (var document = WordprocessingDocument.Create(stream, WordprocessingDocumentType.Document))
        {
            var main = document.AddMainDocumentPart();
            var runProps = new RunProperties(
                new RunFonts { Ascii = fontName, HighAnsi = fontName },
                new FontSize { Val = sizeHalfPoints.ToString(System.Globalization.CultureInfo.InvariantCulture) });

            var section = new SectionProperties(
                new PageSize { Width = (UInt32Value)(uint)width, Height = (UInt32Value)(uint)height },
                new PageMargin
                {
                    Left = (UInt32Value)(uint)left,
                    Right = (UInt32Value)(uint)right,
                    Top = top,
                    Bottom = bottom,
                });

            main.Document = new Document(new Body(
                new Paragraph(new Run(runProps, new Text("Letter body"))),
                section));
            main.Document.Save();
        }

        return stream.ToArray();
    }
}