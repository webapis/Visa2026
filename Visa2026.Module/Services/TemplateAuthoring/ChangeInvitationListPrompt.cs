#nullable enable

using System.Text;
using Visa2026.Module.BusinessObjects;

namespace Visa2026.Module.Services.TemplateAuthoring;

/// <summary>
/// Column mapping for the change-invitation ministry list (Çakylygy üýtgetmek).
/// The same mapping is used by the Excel list prompt and the Word list prompt.
/// Page and format rules are not here:
/// they come from the shared Excel or Word text in <see cref="TemplateAuthorPromptBuilder"/>.
/// </summary>
public static class ChangeInvitationListPrompt
{
    public const string ProfileCode = ChangeInvitationLetterPrompt.ProfileCode;

    private sealed record Column(string Header, string[] Codes, string Prints);

    private static readonly Column[] Columns =
    [
        new("№", ["RNUM"], "Row number"),
        new("Familiýasy", ["PLN"], "Last name"),
        new("Ady", ["PFNM"], "First name"),
        new("Doglan senesi we ýeri", ["PDBT", "PCBT", "PBPL"], "Date of birth, birth country, and birth place, each on its own line"),
        new("Jynsy", ["PGND"], "Gender, the full word, such as Erkek"),
        new("Raýatlygy", ["PNAT"], "Citizenship code, such as TUR"),
        new("Pasport belgisi we möhleti", ["PPN", "PPED"], "Passport number, then the expiry date, each on its own line"),
        new("Bilimi we okan ýeri", ["EGIY"], "Education level and institution, or Çaga for a child"),
        new("Bilimine görä hünäri", ["FMESP"], "Specialty, or Çaga for a child"),
        new("Wezipesi", ["RGEL"], "The person's position. A family member prints the sponsor's position, name, and relationship"),
        new("Türkmenistandaky salgysy", ["ADRS"], "Address 1, then Address 2 when the linked person has one"),
        new("Daşary ýurtdaky salgysy", ["PFAC", "PFAD"], "Foreign address country code, then the address, such as TUR, İstiklal mah."),
        new("Barjak serhet ýakasy", ["PBZLN"], "Border zone saved on the linked person. Prints Ýok when the saved zone is Ýok"),
    ];

    public static bool Applies(ApplicationProfile? profile) =>
        profile != null
        && string.Equals(profile.Code?.Trim(), ProfileCode, StringComparison.OrdinalIgnoreCase);

    /// <summary>Every placeholder this list writes.</summary>
    public static IReadOnlyList<string> Codes() =>
        Columns.SelectMany(static column => column.Codes)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

    public static void AppendExcelLoopRules(StringBuilder sb)
    {
        ArgumentNullException.ThrowIfNull(sb);
        sb.AppendLine("- Keep a single data row. Delete extra sample person rows.");
        sb.AppendLine("- On that data row, write person placeholders as the column table below (`{{.CODE}}`).");
        sb.AppendLine("- Put `{{#ds.rows}}` at the start of the first cell of that data row, before the placeholder already in the cell.");
        sb.AppendLine("- Put `{{/ds.rows}}` in an empty cell on the **next** row. Visa2026 deletes that row after the merge.");
        sb.AppendLine("- Do not merge cells on the data row.");
        sb.AppendLine("- The column-header row has **no background color**. Remove any gray or other fill from those header cells and leave them white. Keep the borders.");
        sb.AppendLine("- The signatory below the table stays as printed words. Do not put `{{#ds.rows}}` in the footer, and do not replace the signatory with `{{ds.ACPOS}}`, `{{.ACPOS}}`, `{{ds.ACFNM}}`, or `{{.ACFNM}}`.");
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
        sb.AppendLine("- The signatory below the table stays as printed words. Do not put `{{#ds.rows}}` in the footer, and do not replace the signatory with `{{ds.ACPOS}}`, `{{.ACPOS}}`, `{{ds.ACFNM}}`, or `{{.ACFNM}}`.");
        sb.AppendLine("- Do not write `{{IMAGE:…}}` on this list.");
        sb.AppendLine("- Do not write `{{ds.CODE}}` on the person row.");
    }

