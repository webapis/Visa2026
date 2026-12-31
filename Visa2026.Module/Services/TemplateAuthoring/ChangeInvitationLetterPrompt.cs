#nullable enable

using Visa2026.Module.BusinessObjects;
using Visa2026.Module.Services.UserReports;

namespace Visa2026.Module.Services.TemplateAuthoring;

/// <summary>
/// Letter placeholders for the change-invitation profile (code <c>change_invitation</c>,
/// Çakylygy üýtgetmek). The case-header prompt keeps this short set.
/// The Word and Excel list prompts keep the profile's person-row placeholders.
/// </summary>
public static class ChangeInvitationLetterPrompt
{
    public const string ProfileCode = "change_invitation";

    public const string ApplicationNumberExample = "3/-352";

    public const string ApplicationDateExample = "02.03.2026";

    public const string PersonCountExample = "1";

    public const string PersonCountWordsExample = "bir";

    public const string InvitationDateExample = "26.02.2026";

    public const string InvitationNumberExample = "CO0205017";

    private static readonly HashSet<string> LetterCodes = new(StringComparer.OrdinalIgnoreCase)
    {
        "AFNUM",
        "ADAT",
        "TPCNT",
        "TPCTX",
        "INVS",
        "INVN",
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
        "This prompt is the change-invitation letter. The yellow number beside №, such as 3/-352, is the application number. Write {{ds.AFNUM}}. Leave the printed №. The yellow date, such as 02.03.2026, is the application date. Write {{ds.ADAT}}. Leave the printed ý. A count such as 1 (bir) is the person count: write {{ds.TPCNT}} for the digit and {{ds.TPCTX}} for the word in parentheses. Keep the parentheses and the word sany. The yellow date before senede resmileşdirilen, such as 26.02.2026, is the invitation issued date. Write {{ds.INVS}}. Do not write {{.INVS}}. The yellow number before belgili çakylygyny, such as CO0205017, is the invitation number. Write {{ds.INVN}}. One invitation belongs to the case. The ministry name, the letter paragraphs, and the company letterhead stay as printed. The signatory position and the signatory name stay as printed. Do not write {{ds.ACPOS}} or {{ds.ACFNM}}. Person name, passport, and the sanaw are not in this letter.";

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

        if (string.Equals(code, "INVS", StringComparison.OrdinalIgnoreCase))
            return InvitationDateExample;

        if (string.Equals(code, "INVN", StringComparison.OrdinalIgnoreCase))
            return InvitationNumberExample;

        return null;
    }
}
