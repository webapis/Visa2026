#nullable enable

using System.Text;
using Visa2026.Module.BusinessObjects;

namespace Visa2026.Module.Services.TemplateAuthoring;

/// <summary>
/// Column mapping for the passport-change ministry list (Wizany KP>Täze Pasporta Geçirmek).
/// The workbook has two stacked tables: the previous booklet, then the new booklet.
/// Field mapping follows the existing list Daşary ýurt raýatynyň sanawy.
/// Page and format rules are not here:
/// they come from the shared Excel text in <see cref="TemplateAuthorPromptBuilder"/>.
/// </summary>
public static class PassportChangeListPrompt
{
    public const string ProfileCode = "pasport_change";

    private sealed record Column(string Header, string[] Previous, string[] Current, string PreviousPrints, string CurrentPrints);

    private static readonly Column[] Columns =
    [
        new("№", ["RNUM"], ["RNUM"], "Row number", "Row number"),
        new("Familiýasy", ["PLN"], ["PLN"], "Last name", "Last name"),
        new("Ady", ["PFNM"], ["PFNM"], "First name", "First name"),
        new("Doglan senesi we ýeri", ["PDBT", "PCBT", "PBPL"], ["PDBT"], "Date of birth, birth country, birth place", "Date of birth"),
        new("Jynsy", ["PGND"], ["PGND"], "Gender, the full word", "Gender, the full word"),
        new("Raýatlygy", ["PNAT"], ["PNAT"], "Citizenship code, such as TUR", "Citizenship code, such as TUR"),
        new("Pasport belgisi we möhleti", ["PRPN", "PRED"], ["PPN", "PPED"], "Previous passport number and expiry", "New passport number and expiry"),
        new("Bilimi we okan ýeri", ["EGIY"], ["EGIY"], "Education level and institution, or Çaga for a child", "Education level and institution, or Çaga for a child"),
        new("Bilimine görä hünäri", ["EGSP"], ["EGSP"], "Specialty", "Specialty"),
        new("Wezipesi", ["RGEL"], ["RGEL"], "Position, or the family-member arrival line", "Position, or the family-member arrival line"),
        new("Möhleti we gezekligi", ["AVCAT", "VSTD", "VEDT"], [], "Visa category, start, and end", "Leave the visa cells empty"),
        new("Türkmenistandaky salgysy", ["ADRS"], ["ADRS"], "Address in Turkmenistan", "Address in Turkmenistan"),
        new("Daşary ýurtdaky salgysy", ["PFAC", "PFAD"], ["PFAC", "PFAD"], "Foreign address country code, then the address", "Foreign address country code, then the address"),
        new("Barjak serhet ýakasy", ["ABZLN"], ["ABZLN"], "Case border zone", "Case border zone"),
    ];

    public static bool Applies(ApplicationProfile? profile) =>
        profile != null
        && string.Equals(profile.Code?.Trim(), ProfileCode, StringComparison.OrdinalIgnoreCase);

    /// <summary>Every placeholder this list writes.</summary>
    public static IReadOnlyList<string> Codes() =>
        Columns.SelectMany(static column => column.Previous.Concat(column.Current))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

    public static void AppendLoopRules(StringBuilder sb)
    {
        ArgumentNullException.ThrowIfNull(sb);
        sb.AppendLine("- Keep one person row under **Köne pasportyň maglumatlary** and one person row under **Täze pasportyň maglumatlary**. Delete extra sample person rows in each table.");
        sb.AppendLine("- On each of those person rows, write person placeholders as the column tables below (`{{.CODE}}`).");
        sb.AppendLine("- Put `{{#ds.rows}}` at the start of the first cell of **each** person row, before the placeholder already in the cell.");
        sb.AppendLine("- Put `{{/ds.rows}}` in an empty cell on the **next** row after each person row. Do not put it on the **Täze pasportyň maglumatlary** title row. Visa2026 deletes an empty close row after the merge.");
        sb.AppendLine("- Do not merge cells on either person row.");
        sb.AppendLine("- The column-header rows have **no background color**. Remove any gray or other fill from those header cells and leave them white. Keep the borders.");
        sb.AppendLine("- The signatory below the second table stays as printed words. Do not put `{{#ds.rows}}` in the footer, and do not replace the signatory with `{{ds.ACPOS}}` or `{{ds.ACFNM}}`.");
        sb.AppendLine("- Excel cannot place photos. Do not write `{{IMAGE:…}}`.");
    }