    public static void AppendRules(StringBuilder sb)
    {
        ArgumentNullException.ThrowIfNull(sb);
        sb.AppendLine("## Columns of the change-invitation list");
        sb.AppendLine();
        sb.AppendLine("This is the list titled **Daşary ýurt raýatynyň sanawy** for **Çakylygy üýtgetmek**. The same columns are used on the Excel list and the Word list. Use this table for the columns. Still show every yellow cell in the confirmation table. When a header or a sample in the file does not fit this table, show it and ask the officer.");
        sb.AppendLine();
        sb.AppendLine("When no cell in the file is yellow, treat every cell of the first person row under the column headers as yellow. If the file already has placeholders, keep the mapping in this table.");
        sb.AppendLine();
        sb.AppendLine("| Column header | Write on the person row | Prints |");
        sb.AppendLine("| --- | --- | --- |");
        foreach (var column in Columns)
            sb.AppendLine($"| {column.Header} | {WriteCell(column.Codes)} | {column.Prints} |");

        sb.AppendLine();
        sb.AppendLine("**Doglan senesi we ýeri**");
        sb.AppendLine();
        sb.AppendLine("Write `{{.PDBT}}`, `{{.PCBT}}`, and `{{.PBPL}}`, each on its own line inside the cell. A sample such as `01.02.1984`, then `Türkiye/`, then `Osmaniye`, is those three values.");
        sb.AppendLine();
        sb.AppendLine("**Jynsy**");
        sb.AppendLine();
        sb.AppendLine("Write `{{.PGND}}`. The sample `Erkek` is the full word. Write `{{.PGNI}}` only when the yellow sample is the single letter `E` or `A`.");
        sb.AppendLine();
        sb.AppendLine("**Pasport belgisi we möhleti**");
        sb.AppendLine();
        sb.AppendLine("Write `{{.PPN}}`, then `{{.PPED}}`, each on its own line. A sample such as `U39672636` and `14.07.2028` is the current passport.");
        sb.AppendLine();
        sb.AppendLine("**Bilimi we okan ýeri**");
        sb.AppendLine();
        sb.AppendLine("Write `{{.EGIY}}` only. Do not also write `{{.EGLV}}` or `{{.EGIN}}`. `{{.EGIY}}` already prints the education level and the institution, such as `Ýörite orta, Anadolu ýörite orta hünärmenlik mekdebi`, and it prints `Çaga` for a child. Writing the level beside it leaves a leading comma when the level is empty.");
        sb.AppendLine();
        sb.AppendLine("**Bilimine görä hünäri**");
        sb.AppendLine();
        sb.AppendLine("Write `{{.FMESP}}`. Do not write `{{.EGSP}}`. A child prints `Çaga`. An employee prints the specialty, such as `Mehanika tehnologiýasy`. An adult family member with no specialty prints `Orta bilim`.");
        sb.AppendLine();
        sb.AppendLine("**Wezipesi**");
        sb.AppendLine();
        sb.AppendLine("Write `{{.RGEL}}`. Do not write `{{.POSN}}` or `{{.WDUT}}`. A sample such as `Boýag gumlama boýunça baş ussa` is the person's position. A family member prints the sponsor's position, name, and relationship.");
        sb.AppendLine();
        sb.AppendLine("**Türkmenistandaky salgysy**");
        sb.AppendLine();
        sb.AppendLine("Write `{{.ADRS}}` only. That prints Address 1, then Address 2 when the linked person has one. Do not write `{{.ADR1}}`, `{{.ADR2}}`, or `{{.BTAD}}`.");
        sb.AppendLine();
        sb.AppendLine("**Daşary ýurtdaky salgysy**");
        sb.AppendLine();
        sb.AppendLine("Write `{{.PFAC}}, {{.PFAD}}` on one line. A sample such as `TUR, İstiklal mah. …` is the country code, then the address.");
        sb.AppendLine();
        sb.AppendLine("**Barjak serhet ýakasy**");
        sb.AppendLine();
        sb.AppendLine("Write `{{.PBZLN}}`. Do not write `{{.ABZLN}}`. The sample `ýok` is the border zone saved on the linked person. `Ýok` is a filled value. An empty zone stays missing on the Linked Person dialog.");
        sb.AppendLine();
        sb.AppendLine("**Signatory — printed words**");
        sb.AppendLine();
        sb.AppendLine("The position and the name below the table stay as printed, such as `Türkmenistandaky Şahamçasynyň müdiri` and `Mehmet Çırak`, also when a saved file already has `{{ds.ACPOS}}` or `{{ds.ACFNM}}` there. Remove only a yellow fill. Do not write `{{ds.ACPOS}}`, `{{.ACPOS}}`, `{{ds.ACFNM}}`, or `{{.ACFNM}}`.");
        sb.AppendLine();
        sb.AppendLine("**Column headers — no background color**");
        sb.AppendLine();
        sb.AppendLine("On an Excel list, the column-header row stays white. Do not add a gray, yellow, or other background color to the headers. If a header cell already has a fill, remove it. Keep the header words and the borders.");
        sb.AppendLine();
    }

    private static string WriteCell(string[] codes) =>
        string.Join(", ", codes.Select(static code => $"`{{{{.{code}}}}}`"));
}
