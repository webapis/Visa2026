#nullable enable

using System.Text;
using Visa2026.Module.BusinessObjects;
using Visa2026.Module.Services.UserReports;

namespace Visa2026.Module.Services.TemplateAuthoring;

/// <summary>
/// Column mapping for the visa and work-permit cancellation ministry list
/// (Wiza we Iş Rugsatnamany Ýatyrmak).
/// Page and format rules are not here:
/// they come from the shared Excel text in <see cref="TemplateAuthorPromptBuilder"/>.
/// </summary>
public static class CancelVisaWorkPermitListPrompt
{
    public const string ProfileCode = "cancel_visa_wp";

    private sealed record Column(string Header, string[] Codes, string Prints);

    private static readonly Column[] Columns =
    [
        new("T/N", ["RNUM"], "Row number"),
        new("AS-№", ["CWAB"], "Work permit AS numbers. Two linked permits print on two lines, without 1) or 2)"),
        new("Tassyknama belgisi", ["CWNB"], "Work permit numbers. Two linked permits print on two lines, without 1) or 2)"),
        new("Familiýasy", ["PLN"], "Last name"),
        new("Ady", ["PFNM"], "First name"),
        new("Doglan senesi we ýurdy", ["PDBT", "PCBT", "PBPL"], "Date of birth, birth country, birth place"),
        new("Pasport belgisi", ["PPN", "PPED"], "Passport number and expiry"),
        new("Hünäri we bilimi", ["EGIY"], "Education level and institution"),
        new("Hereket edýän çägi", ["CWLB"], "Work permitted location. Print the place once, without 1) or 2)"),
        new("Rugsat edilen möhleti", ["CWPB"], "Each work permit start and end on one line, such as 22.03.2026-21.09.2026. Two permits print on two lines, without 1) or 2)"),
        new("Wiza belgisi", ["CVNB"], "Visa numbers. Two linked visas print on two lines, without 1) or 2)"),
        new("Wiza möhleti başlanýan senesi", ["CVSB"], "Visa start dates. Two linked visas print on two lines, without 1) or 2)"),
        new("Wiza möhleti tamamlanýan sene", ["CVEB"], "Visa end dates. Two linked visas print on two lines, without 1) or 2)"),
    ];

    public static bool Applies(ApplicationProfile? profile) =>
        profile != null
        && string.Equals(profile.Code?.Trim(), ProfileCode, StringComparison.OrdinalIgnoreCase);

    /// <summary>Every placeholder this list writes.</summary>
    public static IReadOnlyList<string> Codes() =>
        Columns.SelectMany(static column => column.Codes)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

    /// <summary>Shows the placeholder examples the way this list prints them, without <c>1)</c> or <c>2)</c>.</summary>
    public static IReadOnlyList<TemplateAuthorPromptPlaceholderTable> WithListExamples(
        IReadOnlyList<TemplateAuthorPromptPlaceholderTable> tables)
    {
        ArgumentNullException.ThrowIfNull(tables);
        return tables.Select(static table => new TemplateAuthorPromptPlaceholderTable
        {
            Heading = table.Heading,
            HeadingKey = table.HeadingKey,
            ExcelColumns = table.ExcelColumns,
            Rows = table.Rows.Select(static row => CancelVisaWorkPermitListGeneration.IsCancelBlock(row.Code)
                ? new TemplateAuthorPromptPlaceholderRow
                {
                    Code = row.Code,
                    Write = row.Write,
                    Outside = row.Outside,
                    English = row.English,
                    Turkmen = row.Turkmen,
                    Example = CancelVisaWorkPermitListGeneration.Unnumber(row.Example),
                }
                : row).ToList(),
        }).ToList();
    }

    public static void AppendExcelLoopRules(StringBuilder sb)
    {
        ArgumentNullException.ThrowIfNull(sb);
        sb.AppendLine("- Keep a single data row. Delete extra sample person rows.");
        sb.AppendLine("- On that data row, write person placeholders as the column table below (`{{.CODE}}`).");
        sb.AppendLine("- Put `{{#ds.rows}}` at the start of the first cell of that data row, before the placeholder already in the cell.");
        sb.AppendLine("- Put `{{/ds.rows}}` in an empty cell on the **next** row. Visa2026 deletes that row after the merge.");
        sb.AppendLine("- Do not merge cells on the data row.");
        sb.AppendLine("- The column-header row has **no background color**. Remove any gray or other fill from those header cells and leave them white. Keep the borders.");
        sb.AppendLine("- The signatory below the table stays as printed words. Do not put `{{#ds.rows}}` in the footer, and do not replace the signatory with `{{ds.ACPOS}}`, `{{.ACPOS}}`, `{{ds.CHFN}}`, or `{{.CHFN}}`.");
        sb.AppendLine("- Excel cannot place photos. Do not write `{{IMAGE:…}}`.");
    }