    public static void AppendRules(StringBuilder sb)
    {
        ArgumentNullException.ThrowIfNull(sb);
        sb.AppendLine("## Two tables of the passport-change list");
        sb.AppendLine();
        sb.AppendLine("This is the list titled **Daşary ýurt raýatynyň sanawy** for **Wizany KP>Täze Pasporta Geçirmek**. It has two tables with the same column headers. The first table is **Köne pasportyň maglumatlary**. The second table is **Täze pasportyň maglumatlary**. Use these tables for the columns. Still show every yellow cell in the confirmation table, and name which table that cell is in. When a header or a sample in the file does not fit, show it and ask the officer.");
        sb.AppendLine();
        sb.AppendLine("When no cell in the file is yellow, treat every cell of the first person row under each table as yellow. If the file already has placeholders, keep the mapping in these tables.");
        sb.AppendLine();
        sb.AppendLine("### Köne pasportyň maglumatlary — previous booklet");
        sb.AppendLine();
        sb.AppendLine("| Column header | Write on the person row | Prints |");
        sb.AppendLine("| --- | --- | --- |");
        foreach (var column in Columns)
            sb.AppendLine($"| {column.Header} | {WriteCell(column.Previous)} | {column.PreviousPrints} |");
        sb.AppendLine();
        sb.AppendLine("### Täze pasportyň maglumatlary — new booklet");
        sb.AppendLine();
        sb.AppendLine("| Column header | Write on the person row | Prints |");
        sb.AppendLine("| --- | --- | --- |");
        foreach (var column in Columns)
            sb.AppendLine($"| {column.Header} | {WriteCell(column.Current)} | {column.CurrentPrints} |");

        sb.AppendLine();
        sb.AppendLine("Where a cell has several placeholders, keep them on the same line and separate them with a comma and a space, as in `{{.PDBT}}, {{.PCBT}}, {{.PBPL}}`.");
        sb.AppendLine();
        sb.AppendLine("**Column headers — no background color**");
        sb.AppendLine();
        sb.AppendLine("Both column-header rows stay white. Do not add a gray, yellow, or other background color to the headers. If a header cell already has a fill, remove it. Keep the header words and the borders.");
        sb.AppendLine();
        sb.AppendLine("**Pasport belgisi we möhleti**");
        sb.AppendLine();
        sb.AppendLine("On the previous-passport table write `{{.PRPN}}, {{.PRED}}`. On the new-passport table write `{{.PPN}}, {{.PPED}}`. Do not write the new passport on the previous-passport table, and do not write the previous passport on the new-passport table.");
        sb.AppendLine();
        sb.AppendLine("**Bilimi we okan ýeri**");
        sb.AppendLine();
        sb.AppendLine("Write `{{.EGIY}}` only. Do not also write `{{.EGLV}}`. `{{.EGIY}}` already prints the education level and the institution, and it prints `Çaga` for a child. Writing both leaves a leading comma when the level is empty.");
        sb.AppendLine();
        sb.AppendLine("**Wezipesi**");
        sb.AppendLine();
        sb.AppendLine("Write `{{.RGEL}}`. Do not write `{{.POSN}}`.");
        sb.AppendLine();
        sb.AppendLine("**Möhleti we gezekligi — previous-passport table**");
        sb.AppendLine();
        sb.AppendLine("Write `{{.AVCAT}}, {{.VSTD}}, {{.VEDT}}`. Do not write the visa number.");
        sb.AppendLine();
        sb.AppendLine("**Möhleti we gezekligi — new-passport table**");
        sb.AppendLine();
        sb.AppendLine("Leave these visa cells empty. Remove the yellow fill. Do not write a visa category, a visa date, or a visa number there.");
        sb.AppendLine();
        sb.AppendLine("**Doglan senesi we ýeri — new-passport table**");
        sb.AppendLine();
        sb.AppendLine("Write only `{{.PDBT}}` on the new-passport table. The previous-passport table keeps `{{.PDBT}}, {{.PCBT}}, {{.PBPL}}`.");
        sb.AppendLine();
        sb.AppendLine("**Daşary ýurtdaky salgysy**");
        sb.AppendLine();
        sb.AppendLine("Write `{{.PFAC}}, {{.PFAD}}`. Do not write `{{.PFWC}}`.");
        sb.AppendLine();
        sb.AppendLine("**Barjak serhet ýakasy**");
        sb.AppendLine();
        sb.AppendLine("Write `{{.ABZLN}}` on both tables. Do not write `{{.PBZLN}}`.");
        sb.AppendLine();
        sb.AppendLine("**Jynsy**");
        sb.AppendLine();
        sb.AppendLine("Write `{{.PGNI}}` instead of `{{.PGND}}` only when the yellow sample is the single letter `E` or `A`.");
        sb.AppendLine();
        sb.AppendLine("**Signatory — printed words**");
        sb.AppendLine();
        sb.AppendLine("The position and the name below the table stay as printed, such as `Türkmenistandaky Şahamçasynyň müdiri` and `Mehmet Çırak`. Do not replace them with `{{ds.ACPOS}}` or `{{ds.ACFNM}}`.");
        sb.AppendLine();
    }

    private static string WriteCell(string[] codes) =>
        codes.Length == 0
            ? "`leave as printed`"
            : string.Join(", ", codes.Select(static code => $"`{{{{.{code}}}}}`"));
}