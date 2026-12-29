#nullable enable

using System.Text;
using Visa2026.Module.BusinessObjects;

namespace Visa2026.Module.Services.TemplateAuthoring;

/// <summary>The two layouts of the Gurluşyk list.</summary>
public enum GurlusykListVariant
{
    /// <summary>With Çagyrýan Tarap and a signatory below the table.</summary>
    Letter = 0,

    /// <summary>With the project lines above the table, without Çagyrýan Tarap and without a signatory.</summary>
    Elektron = 1,
}

/// <summary>
/// Column mapping for the Gurluşyk ministry list (Ylalaşylan daşary ýurt raýatlarynyň sanawy).
/// Offered on the visa and work permit extension profile and on the invitation and work permit profile.
/// Page and format rules are not here:
/// they come from the shared Excel text in <see cref="TemplateAuthorPromptBuilder"/>.
/// </summary>
public static class GurlusykListPrompt
{
    /// <summary>Çakylyk we Iş Rugsatnamasyny Almak. Its people have no linked visa.</summary>
    public const string InvitationWorkPermitProfileCode = "get_invitation_wp";

    public const string InvitingPartyText = "“Çalık Enerji Sanaýi ve Ticaret A.Ş” kompaniýasy";

    private sealed record Column(string Header, string[] Lines, string Prints);

    private static readonly Column[] Columns =
    [
        new("№", ["RNUM"], "Row number"),
        new("Familiýasy", ["PLN"], "Last name"),
        new("Ady", ["PFNM"], "First name"),
        new("Doglan senesi we ýeri", ["PDBT", "PCBT", "PBPL"], "Date of birth, birth country, birth place"),
        new("Jynsy", ["PGND"], "Gender, the full word"),
        new("Raýatlygy", ["PNAT"], "Citizenship code, such as TUR"),
        new("Pasport belgisi we möhleti", ["PPN", "PPED"], "Passport number, expiry date"),
        new("Bilimi we okan ýeri", ["EGLV", "EGIN"], "Education level, institution"),
        new("Bilimine görä hünäri", ["EGSP"], "Specialty"),
        new("Wezipesi", ["POSN"], "Position"),
        new("Gelmeginiň maksady", ["WDUT"], "The work duty on the linked person"),
    ];

    private const string LetterVisaHeader = "Möhleti we gezekligi";

    private const string ElektronVisaHeader = "Soralýan wizanyň (çakylygyň) möhleti we gezekligi";

    private static readonly Column PersonVisaColumn =
        new(LetterVisaHeader, ["VSTD", "VEDT", "VNUM", "VCTM"], "The person's linked visa: start, end, number, category");

    private static readonly Column RequestedVisaColumn =
        new(LetterVisaHeader, ["AVPRD", "AVCAT"], "The visa this case asks for: period, category");

    public static bool Applies(ApplicationProfile? profile) =>
        profile != null
        && (VisaWorkPermitExtensionLetterPrompt.Applies(profile)
            || string.Equals(profile.Code?.Trim(), InvitationWorkPermitProfileCode, StringComparison.OrdinalIgnoreCase));

    /// <summary>Every placeholder this list writes.</summary>
    /// <param name="personVisa">True prints the person's linked visa; false prints the visa the case asks for.</param>
    public static IReadOnlyList<string> Codes(bool personVisa) =>
        ColumnsFor(personVisa).SelectMany(static column => column.Lines).ToList();

    private static IEnumerable<Column> ColumnsFor(bool personVisa) =>
        Columns.Append(personVisa ? PersonVisaColumn : RequestedVisaColumn);

    public static void AppendRules(StringBuilder sb, bool personVisa, GurlusykListVariant variant)
    {
        ArgumentNullException.ThrowIfNull(sb);
        var elektron = variant == GurlusykListVariant.Elektron;
        var visaHeader = elektron ? ElektronVisaHeader : LetterVisaHeader;
        sb.AppendLine("## Columns of the Gurluşyk list");
        sb.AppendLine();
        sb.AppendLine("This is the list for the construction ministry (Gurluşyk), titled **Ylalaşylan daşary ýurt raýatlarynyň SANAWY**. The title can have more words before it. Use this table for its columns. Still show every yellow cell in the confirmation table. When a header or a sample in the file does not fit this table, show it and ask the officer.");
        sb.AppendLine();
        sb.AppendLine("When no cell in the file is yellow, treat every cell of the first person row under the column headers as yellow.");
        sb.AppendLine();
        sb.AppendLine("| Column header | Write on the person row | Prints |");
        sb.AppendLine("| --- | --- | --- |");
        foreach (var column in ColumnsFor(personVisa))
            sb.AppendLine($"| {(column.Header == LetterVisaHeader ? visaHeader : column.Header)} | {string.Join(", ", column.Lines.Select(static code => $"`{Token(code)}`"))} | {column.Prints} |");
        if (!elektron)
            sb.AppendLine($"| Çagyrýan Tarap | `leave as printed` | {InvitingPartyText} |");
        sb.AppendLine();
        sb.AppendLine("Where the table shows several placeholders, each one starts on its own line inside the cell. Put a period after `{{.EGLV}}`.");
        sb.AppendLine();
        if (!elektron)
        {
            sb.AppendLine("**Çagyrýan Tarap — printed words**");
            sb.AppendLine();
            sb.AppendLine($"Every person row prints the same words. Keep `{InvitingPartyText}` exactly as it is and remove only the yellow fill. Do not write a company placeholder.");
            sb.AppendLine();
        }

        sb.AppendLine("**Gelmeginiň maksady — linked record**");
        sb.AppendLine();
        sb.AppendLine("The long text describes this person's work. It differs from person to person. Write `{{.WDUT}}`. Do not copy the sample text and do not write `{{.POSN}}` there.");
        sb.AppendLine();
        sb.AppendLine("**Gelmeginiň maksady — column width**");
        sb.AppendLine();
        sb.AppendLine(elektron
            ? "Set the width of this column to 68.6, the same as the marked file. Visa2026 keeps that width when the list is generated. Do not narrow it to the longest word."
            : "Set the width of this column to 59.86, the same as the marked file. Visa2026 keeps that width when the list is generated. Do not narrow it to the longest word.");
        sb.AppendLine();
        if (personVisa)
            AppendPersonVisa(sb, visaHeader, elektron);
        else
            AppendRequestedVisa(sb, visaHeader);
        sb.AppendLine("**Jynsy**");
        sb.AppendLine();
        sb.AppendLine("Write `{{.PGNI}}` instead of `{{.PGND}}` only when the yellow sample is the single letter `E` or `A`.");
        sb.AppendLine();
        if (elektron)
            AppendProjectLines(sb);
        else
            AppendLetterHeadingAndSignatory(sb);
    }

