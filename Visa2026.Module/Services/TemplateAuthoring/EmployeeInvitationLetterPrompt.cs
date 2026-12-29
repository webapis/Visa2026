#nullable enable

using Visa2026.Module.BusinessObjects;
using Visa2026.Module.Services.UserReports;

namespace Visa2026.Module.Services.TemplateAuthoring;

/// <summary>
/// Letter placeholders for the employee invitation profile (code <c>get_invitation</c>,
/// Çakylyk Almak). Word prompts keep this short set. The Excel list prompt keeps the
/// profile's person-row placeholders so a sanaw can be mapped. Other profiles are unchanged.
/// </summary>
public static class EmployeeInvitationLetterPrompt
{
    public const string ProfileCode = "get_invitation";

    public const string VisaPeriodExample = "30 (otuz) gün";

    public const string ApplicationNumberExample = "11/-2271";

    private static readonly HashSet<string> LetterCodes = new(StringComparer.OrdinalIgnoreCase)
    {
        "AFNUM",
        "AFNN",
        "ADAT",
        "AVDAT",
        "Urgency_NameTm",
        "VPER",
        "AVPRD",
        "VCAT",
        "AVCAT",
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

    public static string? Guidance(TemplateAuthorPromptShape shape) => shape switch
    {
        TemplateAuthorPromptShape.ExcelList => null,
        TemplateAuthorPromptShape.WordList => null,
        TemplateAuthorPromptShape.Borcnama => null,
        TemplateAuthorPromptShape.OneDocumentPerPerson =>
            "This prompt is the employee invitation letter. The yellow number beside №, such as 11/-2271, is the application number. On a person row write {{.AFNN}}. Leave the printed №. A stay such as 30 (otuz) gün is the visa period. On a person row write {{.AVPRD}}. That placeholder already includes the word gün. Person name, passport, education, position, and address are not in this table. Leave that yellow text as printed.",
        TemplateAuthorPromptShape.HeaderWithPeopleList =>
            "This prompt is the employee invitation letter. The yellow number beside № in the letter (once) is {{ds.AFNUM}}. The same number on the repeating people line is {{.AFNN}}. Leave the printed №. A stay such as 30 (otuz) gün in the letter (once) is {{ds.VPER}}. The same stay on the repeating people line is {{.AVPRD}}. Each placeholder already includes the word gün. Person name, passport, education, position, and address are not in these tables. Leave that yellow text as printed.",
        _ =>
            "This prompt is the employee invitation letter. The yellow number beside №, such as 11/-2271, is the application number. Write {{ds.AFNUM}}. Leave the printed №. A stay such as 30 (otuz) gün is the visa period. Write {{ds.VPER}}. That placeholder already includes the word gün. Person name, passport, education, position, and address are not in this table. Leave that yellow text as printed.",
    };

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
        if (string.Equals(code, "VPER", StringComparison.OrdinalIgnoreCase)
            || string.Equals(code, "AVPRD", StringComparison.OrdinalIgnoreCase))
            return VisaPeriodExample;

        if (string.Equals(code, "AFNUM", StringComparison.OrdinalIgnoreCase)
            || string.Equals(code, "AFNN", StringComparison.OrdinalIgnoreCase))
            return ApplicationNumberExample;

        return null;
    }
}
