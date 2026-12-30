#nullable enable

using Visa2026.Module.BusinessObjects;
using Visa2026.Module.Services.UserReports;

namespace Visa2026.Module.Services.TemplateAuthoring;

/// <summary>
/// Letter placeholders for the passport-change profile (code <c>pasport_change</c>,
/// Wizany KP>Täze Pasporta Geçirmek). The case-header prompt keeps this short set.
/// The Word and Excel list prompts keep the profile's person-row placeholders.
/// </summary>
public static class PassportChangeLetterPrompt
{
    public const string ProfileCode = PassportChangeListPrompt.ProfileCode;

    public const string ApplicationNumberExample = "12/-2489";

    public const string ApplicationDateExample = "22.12.2026";

    public const string PersonCountExample = "1";

    public const string PersonCountWordsExample = "bir";

    private static readonly HashSet<string> LetterCodes = new(StringComparer.OrdinalIgnoreCase)
    {
        "AFNUM",
        "ADAT",
        "TPCNT",
        "TPCTX",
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
        "This prompt is the passport-change letter. The yellow number beside №, such as 12/-2489, is the application number. Write {{ds.AFNUM}}. Leave the printed №. The yellow date, such as 22.12.2026, is the application date. Write {{ds.ADAT}}. Leave the printed ý. A count such as 1(bir) is the person count: write {{ds.TPCNT}} for the digit and {{ds.TPCTX}} for the word in parentheses. Keep the parentheses and the word sany. The ministry name, the letter paragraphs, and the company letterhead stay as printed. The signatory position and the signatory name stay as printed. Do not write {{ds.ACPOS}} or {{ds.ACFNM}}. Person name, passport, and the sanaw are not in this letter.";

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

        return null;
    }
}