    private static void AppendProjectLines(StringBuilder sb)
    {
        sb.AppendLine("**Project lines above the table — printed words**");
        sb.AppendLine();
        sb.AppendLine("The lines `Buýrujy`, `Potratçy`, `Obýektiň ady`, `Kararyň senesi, belgisi`, and `Şertnamanyň senesi we belgisi, möhleti` describe the project of this file. Keep each line exactly as printed, also when it is yellow, and remove only the yellow fill. Do not write a placeholder there, not even for the company in `Potratçy`. A line with nothing after the colon stays that way.");
        sb.AppendLine();
        sb.AppendLine("**Title and column headers — extra spaces**");
        sb.AppendLine();
        sb.AppendLine("Replace a long run of spaces inside the title or a column header with one space, and remove an empty line at the end of that cell. Keep every word. Keep the alignment.");
        sb.AppendLine();
        sb.AppendLine("**Signatory**");
        sb.AppendLine();
        sb.AppendLine("This list has no signatory below the table. Do not add one.");
        sb.AppendLine();
    }

    private static void AppendLetterHeadingAndSignatory(StringBuilder sb)
    {
        sb.AppendLine("**Letter heading and list title — alignment**");
        sb.AppendLine();
        sb.AppendLine("These two cells are positioned with long runs of spaces, which break the lines when Visa2026 fits the columns. This is the one place where alignment changes. Remove the spaces at the start of each line. Align the letter heading to the right and the list title to the center. In the date line keep the empty space inside each pair of quotation marks, and leave no more than ten spaces before `belgili`. Keep every word and every line.");
        sb.AppendLine();
        sb.AppendLine("**Signatory — printed words**");
        sb.AppendLine();
        sb.AppendLine("The position and the name below the table stay as printed. Do not replace them with `{{ds.ACPOS}}` or `{{ds.ACFNM}}`.");
        sb.AppendLine();
    }

    private static void AppendPersonVisa(StringBuilder sb, string header, bool elektron)
    {
        sb.AppendLine($"**{header} — this person's visa**");
        sb.AppendLine();
        if (elektron)
        {
            sb.AppendLine("The header says requested visa (`Soralýan`), but the sample is that person's own visa: dates and a visa number. The sample decides. You do not need to ask about this column.");
            sb.AppendLine();
        }

        sb.AppendLine("Keep the parentheses around the visa number:");
        sb.AppendLine();
        sb.AppendLine("```");
        sb.AppendLine("{{.VSTD}}");
        sb.AppendLine("{{.VEDT}}");
        sb.AppendLine("({{.VNUM}})");
        sb.AppendLine("{{.VCTM}}");
        sb.AppendLine("```");
        sb.AppendLine();
        sb.AppendLine("Do not write `{{.AVPRD}}` or `{{.AVCAT}}`. Those print the visa this case asks for, the same words on every row.");
        sb.AppendLine();
    }

    private static void AppendRequestedVisa(StringBuilder sb, string header)
    {
        sb.AppendLine($"**{header} — the case request**");
        sb.AppendLine();
        sb.AppendLine("The yellow text is the visa this case asks for, such as `Çakylyk, 1 (bir) aý, köp gezeklik`. It is the same on every person row. Write three lines, each starting on its own line:");
        sb.AppendLine();
        sb.AppendLine("```");
        sb.AppendLine("Çakylyk,");
        sb.AppendLine("{{.AVPRD}},");
        sb.AppendLine("{{.AVCAT}}");
        sb.AppendLine("```");
        sb.AppendLine();
        sb.AppendLine("`Çakylyk,` is printed words, not a placeholder. `{{.AVPRD}}` already includes the word aý or gün. When the marked file is an extension list and the sample shows visa dates and a visa number, replace the whole sample with these same three lines. An invited person has no visa yet, so do not write visa dates or a visa number.");
        sb.AppendLine();
    }

    private static string Token(string code) => code == "VNUM" ? "({{.VNUM}})" : "{{." + code + "}}";
}