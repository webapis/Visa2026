#nullable enable

using Visa2026.Module.BusinessObjects;
using Visa2026.Module.Services.UserReports;

namespace Visa2026.Module.Services.TemplateAuthoring;

/// <summary>
/// Letter placeholders for the invitation and work-permit cancellation profile
/// (code <c>cancel_invitation_wp</c>, Çakylyk we Iş Rugsatnamasyny Ýatyrmak).
/// The case-header prompt keeps this short set.
/// </summary>
public static class CancelInvitationWorkPermitLetterPrompt
{
    public const string ProfileCode = "cancel_invitation_wp";

    public const string ApplicationNumberExample = "2/-276";

    public const string ApplicationDateExample = "17.02.2026";

    public const string PersonCountExample = "1";

    public const string PersonCountWordsExample = "bir";

    public const string WorkPermitCountExample = "1";

    public const string WorkPermitCountWordsExample = "bir";

    public const string InvitationCountExample = "1";

    public const string InvitationCountWordsExample = "bir";

    private static readonly HashSet<string> LetterCodes = new(StringComparer.OrdinalIgnoreCase)
    {
        "AFNUM",
        "ADAT",
        "TPCNT",
        "TPCTX",
        "CWCNT",
        "CWCTX",
        "CICNT",
        "CICTX",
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
        "This prompt is the invitation and work-permit cancellation letter. The yellow number beside №, such as 2/-276, is the application number. Write {{ds.AFNUM}}. Leave the printed №. The yellow date, such as 17.02.2026, is the application date. Write {{ds.ADAT}}. Leave the printed ý. The person count is {{ds.TPCNT}} and the word in parentheses is {{ds.TPCTX}}, as in 1 (bir). The work-permit count next to işlemek üçin rugsatnamasyny is {{ds.CWCNT}} and {{ds.CWCTX}}, as in 1 (bir). The invitation count next to çakylygyny is {{ds.CICNT}} and {{ds.CICTX}}, as in 1 (bir). Keep the parentheses and the printed words sany. Do not use the person count for the work-permit count or the invitation count. The ministry name, the letter paragraphs, and the company letterhead stay as printed. Keep the recipient as printed: Türkmenistanyň Döwlet migrasiýa gullugynyň başlygyna. The signatory position and the signatory name stay as printed. Do not write {{ds.ACPOS}} or {{ds.ACFNM}}. Person name, passport, invitation numbers, work-permit numbers, and the sanaw are not in this letter.";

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

        if (string.Equals(code, "CWCNT", StringComparison.OrdinalIgnoreCase))
            return WorkPermitCountExample;

        if (string.Equals(code, "CWCTX", StringComparison.OrdinalIgnoreCase))
            return WorkPermitCountWordsExample;

        if (string.Equals(code, "CICNT", StringComparison.OrdinalIgnoreCase))
            return InvitationCountExample;

        if (string.Equals(code, "CICTX", StringComparison.OrdinalIgnoreCase))
            return InvitationCountWordsExample;

        return null;
    }
}
