#nullable enable

using System.Text;
using Visa2026.Module.BusinessObjects;
using Visa2026.Module.Services.UserReports;

namespace Visa2026.Module.Services.TemplateAuthoring;

/// <summary>
/// Column mapping for the invitation and work-permit cancellation ministry list
/// (Çakylyk we Iş Rugsatnamasyny Ýatyrmak).
/// The same mapping is used by the Excel list prompt and the Word list prompt.
/// Page and format rules are not here:
/// they come from the shared Excel or Word text in <see cref="TemplateAuthorPromptBuilder"/>.
/// </summary>
public static class CancelInvitationWorkPermitListPrompt
{
    public const string ProfileCode = CancelInvitationWorkPermitLetterPrompt.ProfileCode;

    private sealed record Column(string Header, string[] Codes, string Prints);

    private static readonly Column[] Columns =
    [
        new("№", ["RNUM"], "Row number"),
        new("AS-№", ["CWAB"], "Work permit AS numbers. Two linked permits print on two lines, without 1) or 2)"),
        new("Tassyk-nama belgisi", ["CWNB"], "Work permit numbers. Two linked permits print on two lines, without 1) or 2)"),
        new("Familiýasy", ["PLN"], "Last name"),
        new("Ady", ["PFNM"], "First name"),
        new("Doglan senesi", ["PDBT"], "Date of birth, such as 24.10.1994"),
        new("Doglan ýurdy", ["PCBT", "PBPL"], "Birth country and birth place, such as Türkiýe/Diyarbakır"),
        new("Pasport belgisi", ["PPN"], "Passport number"),
        new("Pasportyň möhleti", ["PPED"], "Passport expiry, such as 15.11.2029"),
        new("Hünäri we bilimi", ["EGIY"], "Education level and institution"),
        new("Hereket edýän çägi", ["CWLB"], "Work permitted location. The place prints once, without 1) or 2)"),
        new("Rugsat edilen möhleti", ["CWEB"], "Work permit end dates, such as 06.08.2026. Two linked permits print on two lines, without 1) or 2)"),
        new("Çakylyk belgisi", ["CINB"], "Invitation numbers. Two linked invitations print on two lines, without 1) or 2)"),
        new("Çakylygyň resmileşdirilen senesi", ["CISB"], "Invitation issued dates. Two linked invitations print on two lines, without 1) or 2)"),
        new("Çakylygyň möhleti tamamlanýan sene", ["CIEB"], "Invitation expiry dates. Two linked invitations print on two lines, without 1) or 2)"),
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
        sb.AppendLine("## Columns of the invitation and work-permit cancellation list");
        sb.AppendLine();
        sb.AppendLine("This is the list titled **Daşary ýurt raýatlarynyň sanawy** for **Çakylyk we Iş Rugsatnamasyny Ýatyrmak**. The same columns are used on the Excel list and the Word list. Use this table for the columns. Still show every yellow cell in the confirmation table. When a header or a sample in the file does not fit this table, show it and ask the officer.");
        sb.AppendLine();
        sb.AppendLine("When no cell in the file is yellow, treat every cell of the first person row under the column headers as yellow. If the file already has placeholders, keep the mapping in this table.");
        sb.AppendLine();
        sb.AppendLine("| Column header | Write on the person row | Prints |");
        sb.AppendLine("| --- | --- | --- |");
        foreach (var column in Columns)
            sb.AppendLine($"| {column.Header} | {WriteCell(column.Codes)} | {column.Prints} |");

        sb.AppendLine();
        sb.AppendLine("Where a cell has several placeholders, keep them on the same line. **Doglan ýurdy** joins the two values with a slash, as in `{{.PCBT}}/{{.PBPL}}`.");
        sb.AppendLine();
        sb.AppendLine("**Column headers — no background color**");
        sb.AppendLine();
        sb.AppendLine("On an Excel list, the column-header row stays white. Do not add a gray, yellow, or other background color to the headers. If a header cell already has a fill, remove it. Keep the header words and the borders.");
        sb.AppendLine();
        sb.AppendLine("**AS-№ and Tassyk-nama belgisi**");
        sb.AppendLine();
        sb.AppendLine("Write `{{.CWAB}}` under **AS-№**. Write `{{.CWNB}}` under **Tassyk-nama belgisi**. Do not swap those two columns. Do not write `{{.WPNM}}` or `{{.WPAS}}`. A saved header `Tassyknama belgisi` is the same column.");
        sb.AppendLine();
        sb.AppendLine("**Doglan senesi and Doglan ýurdy**");
        sb.AppendLine();
        sb.AppendLine("Write `{{.PDBT}}` under **Doglan senesi**. Write `{{.PCBT}}/{{.PBPL}}` under **Doglan ýurdy**. A sample such as `24.10.1994` is the birth date. A sample such as `Türkiýe/Diyarbakır` is the birth country, then the birth place.");
        sb.AppendLine();
        sb.AppendLine("When the uploaded file uses one column **Doglan senesi we ýurdy**, write `{{.PDBT}}, {{.PCBT}}/{{.PBPL}}` in that cell.");
        sb.AppendLine();
        sb.AppendLine("**Pasport belgisi and Pasportyň möhleti**");
        sb.AppendLine();
        sb.AppendLine("Write `{{.PPN}}` under **Pasport belgisi**. Write `{{.PPED}}` under **Pasportyň möhleti**. A sample such as `U32433151` is the passport number. A sample such as `15.11.2029` is the expiry.");
        sb.AppendLine();
        sb.AppendLine("When **Pasport belgisi** holds both the number and the expiry, write `{{.PPN}}, {{.PPED}}` in that cell.");
        sb.AppendLine();
        sb.AppendLine("**Hünäri we bilimi**");
        sb.AppendLine();
        sb.AppendLine("Write `{{.EGIY}}` only. Do not also write `{{.EGLV}}`. `{{.EGIY}}` already prints the education level and the institution, such as `Ýörite orta, Turbina desgasynda turba geçirijileri gurnamak we montaž işleriniň baş ussasy`. Writing both leaves a leading comma when the level is empty.");
        sb.AppendLine();
        sb.AppendLine("**Hereket edýän çägi**");
        sb.AppendLine();
        sb.AppendLine("Write `{{.CWLB}}`. Do not write `{{.WPLC}}`. The place prints once, without `1)` or `2)`, such as `Türkmenbaşy etraby`.");
        sb.AppendLine();
        sb.AppendLine("**Rugsat edilen möhleti**");
        sb.AppendLine();
        sb.AppendLine("Write `{{.CWEB}}`. The sample `06.08.2026` is the work-permit end date. Do not write `{{.CWPB}}`, `{{.CWSB}}`, `{{.WPST}}`, or `{{.WPED}}` in this column. When two work permits are linked, each end date stays on its own line, without `1)` or `2)`.");
        sb.AppendLine();
        sb.AppendLine("When a saved file has separate columns **Rugsatnamanyň başlanýan senesi** and **Rugsatnamanyň tamamlanýan senesi**, those are not the columns of this list. Show them and ask the officer.");
        sb.AppendLine();
        sb.AppendLine("**Invitation columns**");
        sb.AppendLine();
        sb.AppendLine("Write `{{.CINB}}`, `{{.CISB}}`, and `{{.CIEB}}` as the column table says. Do not write the single-invitation codes `{{.INVN}}`, `{{.INVS}}`, or `{{.INVE}}`. A sample such as `CO302567`, `09.02.2026`, and `08.05.2026` is one invitation. When two invitations are linked, each of those cells prints both values on two lines, without `1)` or `2)`.");
        sb.AppendLine();
        sb.AppendLine("**No 1) or 2)**");
        sb.AppendLine();
        sb.AppendLine("Do not write `1)` or `2)` in any cell. When two work permits or two invitations are linked, each value stays on its own line without an order number. The placeholders print that way on this list, so write only the placeholder.");
        sb.AppendLine();
        sb.AppendLine("**Signatory — printed words**");
        sb.AppendLine();
        sb.AppendLine("The position and the name below the table stay as printed, such as `Türkmenistandaky Şahamçasynyň müdiri` and `Mehmet Çırak`, also when a saved file already has `{{ds.ACPOS}}` or `{{ds.ACFNM}}` there. Remove only a yellow fill. Do not write `{{ds.ACPOS}}`, `{{.ACPOS}}`, `{{ds.ACFNM}}`, or `{{.ACFNM}}`.");
        sb.AppendLine();
    }

    private static string WriteCell(string[] codes) =>
        string.Join(", ", codes.Select(static code => $"`{{{{.{code}}}}}`"));
}