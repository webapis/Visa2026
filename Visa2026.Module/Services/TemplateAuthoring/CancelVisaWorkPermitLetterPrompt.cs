#nullable enable

using Visa2026.Module.BusinessObjects;
using Visa2026.Module.Services.UserReports;

namespace Visa2026.Module.Services.TemplateAuthoring;

/// <summary>
/// Letter placeholders for the visa and work-permit cancellation profile
/// (code <c>cancel_visa_wp</c>, Wiza we Iş Rugsatnamany Ýatyrmak).
/// The case-header prompt keeps this short set.
/// </summary>
public static class CancelVisaWorkPermitLetterPrompt
{
    public const string ProfileCode = CancelVisaWorkPermitListPrompt.ProfileCode;

    public const string ApplicationNumberExample = "YAT-2402";

    public const string ApplicationDateExample = "24.12.2026";

    public const string PersonCountExample = "1";

    public const string PersonCountWordsExample = "bir";

    public const string VisaCountExample = "2";

    public const string VisaCountWordsExample = "iki";

    public const string WorkPermitCountExample = "2";

    public const string WorkPermitCountWordsExample = "iki";

    private static readonly HashSet<string> LetterCodes = new(StringComparer.OrdinalIgnoreCase)
    {
        "AFNUM",
        "ADAT",
        "TPCNT",
        "TPCTX",
        "CVCNT",
        "CVCTX",
        "CWCNT",
        "CWCTX",
        "ACPOS",
        "ACFNM",
    };

    public static bool Applies(ApplicationProfile? profile) =>
        profile != null
        && string.Equals(profile.Code?.Trim(), ProfileCode, StringComparison.OrdinalIgnoreCase);

    public static bool Allows(UserReportPlaceholderCatalogEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        return LetterCodes.Contains(entry.ShortCode);
    }

    public static string Guidance() =>
        "This prompt is the visa and work-permit cancellation letter. The application number, such as YAT-2402, is {{ds.AFNUM}}. The application date, such as 24.12.2026, is {{ds.ADAT}}. The person count is {{ds.TPCNT}} and the word in parentheses is {{ds.TPCTX}}, as in 1 (bir). The visa count next to wizasyny is {{ds.CVCNT}} and {{ds.CVCTX}}, as in 2 (iki). The work-permit count next to işlemek üçin rugsatnamasyny is {{ds.CWCNT}} and {{ds.CWCTX}}, as in 2 (iki). Keep the parentheses and the printed words sany. Do not use the person count for the visa count or the work-permit count. The ministry name, the letter paragraphs, and the company letterhead stay as printed. The signatory position is {{ds.ACPOS}}. The signatory name is {{ds.ACFNM}}. Person name, passport, visa numbers, and the sanaw are not in this letter.";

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
        if (string.Equals(code, "AFNUM", StringComparison.OrdinalIgnoreCase))
            return ApplicationNumberExample;

        if (string.Equals(code, "ADAT", StringComparison.OrdinalIgnoreCase))
            return ApplicationDateExample;

        if (string.Equals(code, "TPCNT", StringComparison.OrdinalIgnoreCase))
            return PersonCountExample;

        if (string.Equals(code, "TPCTX", StringComparison.OrdinalIgnoreCase))
            return PersonCountWordsExample;

        if (string.Equals(code, "CVCNT", StringComparison.OrdinalIgnoreCase))
            return VisaCountExample;

        if (string.Equals(code, "CVCTX", StringComparison.OrdinalIgnoreCase))
            return VisaCountWordsExample;

        if (string.Equals(code, "CWCNT", StringComparison.OrdinalIgnoreCase))
            return WorkPermitCountExample;

        if (string.Equals(code, "CWCTX", StringComparison.OrdinalIgnoreCase))
            return WorkPermitCountWordsExample;

        if (string.Equals(code, "ACPOS", StringComparison.OrdinalIgnoreCase))
            return "Türkmenistandaky şahamçasynyň müdiri";

        if (string.Equals(code, "ACFNM", StringComparison.OrdinalIgnoreCase))
            return "Mehmet Çırak";

        return null;
    }
}