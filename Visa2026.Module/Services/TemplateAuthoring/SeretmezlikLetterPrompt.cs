#nullable enable

using Visa2026.Module.BusinessObjects;
using Visa2026.Module.Services.UserReports;

namespace Visa2026.Module.Services.TemplateAuthoring;

/// <summary>
/// Case and people letter for Seretmezlik (code <c>seretmezlik</c>).
/// The header is the Seretmezlik case. The body names the source case and lists the linked people.
/// </summary>
public static class SeretmezlikLetterPrompt
{
    public const string ProfileCode = "seretmezlik";

    public const string ApplicationNumberExample = "02/-06";

    public const string ApplicationDateExample = "10.02.2026";

    public const string SourceNumberExample = "7/3722";

    public const string SourceDateExample = "22.09.2026";

    public const string SourceVisaPeriodExample = "6 (alty) aý";

    public const string SourcePersonCountExample = "16";

    public const string PersonNameExample = "Celil Kocaeli";

    public const string PassportExample = "U32377166";

    public const string RowNumberExample = "1";

    private static readonly HashSet<string> LetterCodes = new(StringComparer.OrdinalIgnoreCase)
    {
        "AFNUM",
        "ADAT",
        "SRNUM",
        "SRDAT",
        "SRVPR",
        "SRCNT",
        "RNUM",
        "PFN",
        "PPN",
    };

    private static readonly HashSet<string> SourceCodes = new(StringComparer.OrdinalIgnoreCase)
    {
        "SRNUM",
        "SRDAT",
        "SRVPR",
        "SRCNT",
    };

    public static bool Applies(ApplicationProfile? profile) =>
        profile != null
        && (string.Equals(profile.Code?.Trim(), ProfileCode, StringComparison.OrdinalIgnoreCase)
            || ApplicationProfileConfigurationResolver.IsSeretmezlikProfile(profile));

    public static bool IsSourceCode(string? shortCode) =>
        !string.IsNullOrWhiteSpace(shortCode) && SourceCodes.Contains(shortCode.Trim());

    public static bool Allows(UserReportPlaceholderCatalogEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        return LetterCodes.Contains(entry.ShortCode);
    }

    public static string Guidance() =>
        "This prompt is the Seretmezlik letter. Data is Case and people. The yellow number beside №, such as 02/-06, is the Seretmezlik case number. Write {{ds.AFNUM}}. Leave the printed №. The yellow date under that number, such as 10.02.2026, is the Seretmezlik case date. Write {{ds.ADAT}}. Leave the printed ý. The yellow date in the body, such as 22.09.2026, is the date of the chosen ministry process on the source application the person is linked from. Write {{ds.SRDAT}}. Leave the printed ý. The yellow number 7/3722 is the result number of that ministry process. Write {{ds.SRNUM}}. A stay such as 6 (alty) aý is the visa period of that source application. Write {{ds.SRVPR}}. That placeholder already includes the number, the word in parentheses, and aý. Do not write {{ds.VPER}}. The yellow 16 is the total of people on the source application, even when only some of them are linked to Seretmezlik. Write {{ds.SRCNT}}. Do not write {{ds.TPCNT}}. Each linked person is one numbered line, such as 1. Celil Kocaeli-U32377166. On that line write {{.RNUM}}. {{.PFN}}-{{.PPN}}. Keep the first person line and delete later sample person lines. Put {{#ds.rows}} in its own paragraph immediately before that line, and {{/ds.rows}} in its own paragraph immediately after it. The recipient, the contractor ministry name, the visa and work-permit extension sentence, and the signatory stay as printed. Do not write {{ds.ACPOS}} or {{ds.ACFNM}}.";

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
        if (string.Equals(code, "SRNUM", StringComparison.OrdinalIgnoreCase))
            return SourceNumberExample;
        if (string.Equals(code, "SRDAT", StringComparison.OrdinalIgnoreCase))
            return SourceDateExample;
        if (string.Equals(code, "SRVPR", StringComparison.OrdinalIgnoreCase))
            return SourceVisaPeriodExample;
        if (string.Equals(code, "SRCNT", StringComparison.OrdinalIgnoreCase))
            return SourcePersonCountExample;
        if (string.Equals(code, "RNUM", StringComparison.OrdinalIgnoreCase))
            return RowNumberExample;
        if (string.Equals(code, "PFN", StringComparison.OrdinalIgnoreCase))
            return PersonNameExample;
        if (string.Equals(code, "PPN", StringComparison.OrdinalIgnoreCase))
            return PassportExample;
        return null;
    }
}