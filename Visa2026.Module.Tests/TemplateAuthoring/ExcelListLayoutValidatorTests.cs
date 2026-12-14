#nullable enable

using System.IO;
using ClosedXML.Excel;
using Visa2026.Module.Services.TemplateAuthoring;
using Xunit;

namespace Visa2026.Module.Tests.TemplateAuthoring;

public sealed class ExcelListLayoutValidatorTests
{
    [Fact]
    public void Validate_passes_narrow_margins_and_times_11_or_18()
    {
        var bytes = BuildSheet(
            left: ExcelListLayoutValidator.SideMarginInches,
            right: ExcelListLayoutValidator.SideMarginInches,
            fontName: ExcelListLayoutValidator.RequiredFontName,
            size: ExcelListLayoutValidator.TableFontPoints,
            footerSize: ExcelListLayoutValidator.FooterFontPoints);

        var result = ExcelListLayoutValidator.Validate(bytes);

        Assert.True(result.IsValid, result.SummaryMessage);
    }

    [Fact]
    public void Validate_fails_wide_side_margins()
    {
        var bytes = BuildSheet(
            left: 0.7,
            right: 0.7,
            fontName: ExcelListLayoutValidator.RequiredFontName,
            size: ExcelListLayoutValidator.TableFontPoints,
            footerSize: ExcelListLayoutValidator.FooterFontPoints);

        var result = ExcelListLayoutValidator.Validate(bytes);

        Assert.False(result.IsValid);
        Assert.Contains(result.Issues, i => i.Contains("0.64 cm", System.StringComparison.Ordinal));
    }

    [Fact]
    public void Validate_fails_wrong_font_size()
    {
        var bytes = BuildSheet(
            left: ExcelListLayoutValidator.SideMarginInches,
            right: ExcelListLayoutValidator.SideMarginInches,
            fontName: ExcelListLayoutValidator.RequiredFontName,
            size: 12,
            footerSize: 12);

        var result = ExcelListLayoutValidator.Validate(bytes);

        Assert.False(result.IsValid);
        Assert.Contains(result.Issues, i => i.Contains("11 point", System.StringComparison.Ordinal));
    }

    private static byte[] BuildSheet(
        double left,
        double right,
        string fontName,
        double size,
        double footerSize)
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.AddWorksheet("List");
        sheet.PageSetup.Margins.Left = left;
        sheet.PageSetup.Margins.Right = right;

        var title = sheet.Cell(1, 1);
        title.Value = "List title";
        title.Style.Font.FontName = fontName;
        title.Style.Font.FontSize = size;

        var header = sheet.Cell(2, 1);
        header.Value = "Surname";
        header.Style.Font.FontName = fontName;
        header.Style.Font.FontSize = size;

        var data = sheet.Cell(3, 1);
        data.Value = "{{.PLN}}";
        data.Style.Font.FontName = fontName;
        data.Style.Font.FontSize = size;

        var footer = sheet.Cell(5, 1);
        footer.Value = "Signatory";
        footer.Style.Font.FontName = fontName;
        footer.Style.Font.FontSize = footerSize;

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }
}