    public static void AppendWordLoopRules(StringBuilder sb)
    {
        ArgumentNullException.ThrowIfNull(sb);
        sb.AppendLine("- Keep a single person row. Delete extra sample person rows.");
        sb.AppendLine("- On that person row, write person placeholders as the column table below (`{{.CODE}}`).");
        sb.AppendLine("- Put `{{#ds.rows}}` at the start of the first cell of that person row, before the placeholder already in the cell.");
        sb.AppendLine("- Put `{{/ds.rows}}` at the end of the last cell of that same person row, after the placeholder already in the cell.");
        sb.AppendLine("- Do not merge cells on the person row.");
        sb.AppendLine("- The signatory below the table stays as printed words. Do not put `{{#ds.rows}}` in the footer, and do not replace the signatory with `{{ds.ACPOS}}`, `{{.ACPOS}}`, `{{ds.CHFN}}`, or `{{.CHFN}}`.");
        sb.AppendLine("- Do not write `{{IMAGE:…}}` on this list.");
        sb.AppendLine("- Do not write `{{ds.CODE}}` on the person row.");
    }

    public static void AppendRules(StringBuilder sb)
    {
        ArgumentNullException.ThrowIfNull(sb);
        sb.AppendLine("## Columns of the visa and work-permit cancellation list");
        sb.AppendLine();
        sb.AppendLine("This is the list titled **Daşary ýurt raýatlarynyň sanawy** for **Wiza we Iş Rugsatnamany Ýatyrmak**. Use this table for the columns. Still show every yellow cell in the confirmation table. When a header or a sample in the file does not fit this table, show it and ask the officer.");
        sb.AppendLine();
        sb.AppendLine("When no cell in the file is yellow, treat every cell of the first person row under the column headers as yellow. If the file already has placeholders, keep the mapping in this table.");
        sb.AppendLine();
        sb.AppendLine("| Column header | Write on the person row | Prints |");
        sb.AppendLine("| --- | --- | --- |");
        foreach (var column in Columns)
            sb.AppendLine($"| {column.Header} | {WriteCell(column.Codes)} | {column.Prints} |");

        sb.AppendLine();
        sb.AppendLine("Where a cell has several placeholders, keep them on the same line and separate them with a comma and a space, as in `{{.PDBT}}, {{.PCBT}}, {{.PBPL}}`.");
        sb.AppendLine();
        sb.AppendLine("**Column headers — no background color**");
        sb.AppendLine();
        sb.AppendLine("The column-header row stays white. Do not add a gray, yellow, or other background color to the headers. If a header cell already has a fill, remove it. Keep the header words and the borders.");
        sb.AppendLine();
        sb.AppendLine("**AS-№ and Tassyknama belgisi**");
        sb.AppendLine();
        sb.AppendLine("Write `{{.CWAB}}` under **AS-№**. Write `{{.CWNB}}` under **Tassyknama belgisi**. Do not swap those two columns. Do not write `{{.WPNM}}` or `{{.WPAS}}`.");
        sb.AppendLine();
        sb.AppendLine("**Doglan senesi we ýurdy**");
        sb.AppendLine();
        sb.AppendLine("Write `{{.PDBT}}, {{.PCBT}}, {{.PBPL}}`.");
        sb.AppendLine();
        sb.AppendLine("**Pasport belgisi**");
        sb.AppendLine();
        sb.AppendLine("Write `{{.PPN}}, {{.PPED}}`.");
        sb.AppendLine();
        sb.AppendLine("**Hünäri we bilimi**");
        sb.AppendLine();
        sb.AppendLine("Write `{{.EGIY}}` only. Do not also write `{{.EGLV}}`. `{{.EGIY}}` already prints the education level and the institution. Writing both leaves a leading comma when the level is empty.");
        sb.AppendLine();
        sb.AppendLine("**Hereket edýän çägi**");
        sb.AppendLine();
        sb.AppendLine("Write `{{.CWLB}}`. Do not write `{{.WPLC}}`. The place prints once, without `1)` or `2)`.");
        sb.AppendLine();
        sb.AppendLine("**Rugsat edilen möhleti**");
        sb.AppendLine();
        sb.AppendLine("Write `{{.CWPB}}`. Each linked work permit prints its start date and end date on one line, as in `22.03.2026-21.09.2026`. Two permits print on two lines. Do not write `{{.CWSB}}` or `{{.CWEB}}` in this column, and do not write `{{.WPST}}` or `{{.WPED}}`.");
        sb.AppendLine();
        sb.AppendLine("**Visa columns**");
        sb.AppendLine();
        sb.AppendLine("Write `{{.CVNB}}`, `{{.CVSB}}`, and `{{.CVEB}}` as the column table says. Do not write the single-visa codes `{{.VNUM}}`, `{{.VSTD}}`, or `{{.VEDT}}`. When two visas are linked, each of those cells prints both values on two lines.");
        sb.AppendLine();
        sb.AppendLine("**No 1) or 2)**");
        sb.AppendLine();
        sb.AppendLine("Do not write `1)` or `2)` in any cell. When two work permits or two visas are linked, each value stays on its own line without an order number. The placeholders print that way on this list, so write only the placeholder.");
        sb.AppendLine();
        sb.AppendLine("**Signatory — printed words**");
        sb.AppendLine();
        sb.AppendLine("The position and the name below the table stay as printed, such as `Türkmenistandaky şahamçasynyň müdiri` and `Mehmet Çırak`. Do not replace them with `{{ds.ACPOS}}`, `{{.ACPOS}}`, `{{ds.CHFN}}`, `{{.CHFN}}`, or `{{ds.ACFNM}}`.");
        sb.AppendLine();
    }

    private static string WriteCell(string[] codes) =>
        string.Join(", ", codes.Select(static code => $"`{{{{.{code}}}}}`"));
}