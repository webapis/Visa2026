#nullable enable

using System.Globalization;
using System.Text;
using Visa2026.Module.BusinessObjects;
using Visa2026.Module.Services.ExcelReports;

namespace Visa2026.Module.Services.TemplateAuthoring;

/// <summary>
/// Settled choices and column widths of the visa cancellation Excel list (Wizany Ýatyrmak).
/// The rest of that prompt is the ordinary Excel list prompt.
/// </summary>
public static class CancelVisaListPrompt
{
    public const string ProfileCode = "cancel_visa";

    public const string PurposeExample = "Güýç we paýlaýjy transformatorlary işe girizmek işleriniň gözegçisi";

    public static bool Applies(ApplicationProfile? profile) =>
        profile != null
        && string.Equals(profile.Code?.Trim(), ProfileCode, StringComparison.OrdinalIgnoreCase);

    /// <summary>Work duty is not used on this list, so it cannot compete with <c>RGEL</c>.</summary>
    public static bool Allows(string shortCode) =>
        !string.Equals(shortCode, "WDUT", StringComparison.OrdinalIgnoreCase);

    public static IReadOnlyList<TemplateAuthorPromptPlaceholderTable> WithListExamples(
        IReadOnlyList<TemplateAuthorPromptPlaceholderTable> tables)
    {
        ArgumentNullException.ThrowIfNull(tables);
        return tables.Select(static table => new TemplateAuthorPromptPlaceholderTable
        {
            Heading = table.Heading,
            HeadingKey = table.HeadingKey,
            ExcelColumns = table.ExcelColumns,
            Rows = table.Rows.Select(static row => string.Equals(row.Code, "RGEL", StringComparison.OrdinalIgnoreCase)
                ? new TemplateAuthorPromptPlaceholderRow
                {
                    Code = row.Code,
                    Write = row.Write,
                    Outside = row.Outside,
                    English = "Purpose of arrival (position)",
                    Turkmen = "Gelmeginiň maksady",
                    Example = PurposeExample,
                }
                : row).ToList(),
        }).ToList();
    }

    public static void AppendRules(StringBuilder sb)
    {
        ArgumentNullException.ThrowIfNull(sb);
        sb.AppendLine("## Settled choices of the visa cancellation list");
        sb.AppendLine();
        sb.AppendLine("These choices are already made for **Wizany Ýatyrmak**. They come before the general rules in this file. Use them as written. Do not ask the officer about them, do not offer another code, and do not add a note or a warning about them under the confirmation table.");
        sb.AppendLine();
        sb.AppendLine("| Column header | Write on the person row | Prints |");
        sb.AppendLine("| --- | --- | --- |");
        sb.AppendLine("| Gelmeginiň maksady | `{{.RGEL}}` | The person's position. For a family member, the sponsor's position and name and the relationship |");
        sb.AppendLine("| CO-belgesi | `{{.VCON}}` | The CO number of the application that issued this person's visa, such as `CO0200117` |");
        sb.AppendLine();
        sb.AppendLine("**CO-belgesi** can also be written `CO belgesi`, `CO belgisi`, or `CO-№`. It is always `{{.VCON}}`. Do not leave the sample number as printed.");
        sb.AppendLine();
        sb.AppendLine("**Signatory.** The position and the name below the table, such as `Türkmenistandaky Şahamçasynyň müdiri` and `Mehmet Çırak`, stay as printed words, also when they are yellow. Remove only a yellow fill. Do not write `{{ds.ACPOS}}`, `{{.ACPOS}}`, `{{ds.CHFN}}`, `{{.CHFN}}`, or `{{ds.ACFNM}}` there.");
        sb.AppendLine();
        AppendWidthRules(sb);
    }

    private static void AppendWidthRules(StringBuilder sb)
    {
        var purpose = CancelVisaListColumns.PurposeWidth.ToString(CultureInfo.InvariantCulture);
        var address = CancelVisaListColumns.AddressWidth.ToString(CultureInfo.InvariantCulture);
        sb.AppendLine("## Column widths of the visa cancellation list");
        sb.AppendLine();
        sb.AppendLine($"When the list has a **Gelmeginiň maksady** column, set its width to {purpose}. Do not give it the wide width of the Gurluşyk lists. Set the width of **Türkmenistandaky salgysy** to {address}. Keep wrap text on, so long text wraps inside these columns.");
        sb.AppendLine();
        sb.AppendLine("Visa2026 sets both widths when the list is generated. Every other column is auto-fitted to its content.");
        sb.AppendLine();
    }
}
