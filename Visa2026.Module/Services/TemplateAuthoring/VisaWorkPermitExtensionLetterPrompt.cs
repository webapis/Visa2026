#nullable enable

using Visa2026.Module.BusinessObjects;
using Visa2026.Module.Services.UserReports;

namespace Visa2026.Module.Services.TemplateAuthoring;

/// <summary>
/// Letter placeholders for the visa and work permit extension profile (code <c>extend_visa_wp</c>,
/// Wiza we Iş Rugsatnamasyny Uzaltmak). The case-header prompt keeps this short set.
/// The Word and Excel list prompts keep the profile's person-row placeholders.
/// </summary>
public static class VisaWorkPermitExtensionLetterPrompt
{
    public const string ProfileCode = "extend_visa_wp";

    public const string VisaPeriodExample = "6 (alty) aý";

    public const string ApplicationNumberExample = "12/-2197";

    public const string ApplicationDateExample = "14.12.2026";

    public const string PersonCountExample = "2";

    public const string PersonCountWordsExample = "iki";

    private static readonly HashSet<string> LetterCodes = new(StringComparer.OrdinalIgnoreCase)
    {
        "AFNUM",
        "ADAT",
        "Urgency_NameTm",
        "VPER",
        "VCAT",
        "TPCNT",
        "TPCTX",
    };

    public static bool Applies(ApplicationProfile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);
        return string.Equals(profile.Code, ProfileCode, StringComparison.OrdinalIgnoreCase);
    }

    public static bool Allows(UserReportPlaceholderCatalogEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        if (LetterCodes.Contains(entry.ShortCode))
            return true;

        return entry.RelatedBo is UserReportPlaceholderRelatedBo.CompanyProfile
            or UserReportPlaceholderRelatedBo.CompanySignatory
            or UserReportPlaceholderRelatedBo.AuthorizedRepresentative;
    }

    /// <summary>
    /// Case border zone and case work permit location only prefill the Linked Records dialog.
    /// Lists print the linked person's value (<c>PBZLN</c>, <c>PWPLC</c>), so these are not offered.
    /// </summary>
    public static bool IsCasePrefillLocation(UserReportPlaceholderCatalogEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        return string.Equals(entry.ShortCode, "ABZLN", StringComparison.OrdinalIgnoreCase)
            || string.Equals(entry.ShortCode, "AWPLC", StringComparison.OrdinalIgnoreCase);
    }

    public static void AppendListRules(System.Text.StringBuilder sb)
    {
        ArgumentNullException.ThrowIfNull(sb);
        sb.AppendLine("**Barjak hereket çägi — linked record**");
        sb.AppendLine();
        sb.AppendLine("That column is **Soralýan iş rugsady ýeri** on the linked person, not the case work permit location and not the locations on the work permit already issued. It can differ from person to person. On the data row write `{{.PWPLC}}`. Do not write `{{.AWPLC}}` or `{{.WPLC}}`. `{{.AWPLC}}` prints the case work permit location, the same place on every row. `{{.WPLC}}` prints the locations on the issued work permit.");
        sb.AppendLine();
        sb.AppendLine("**Möhleti we gezekligi — this person's visa**");
        sb.AppendLine();
        sb.AppendLine("The yellow text is that person's linked visa: the start date, the end date, the visa number, and the category. Write `{{.VSTD}}`, `{{.VEDT}}`, `{{.VNUM}}`, and `{{.VCTM}}` in the order they appear in the cell. Keep the parentheses around the visa number when the sample has them. Do not write `{{.AVPRD}}` or `{{.AVCAT}}`. Those print the visa this case asks for, the same words on every row.");
        sb.AppendLine();
    }

    public static string Guidance() =>
        "This prompt is the visa and work permit extension letter. The yellow number beside №, such as 12/-2197, is the application number. Write {{ds.AFNUM}}. Leave the printed №. The yellow date, such as 14.12.2026, is the application date. Write {{ds.ADAT}}. Leave the printed ý. A count such as 2 (iki) is the person count: write {{ds.TPCNT}} for the digit and {{ds.TPCTX}} for the word in parentheses. Keep the parentheses and the word sany. A stay such as 6 (alty) aý is the visa period. Write {{ds.VPER}}. That placeholder already includes the number, the word in parentheses, and aý. köp gezeklik is the visa category. Write {{ds.VCAT}}. Adaty tertipde! is the urgency. Write {{ds.Urgency_NameTm}}. The ministry name, the contract paragraph, and the company name in the letter stay as printed. Person name, passport, and the sanaw are not in this table. Leave that yellow text as printed.";

    public static IReadOnlyList<TemplateAuthorPromptPlaceholderTable> WithLetterExamples(
        IReadOnlyList<TemplateAuthorPromptPlaceholderTable> tables)
    {
        ArgumentNullException.ThrowIfNull(tables);
        return tables.Select(WithLetterExamples).ToList();
    }

    private static TemplateAuthorPromptPlaceholderTable WithLetterExamples(
        TemplateAuthorPromptPlaceholderTable table) =>
        new()
        {
            Heading = table.Heading,
            HeadingKey = table.HeadingKey,
            ExcelColumns = table.ExcelColumns,
            Rows = table.Rows.Select(static row =>
            {
                var example = ExampleFor(row.Code);
                if (example == null)
                    return row;

                return new TemplateAuthorPromptPlaceholderRow
                {
                    Code = row.Code,
                    Write = row.Write,
                    Outside = row.Outside,
                    English = row.English,
                    Turkmen = row.Turkmen,
                    Example = example,
                };
            }).ToList(),
        };

    private static string? ExampleFor(string code)
    {
        if (string.Equals(code, "VPER", StringComparison.OrdinalIgnoreCase))
            return VisaPeriodExample;

        if (string.Equals(code, "AFNUM", StringComparison.OrdinalIgnoreCase))
            return ApplicationNumberExample;

        if (string.Equals(code, "ADAT", StringComparison.OrdinalIgnoreCase))
            return ApplicationDateExample;

        if (string.Equals(code, "TPCNT", StringComparison.OrdinalIgnoreCase))
            return PersonCountExample;

        if (string.Equals(code, "TPCTX", StringComparison.OrdinalIgnoreCase))
            return PersonCountWordsExample;

        return null;
    }
}
