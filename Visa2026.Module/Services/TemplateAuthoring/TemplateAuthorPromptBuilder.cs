#nullable enable

using System.Text;
using Visa2026.Module.BusinessObjects;
using Visa2026.Module.Services.TemplateConvert;
using Visa2026.Module.Services.UserReports;

namespace Visa2026.Module.Services.TemplateAuthoring;

/// <summary>
/// One downloadable instruction file per merge shape. The officer gives the file and a
/// yellow-marked Word or Excel document to their own chat. Visa2026 does not call that chat.
/// </summary>
public enum TemplateAuthorPromptShape
{
    CaseHeader = 0,
    OneDocumentPerPerson = 1,
    ExcelList = 2,
    HeaderWithPeopleList = 3,
    WordList = 4,

    /// <summary>The construction ministry list, on the profiles <see cref="GurlusykListPrompt.Applies"/> names.</summary>
    ExcelListGurlusyk = 5,

    /// <summary>The same list with project lines above the table, without Çagyrýan Tarap and signatory.</summary>
    ExcelListGurlusykElektron = 6,

    /// <summary>Shared BORÇNAMA undertaking. One Word file per person, with case fields.</summary>
    Borcnama = 7,

    /// <summary>Shared ŞAHSY KAGYZ form. One Word file per person, with case signatory fields.</summary>
    SahsyKagyz = 8,
}

public sealed class TemplateAuthorPromptFile
{
    public required TemplateAuthorPromptShape Shape { get; init; }

    public required string FileName { get; init; }

    public required string Markdown { get; init; }

    /// <summary>Exact Data option in Add existing template.</summary>
    public required string UploadDataLabel { get; init; }
}

public sealed class TemplateAuthorPromptPlaceholderRow
{
    public required string Code { get; init; }

    public required string Write { get; init; }

    public string Outside { get; init; } = "";

    public required string English { get; init; }

    public required string Turkmen { get; init; }

    public required string Example { get; init; }
}

public sealed class TemplateAuthorPromptPlaceholderTable
{
    public required string Heading { get; init; }

    public required string HeadingKey { get; init; }

    public bool ExcelColumns { get; init; }

    public required IReadOnlyList<TemplateAuthorPromptPlaceholderRow> Rows { get; init; }
}

public interface ITemplateAuthorPromptBuilder
{
    TemplateAuthorPromptFile Build(ApplicationProfile profile, TemplateAuthorPromptShape shape);

    IReadOnlyList<TemplateAuthorPromptPlaceholderTable> PlaceholderTables(
        ApplicationProfile profile,
        TemplateAuthorPromptShape shape);
}

public sealed class TemplateAuthorPromptBuilder : ITemplateAuthorPromptBuilder
{
    private static readonly HashSet<string> OmittedShortCodes = new(StringComparer.OrdinalIgnoreCase)
    {
        "EGIY",
        "VNAT",
    };

    private readonly IApplicationProfilePlaceholderSetService _placeholderSets;

    public TemplateAuthorPromptBuilder(IApplicationProfilePlaceholderSetService placeholderSets)
    {
        _placeholderSets = placeholderSets ?? throw new ArgumentNullException(nameof(placeholderSets));
    }

    public static string UploadDataLabel(TemplateAuthorPromptShape shape) => shape switch
    {
        TemplateAuthorPromptShape.CaseHeader => "Case header — one document per case",
        TemplateAuthorPromptShape.OneDocumentPerPerson => "People — one row or document per person",
        TemplateAuthorPromptShape.ExcelList => "People — one row or document per person",
        TemplateAuthorPromptShape.ExcelListGurlusyk or TemplateAuthorPromptShape.ExcelListGurlusykElektron => "People — one row or document per person",
        TemplateAuthorPromptShape.WordList => "People — one row or document per person",
        TemplateAuthorPromptShape.HeaderWithPeopleList => "Case and people",
        TemplateAuthorPromptShape.Borcnama
            or TemplateAuthorPromptShape.SahsyKagyz => "Both",
        _ => throw new ArgumentOutOfRangeException(nameof(shape), shape, null),
    };

    public TemplateAuthorPromptFile Build(ApplicationProfile profile, TemplateAuthorPromptShape shape)
    {
        ArgumentNullException.ThrowIfNull(profile);

        var tables = PlaceholderTables(profile, shape);
        var profileName = string.IsNullOrWhiteSpace(profile.Name) ? "profile" : profile.Name.Trim();
        var uploadData = UploadDataLabel(shape);
        var guidance = LetterGuidance(profile, shape);
        var markdown = shape switch
        {
            TemplateAuthorPromptShape.CaseHeader => BuildCaseHeader(profileName, uploadData, tables[0], guidance),
            TemplateAuthorPromptShape.OneDocumentPerPerson => BuildPerPerson(profileName, uploadData, tables[0], guidance),
            TemplateAuthorPromptShape.ExcelList => BuildExcelList(profile, profileName, uploadData, tables[0], guidance, VisaWorkPermitExtensionLetterPrompt.Applies(profile)),
            TemplateAuthorPromptShape.ExcelListGurlusyk => BuildExcelList(profile, profileName, uploadData, tables[0], guidance, VisaWorkPermitExtensionLetterPrompt.Applies(profile), GurlusykListVariant.Letter),
            TemplateAuthorPromptShape.ExcelListGurlusykElektron => BuildExcelList(profile, profileName, uploadData, tables[0], guidance, VisaWorkPermitExtensionLetterPrompt.Applies(profile), GurlusykListVariant.Elektron),
            TemplateAuthorPromptShape.WordList => BuildWordList(profile, profileName, uploadData, tables[0], guidance, VisaWorkPermitExtensionLetterPrompt.Applies(profile)),
            TemplateAuthorPromptShape.HeaderWithPeopleList => BuildHeaderWithPeople(profileName, uploadData, tables, guidance),
            TemplateAuthorPromptShape.Borcnama => BuildBorcnama(profileName, uploadData, tables, guidance),
            TemplateAuthorPromptShape.SahsyKagyz => BuildSahsyKagyz(profileName, uploadData, tables, guidance),
            _ => throw new ArgumentOutOfRangeException(nameof(shape), shape, null),
        };

        return new TemplateAuthorPromptFile
        {
            Shape = shape,
            FileName = FileSlug(profileName) + "-" + FileStem(shape) + ".md",
            Markdown = markdown,
            UploadDataLabel = uploadData,
        };
    }

    public IReadOnlyList<TemplateAuthorPromptPlaceholderTable> PlaceholderTables(
        ApplicationProfile profile,
        TemplateAuthorPromptShape shape)
    {
        ArgumentNullException.ThrowIfNull(profile);
        var tables = BuildTables(shape, LoadAllowed(profile, shape));
        if (EmployeeInvitationLetterPrompt.Applies(profile))
            return EmployeeInvitationLetterPrompt.WithLetterExamples(tables);

        if (VisaWorkPermitExtensionLetterPrompt.Applies(profile))
            return VisaWorkPermitExtensionLetterPrompt.WithLetterExamples(tables);

        if (PassportChangeLetterPrompt.Applies(profile))
            return PassportChangeLetterPrompt.WithLetterExamples(tables);

        if (ChangeInvitationLetterPrompt.Applies(profile)
            && shape == TemplateAuthorPromptShape.CaseHeader)
            return ChangeInvitationLetterPrompt.WithLetterExamples(tables);

        if (CancelVisaWorkPermitLetterPrompt.Applies(profile)
            && shape == TemplateAuthorPromptShape.CaseHeader)
            return CancelVisaWorkPermitLetterPrompt.WithLetterExamples(tables);

        if (CancelInvitationWorkPermitLetterPrompt.Applies(profile)
            && shape == TemplateAuthorPromptShape.CaseHeader)
            return CancelInvitationWorkPermitLetterPrompt.WithLetterExamples(tables);

        if (CancelInvitationLetterPrompt.Applies(profile)
            && shape == TemplateAuthorPromptShape.CaseHeader)
            return CancelInvitationLetterPrompt.WithLetterExamples(tables);

        if (SeretmezlikLetterPrompt.Applies(profile)
            && shape == TemplateAuthorPromptShape.HeaderWithPeopleList)
            return SeretmezlikLetterPrompt.WithLetterExamples(tables);

        if (CancelVisaWorkPermitListPrompt.Applies(profile)
            && shape is TemplateAuthorPromptShape.ExcelList or TemplateAuthorPromptShape.WordList)
            return CancelVisaWorkPermitListPrompt.WithListExamples(tables);

        if (CancelInvitationWorkPermitListPrompt.Applies(profile)
            && shape is TemplateAuthorPromptShape.ExcelList or TemplateAuthorPromptShape.WordList)
            return CancelInvitationWorkPermitListPrompt.WithListExamples(tables);

        if (CancelInvitationListPrompt.Applies(profile)
            && shape is TemplateAuthorPromptShape.ExcelList or TemplateAuthorPromptShape.WordList)
            return CancelInvitationListPrompt.WithListExamples(tables);

        if (CancelVisaListPrompt.Applies(profile) && shape == TemplateAuthorPromptShape.ExcelList)
            return CancelVisaListPrompt.WithListExamples(tables);

        return tables;
    }

    private List<UserReportPlaceholderCatalogEntry> LoadAllowed(
        ApplicationProfile profile,
        TemplateAuthorPromptShape shape)
    {
        var (kind, dataScope) = KindAndScope(shape);
        var set = _placeholderSets.GetSet(new ApplicationProfilePlaceholderSetQuery
        {
            Profile = profile,
            DataScope = dataScope,
            TemplateKind = kind,
        });

        var allowed = set.Allowed
            .Where(entry => !OmittedShortCodes.Contains(entry.ShortCode)
                || (entry.ShortCode.Equals("EGIY", StringComparison.OrdinalIgnoreCase)
                    && ((PassportChangeListPrompt.Applies(profile)
                            && (shape == TemplateAuthorPromptShape.ExcelList || shape == TemplateAuthorPromptShape.WordList))
                        || (CancelVisaWorkPermitListPrompt.Applies(profile)
                            && (shape == TemplateAuthorPromptShape.ExcelList || shape == TemplateAuthorPromptShape.WordList))
                        || (ChangeInvitationListPrompt.Applies(profile)
                            && (shape == TemplateAuthorPromptShape.ExcelList || shape == TemplateAuthorPromptShape.WordList))
                        || (CancelInvitationWorkPermitListPrompt.Applies(profile)
                            && (shape == TemplateAuthorPromptShape.ExcelList || shape == TemplateAuthorPromptShape.WordList))
                        || (CancelInvitationListPrompt.Applies(profile)
                            && (shape == TemplateAuthorPromptShape.ExcelList || shape == TemplateAuthorPromptShape.WordList)))));
        if (EmployeeInvitationLetterPrompt.Applies(profile)
            && shape != TemplateAuthorPromptShape.ExcelList
            && shape != TemplateAuthorPromptShape.ExcelListGurlusyk
            && shape != TemplateAuthorPromptShape.ExcelListGurlusykElektron
            && shape != TemplateAuthorPromptShape.WordList
            && shape != TemplateAuthorPromptShape.Borcnama
            && shape != TemplateAuthorPromptShape.SahsyKagyz)
            allowed = allowed.Where(EmployeeInvitationLetterPrompt.Allows);

        if (VisaWorkPermitExtensionLetterPrompt.Applies(profile)
            && shape == TemplateAuthorPromptShape.CaseHeader)
            allowed = allowed.Where(VisaWorkPermitExtensionLetterPrompt.Allows);
        else if (VisaWorkPermitExtensionLetterPrompt.Applies(profile))
            allowed = allowed.Where(static entry => !VisaWorkPermitExtensionLetterPrompt.IsCasePrefillLocation(entry));

        if (PassportChangeLetterPrompt.Applies(profile)
            && shape == TemplateAuthorPromptShape.CaseHeader)
            allowed = allowed.Where(PassportChangeLetterPrompt.Allows);

        if (ChangeInvitationLetterPrompt.Applies(profile)
            && shape == TemplateAuthorPromptShape.CaseHeader)
            allowed = allowed.Where(ChangeInvitationLetterPrompt.Allows);

        if (CancelVisaWorkPermitLetterPrompt.Applies(profile)
            && shape == TemplateAuthorPromptShape.CaseHeader)
            allowed = allowed.Where(CancelVisaWorkPermitLetterPrompt.Allows);

        if (CancelInvitationWorkPermitLetterPrompt.Applies(profile)
            && shape == TemplateAuthorPromptShape.CaseHeader)
            allowed = allowed.Where(CancelInvitationWorkPermitLetterPrompt.Allows);

        if (CancelInvitationLetterPrompt.Applies(profile)
            && shape == TemplateAuthorPromptShape.CaseHeader)
            allowed = allowed.Where(CancelInvitationLetterPrompt.Allows);

        if (SeretmezlikLetterPrompt.Applies(profile)
            && shape == TemplateAuthorPromptShape.HeaderWithPeopleList)
            allowed = allowed.Where(SeretmezlikLetterPrompt.Allows);

        if (CancelVisaListPrompt.Applies(profile) && shape == TemplateAuthorPromptShape.ExcelList)
            allowed = allowed.Where(static entry => CancelVisaListPrompt.Allows(entry.ShortCode));

        return allowed.ToList();
    }

    private static string? LetterGuidance(ApplicationProfile profile, TemplateAuthorPromptShape shape)
    {
        if (EmployeeInvitationLetterPrompt.Applies(profile)
            && shape != TemplateAuthorPromptShape.Borcnama
            && shape != TemplateAuthorPromptShape.SahsyKagyz)
            return EmployeeInvitationLetterPrompt.Guidance(shape);

        if (VisaWorkPermitExtensionLetterPrompt.Applies(profile)
            && shape == TemplateAuthorPromptShape.CaseHeader)
            return VisaWorkPermitExtensionLetterPrompt.Guidance();

        if (PassportChangeLetterPrompt.Applies(profile)
            && shape == TemplateAuthorPromptShape.CaseHeader)
            return PassportChangeLetterPrompt.Guidance();

        if (ChangeInvitationLetterPrompt.Applies(profile)
            && shape == TemplateAuthorPromptShape.CaseHeader)
            return ChangeInvitationLetterPrompt.Guidance();

        if (CancelVisaWorkPermitLetterPrompt.Applies(profile)
            && shape == TemplateAuthorPromptShape.CaseHeader)
            return CancelVisaWorkPermitLetterPrompt.Guidance();

        if (CancelInvitationWorkPermitLetterPrompt.Applies(profile)
            && shape == TemplateAuthorPromptShape.CaseHeader)
            return CancelInvitationWorkPermitLetterPrompt.Guidance();

        if (CancelInvitationLetterPrompt.Applies(profile)
            && shape == TemplateAuthorPromptShape.CaseHeader)
            return CancelInvitationLetterPrompt.Guidance();

        if (SeretmezlikLetterPrompt.Applies(profile)
            && shape == TemplateAuthorPromptShape.HeaderWithPeopleList)
            return SeretmezlikLetterPrompt.Guidance();

        return null;
    }

    private static IReadOnlyList<TemplateAuthorPromptPlaceholderTable> BuildTables(
        TemplateAuthorPromptShape shape,
        IReadOnlyList<UserReportPlaceholderCatalogEntry> allowed) => shape switch
    {
        TemplateAuthorPromptShape.CaseHeader =>
        [
            Table(
                "Placeholders this profile can fill",
                "ApplicationProfileInstance.TemplatePrompts.List.Heading",
                excel: false,
                allowed,
                UserReportPlaceholderScope.Header),
        ],
        TemplateAuthorPromptShape.OneDocumentPerPerson =>
        [
            Table(
                "Placeholders this profile can fill",
                "ApplicationProfileInstance.TemplatePrompts.List.Heading",
                excel: false,
                allowed,
                UserReportPlaceholderScope.Row),
        ],
        TemplateAuthorPromptShape.ExcelList or TemplateAuthorPromptShape.ExcelListGurlusyk or TemplateAuthorPromptShape.ExcelListGurlusykElektron =>
        [
            Table(
                "Placeholders this profile can fill",
                "ApplicationProfileInstance.TemplatePrompts.List.Heading",
                excel: true,
                allowed,
                UserReportPlaceholderScope.Row),
        ],
        TemplateAuthorPromptShape.WordList =>
        [
            Table(
                "Placeholders this profile can fill",
                "ApplicationProfileInstance.TemplatePrompts.List.Heading",
                excel: true,
                allowed,
                UserReportPlaceholderScope.Row),
        ],
        TemplateAuthorPromptShape.HeaderWithPeopleList
            or TemplateAuthorPromptShape.Borcnama
            or TemplateAuthorPromptShape.SahsyKagyz =>
        [
            Table(
                "Header placeholders (once per letter)",
                "ApplicationProfileInstance.TemplatePrompts.List.HeaderHeading",
                excel: false,
                allowed.Where(static entry => entry.Scope != UserReportPlaceholderScope.Row).ToList(),
                UserReportPlaceholderScope.Header),
            Table(
                shape is TemplateAuthorPromptShape.Borcnama or TemplateAuthorPromptShape.SahsyKagyz
                    ? "Person placeholders (this person's file)"
                    : "People-list placeholders (inside the repeating block)",
                shape is TemplateAuthorPromptShape.Borcnama or TemplateAuthorPromptShape.SahsyKagyz
                    ? "ApplicationProfileInstance.TemplatePrompts.List.PersonHeading"
                    : "ApplicationProfileInstance.TemplatePrompts.List.PeopleHeading",
                excel: false,
                allowed.Where(static entry => entry.Scope != UserReportPlaceholderScope.Header).ToList(),
                UserReportPlaceholderScope.Row),
        ],
        _ => throw new ArgumentOutOfRangeException(nameof(shape), shape, null),
    };

    private static TemplateAuthorPromptPlaceholderTable Table(
        string heading,
        string headingKey,
        bool excel,
        IReadOnlyList<UserReportPlaceholderCatalogEntry> entries,
        UserReportPlaceholderScope usage) =>
        new()
        {
            Heading = heading,
            HeadingKey = headingKey,
            ExcelColumns = excel,
            Rows = UserReportPlaceholderRelatedBoCatalog.Group(entries)
                .SelectMany(static group => group.Entries)
                .Select(entry => new TemplateAuthorPromptPlaceholderRow
                {
                    Code = entry.ShortCode,
                    Write = excel
                        ? entry.BuildExcelToken(UserReportPlaceholderScope.Row)
                        : entry.BuildWordToken(usage),
                    Outside = excel ? OutsideToken(entry) : "",
                    English = entry.LabelEn,
                    Turkmen = entry.LabelTk,
                    Example = entry.ExampleValue ?? "",
                })
                .ToList(),
        };

    private static (ApplicationProfileTemplateKind Kind, ApplicationProfileTemplateDataScope Scope) KindAndScope(
        TemplateAuthorPromptShape shape) => shape switch
    {
        TemplateAuthorPromptShape.CaseHeader =>
            (ApplicationProfileTemplateKind.Word, ApplicationProfileTemplateDataScope.ApplicationHeader),
        TemplateAuthorPromptShape.OneDocumentPerPerson =>
            (ApplicationProfileTemplateKind.Word, ApplicationProfileTemplateDataScope.PeopleM2M),
        TemplateAuthorPromptShape.ExcelList or TemplateAuthorPromptShape.ExcelListGurlusyk or TemplateAuthorPromptShape.ExcelListGurlusykElektron =>
            (ApplicationProfileTemplateKind.Excel, ApplicationProfileTemplateDataScope.PeopleM2M),
        TemplateAuthorPromptShape.WordList =>
            (ApplicationProfileTemplateKind.Word, ApplicationProfileTemplateDataScope.PeopleM2M),
        TemplateAuthorPromptShape.HeaderWithPeopleList
            or TemplateAuthorPromptShape.Borcnama
            or TemplateAuthorPromptShape.SahsyKagyz =>
            (ApplicationProfileTemplateKind.Word, ApplicationProfileTemplateDataScope.Both),
        _ => throw new ArgumentOutOfRangeException(nameof(shape), shape, null),
    };

    private static string FileStem(TemplateAuthorPromptShape shape) => shape switch
    {
        TemplateAuthorPromptShape.CaseHeader => "case-header",
        TemplateAuthorPromptShape.OneDocumentPerPerson => "one-document-per-person",
        TemplateAuthorPromptShape.ExcelList => "excel-list",
        TemplateAuthorPromptShape.ExcelListGurlusyk => "excel-list-gurlusyk",
        TemplateAuthorPromptShape.ExcelListGurlusykElektron => "excel-list-gurlusyk-elektron",
        TemplateAuthorPromptShape.WordList => "word-list",
        TemplateAuthorPromptShape.HeaderWithPeopleList => "header-with-people",
        TemplateAuthorPromptShape.Borcnama => "borcnama",
        TemplateAuthorPromptShape.SahsyKagyz => "sahsy-kagyz",
        _ => "prompt",
    };

    private static string BuildCaseHeader(
        string profileName,
        string uploadData,
        TemplateAuthorPromptPlaceholderTable table,
        string? guidance)
    {
        var sb = new StringBuilder();
        AppendIntro(
            sb,
            "Visa2026 template prompt — case header",
            profileName,
            "Microsoft Word (.docx)",
            uploadData,
            guidance);
        sb.AppendLine("This file prints **once for the case**.");
        sb.AppendLine();
        AppendYellowRules(sb, excel: false);
        sb.AppendLine("- Write every placeholder exactly as the **Write** column shows (`{{ds.CODE}}`).");
        sb.AppendLine("- Do not add `{{#ds.rows}}` or `{{/ds.rows}}`.");
        sb.AppendLine("- Do not write `{{.CODE}}` row tokens or `{{IMAGE:…}}` photo tokens in this file.");
        sb.AppendLine();
        AppendTable(sb, table);
        AppendClose(sb, excel: false);
        return sb.ToString();
    }

    private static string BuildPerPerson(
        string profileName,
        string uploadData,
        TemplateAuthorPromptPlaceholderTable table,
        string? guidance)
    {
        var sb = new StringBuilder();
        AppendIntro(
            sb,
            "Visa2026 template prompt — one document per person",
            profileName,
            "Microsoft Word (.docx)",
            uploadData,
            guidance);
        sb.AppendLine("Visa2026 prints **one Word file for each selected person**.");
        sb.AppendLine();
        AppendYellowRules(sb, excel: false);
        sb.AppendLine("- Write person fields exactly as the **Write** column shows (`{{.CODE}}`).");
        sb.AppendLine("- A photo is `{{IMAGE:CODE}}` from the Write column. Do not use `:img()` and do not write `{{.PPH}}`.");
        sb.AppendLine("- Do not add `{{#ds.rows}}` or `{{/ds.rows}}`. A loop would turn this into one shared list instead of one file per person.");
        sb.AppendLine("- Do not write `{{ds.CODE}}` header tokens in this file.");
        sb.AppendLine();
        AppendTable(sb, table);
        AppendClose(sb, excel: false);
        return sb.ToString();
    }

    private static string BuildExcelList(
        ApplicationProfile profile,
        string profileName,
        string uploadData,
        TemplateAuthorPromptPlaceholderTable table,
        string? guidance,
        bool extensionList,
        GurlusykListVariant? gurlusyk = null)
    {
        var passportChange = gurlusyk is null && PassportChangeListPrompt.Applies(profile);
        var cancelVisaWorkPermit = gurlusyk is null && !passportChange && CancelVisaWorkPermitListPrompt.Applies(profile);
        var changeInvitation = gurlusyk is null && !passportChange && !cancelVisaWorkPermit && ChangeInvitationListPrompt.Applies(profile);
        var cancelInvitationWorkPermit = gurlusyk is null && !passportChange && !cancelVisaWorkPermit && !changeInvitation && CancelInvitationWorkPermitListPrompt.Applies(profile);
        var cancelInvitation = gurlusyk is null && !passportChange && !cancelVisaWorkPermit && !changeInvitation && !cancelInvitationWorkPermit && CancelInvitationListPrompt.Applies(profile);
        var sb = new StringBuilder();
        AppendIntro(
            sb,
            gurlusyk switch
            {
                GurlusykListVariant.Letter => "Visa2026 template prompt — Excel list Gurlusyk",
                GurlusykListVariant.Elektron => "Visa2026 template prompt — Excel list Gurlusyk, variant 2 (Elektron)",
                _ => "Visa2026 template prompt — Excel list",
            },
            profileName,
            "Microsoft Excel (.xlsx)",
            uploadData,
            guidance);
        sb.AppendLine(passportChange
            ? "Visa2026 copies **one data row for each selected person in each of the two tables** into a single workbook."
            : "Visa2026 copies **one data row for each selected person** into a single workbook.");
        sb.AppendLine();
        AppendYellowRules(sb, excel: true);
        if (passportChange)
        {
            PassportChangeListPrompt.AppendExcelLoopRules(sb);
        }
        else if (cancelVisaWorkPermit)
        {
            CancelVisaWorkPermitListPrompt.AppendExcelLoopRules(sb);
        }
        else if (changeInvitation)
        {
            ChangeInvitationListPrompt.AppendExcelLoopRules(sb);
        }
        else if (cancelInvitationWorkPermit)
        {
            CancelInvitationWorkPermitListPrompt.AppendExcelLoopRules(sb);
        }
        else if (cancelInvitation)
        {
            CancelInvitationListPrompt.AppendExcelLoopRules(sb);
        }
        else
        {
            sb.AppendLine("- Keep a single data row. Delete extra sample person rows.");
            sb.AppendLine("- On that data row, write person placeholders as the **On the person row** column (`{{.CODE}}`).");
            sb.AppendLine("- Put `{{#ds.rows}}` at the start of the first cell of that data row, before the placeholder already in the cell.");
            sb.AppendLine("- Put `{{/ds.rows}}` in an empty cell on the **next** row. Visa2026 deletes that row after the merge.");
            sb.AppendLine("- Do not merge cells on the data row.");
            sb.AppendLine("- Cells above the data row, and a signatory footer below it, use the **Outside the list** column (`{{ds.CODE}}`) when that column has a token. Do not put `{{#ds.rows}}` in the footer.");
            sb.AppendLine("- Excel cannot place photos. Do not write `{{IMAGE:…}}`.");
        }

        sb.AppendLine();
        if (gurlusyk is null && CancelVisaListPrompt.Applies(profile))
            CancelVisaListPrompt.AppendRules(sb);
        if (gurlusyk is { } variant)
            GurlusykListPrompt.AppendRules(sb, personVisa: extensionList, variant);
        else if (passportChange)
            PassportChangeListPrompt.AppendRules(sb);
        else if (cancelVisaWorkPermit)
            CancelVisaWorkPermitListPrompt.AppendRules(sb);
        else if (changeInvitation)
            ChangeInvitationListPrompt.AppendRules(sb);
        else if (cancelInvitationWorkPermit)
            CancelInvitationWorkPermitListPrompt.AppendRules(sb);
        else if (cancelInvitation)
            CancelInvitationListPrompt.AppendRules(sb);
        else
            AppendExcelSourceChoice(sb, table, extensionList);
        AppendTable(sb, table);
        AppendClose(sb, excel: true);
        return sb.ToString();
    }

    private static string BuildWordList(
        ApplicationProfile profile,
        string profileName,
        string uploadData,
        TemplateAuthorPromptPlaceholderTable table,
        string? guidance,
        bool extensionList)
    {
        var passportChange = PassportChangeListPrompt.Applies(profile);
        var cancelVisaWorkPermit = !passportChange && CancelVisaWorkPermitListPrompt.Applies(profile);
        var changeInvitation = !passportChange && !cancelVisaWorkPermit && ChangeInvitationListPrompt.Applies(profile);
        var cancelInvitationWorkPermit = !passportChange && !cancelVisaWorkPermit && !changeInvitation && CancelInvitationWorkPermitListPrompt.Applies(profile);
        var cancelInvitation = !passportChange && !cancelVisaWorkPermit && !changeInvitation && !cancelInvitationWorkPermit && CancelInvitationListPrompt.Applies(profile);
        var sb = new StringBuilder();
        AppendIntro(
            sb,
            "Visa2026 template prompt — Word list",
            profileName,
            "Microsoft Word (.docx)",
            uploadData,
            guidance);
        sb.AppendLine(passportChange
            ? "Visa2026 copies **one table row for each selected person in each of the two tables** into a single Word file."
            : "Visa2026 copies **one table row for each selected person** into a single Word file.");
        sb.AppendLine();
        AppendWordListRules(sb);
        if (passportChange)
        {
            PassportChangeListPrompt.AppendWordLoopRules(sb);
        }
        else if (cancelVisaWorkPermit)
        {
            CancelVisaWorkPermitListPrompt.AppendWordLoopRules(sb);
        }
        else if (changeInvitation)
        {
            ChangeInvitationListPrompt.AppendWordLoopRules(sb);
        }
        else if (cancelInvitationWorkPermit)
        {
            CancelInvitationWorkPermitListPrompt.AppendWordLoopRules(sb);
        }
        else if (cancelInvitation)
        {
            CancelInvitationListPrompt.AppendWordLoopRules(sb);
        }
        else
        {
            sb.AppendLine("- Keep a single person row. Delete extra sample person rows.");
            sb.AppendLine("- On that person row, write person placeholders as the **On the person row** column (`{{.CODE}}`).");
            sb.AppendLine("- Put `{{#ds.rows}}` at the start of the first cell of that person row, before the placeholder already in the cell.");
            sb.AppendLine("- Put `{{/ds.rows}}` at the end of the last cell of that same person row, after the placeholder already in the cell.");
            sb.AppendLine("- A photo cell uses `{{IMAGE:CODE}}` from the **On the person row** column. Do not use `:img()` and do not write `{{.PPH}}`.");
            sb.AppendLine("- Paragraphs above the table, and a signatory footer below it, use the **Outside the list** column (`{{ds.CODE}}`) when that column has a token. Do not put `{{#ds.rows}}` in the footer.");
            sb.AppendLine("- Do not write `{{ds.CODE}}` on the person row.");
        }

        sb.AppendLine();
        if (passportChange)
            PassportChangeListPrompt.AppendRules(sb);
        else if (cancelVisaWorkPermit)
            CancelVisaWorkPermitListPrompt.AppendRules(sb);
        else if (changeInvitation)
            ChangeInvitationListPrompt.AppendRules(sb);
        else if (cancelInvitationWorkPermit)
            CancelInvitationWorkPermitListPrompt.AppendRules(sb);
        else if (cancelInvitation)
            CancelInvitationListPrompt.AppendRules(sb);
        else
            AppendExcelSourceChoice(sb, table, extensionList);
        AppendTable(sb, table);
        AppendClose(sb, excel: true);
        return sb.ToString();
    }

    private static string BuildHeaderWithPeople(
        string profileName,
        string uploadData,
        IReadOnlyList<TemplateAuthorPromptPlaceholderTable> tables,
        string? guidance)
    {
        var sb = new StringBuilder();
        AppendIntro(
            sb,
            "Visa2026 template prompt — header letter that also lists people",
            profileName,
            "Microsoft Word (.docx)",
            uploadData,
            guidance);
        sb.AppendLine("The letter prints **once**. The people block inside it repeats for each selected person.");
        sb.AppendLine();
        AppendYellowRules(sb, excel: false);
        sb.AppendLine("- Yellow text is a header field. Write it as the **Write** column in the header table (`{{ds.CODE}}`).");
        sb.AppendLine("- Green highlight is the repeating people line. Keep the first green line and delete later sample person lines.");
        sb.AppendLine("- Put `{{#ds.rows}}` in its **own paragraph** immediately before that line.");
        sb.AppendLine("- Put `{{/ds.rows}}` in its **own paragraph** immediately after that line.");
        sb.AppendLine("- Person fields on that line use the **Write** column in the people table (`{{.CODE}}`). A photo is `{{IMAGE:CODE}}`.");
        sb.AppendLine("- If the file has no green mark, do not add a people loop.");
        sb.AppendLine("- Remove yellow and green highlighting from the finished file.");
        sb.AppendLine();
        AppendTable(sb, tables[0]);
        AppendTable(sb, tables[1]);
        AppendClose(sb, excel: false);
        return sb.ToString();
    }

    private static string BuildBorcnama(
        string profileName,
        string uploadData,
        IReadOnlyList<TemplateAuthorPromptPlaceholderTable> tables,
        string? guidance)
    {
        var sb = new StringBuilder();
        AppendIntro(
            sb,
            "Visa2026 template prompt — BORÇNAMA",
            profileName,
            "Microsoft Word (.docx)",
            uploadData,
            guidance);
        sb.AppendLine("Visa2026 prints **one Word file for each selected person**.");
        sb.AppendLine();
        AppendYellowRules(sb, excel: false, onePageForm: true);
        sb.AppendLine("- Company, signatory, and representative fields use the header table (`{{ds.CODE}}`).");
        sb.AppendLine("- The invited person on this file uses the person table (`{{.CODE}}`).");
        sb.AppendLine("- Do not add `{{#ds.rows}}` or `{{/ds.rows}}`.");
        sb.AppendLine();
        BorcnamaPrompt.AppendRules(sb);
        AppendTable(sb, tables[0]);
        AppendTable(sb, tables[1]);
        AppendClose(sb, excel: false);
        sb.AppendLine("The returned file is one A4 page. Print Preview shows the heading, every legal paragraph, and the signature block on that same page.");
        return sb.ToString();
    }

    private static string BuildSahsyKagyz(
        string profileName,
        string uploadData,
        IReadOnlyList<TemplateAuthorPromptPlaceholderTable> tables,
        string? guidance)
    {
        var sb = new StringBuilder();
        AppendIntro(
            sb,
            "Visa2026 template prompt — ŞAHSY KAGYZ",
            profileName,
            "Microsoft Word (.docx)",
            uploadData,
            guidance);
        sb.AppendLine("Visa2026 prints **one Word file for each selected person**.");
        sb.AppendLine();
        AppendYellowRules(sb, excel: false);
        sb.AppendLine("- Company and signatory fields use the header table (`{{ds.CODE}}`).");
        sb.AppendLine("- The person on this file uses the person table (`{{.CODE}}`). The photo is `{{IMAGE:PPH}}`.");
        sb.AppendLine("- Do not add `{{#ds.rows}}` or `{{/ds.rows}}`.");
        sb.AppendLine();
        SahsyKagyzPrompt.AppendRules(sb);
        AppendTable(sb, tables[0]);
        AppendTable(sb, tables[1]);
        AppendClose(sb, excel: false);
        return sb.ToString();
    }

    private static void AppendIntro(
        StringBuilder sb,
        string title,
        string profileName,
        string fileType,
        string uploadData,
        string? guidance)
    {
        sb.AppendLine("# " + title);
        sb.AppendLine();
        sb.AppendLine("This file is the instruction. The other attached file is the yellow-marked document to edit. Follow this file now. Do not ask what the officer wants. Do not summarize the files. Do not offer a menu of tasks. Your first reply is the confirmation table in **Confirm each field before you edit**.");
        sb.AppendLine();
        sb.AppendLine("You edit an office file for Visa2026. The officer will upload your finished file with **Add existing template**.");
        sb.AppendLine();
        sb.AppendLine($"- Profile: {profileName}");
        sb.AppendLine($"- File you must return: {fileType}");
        sb.AppendLine($"- When the officer uploads it, they set **Data** to: `{uploadData}`");
        sb.AppendLine();
        sb.AppendLine("Use only codes from the tables below. Do not invent a placeholder. If a yellow span matches nothing in the tables, leave the printed words and remove only the highlight.");
        sb.AppendLine();
        if (!string.IsNullOrWhiteSpace(guidance))
        {
            sb.AppendLine(guidance);
            sb.AppendLine();
        }
    }

    private static void AppendYellowRules(StringBuilder sb, bool excel, bool onePageForm = false)
    {
        sb.AppendLine("## What to replace");
        sb.AppendLine();
        if (excel)
        {
            sb.AppendLine("- A field to replace is a cell with a **solid yellow fill**.");
            sb.AppendLine("- Also read that cell's **column header**. The header is not a field to replace. Leave it as printed words. It names the field; the yellow sample shows the value.");
            sb.AppendLine("- Choose the code from the header and the yellow sample together. Match the header to the **Turkmen** column first, then English, and keep that code only when the yellow sample fits the **Example**.");
            sb.AppendLine("- If the header and the sample point at different codes, do not guess. Show both in the confirmation table and ask the officer.");
            sb.AppendLine("- Remove every yellow fill from the finished workbook.");
            sb.AppendLine("- Return an .xlsx workbook, also when the marked file is an older .xls. Visa2026 does not accept .xls.");
            sb.AppendLine("- Keep the original layout. Do not move cells, and do not change alignment or borders.");
            sb.AppendLine("- Set the left, right, top, and bottom page margins to 0.64 cm (0.25 inch), so each page holds as many rows as fit.");
            sb.AppendLine("- Set the font to Times New Roman at 11 point on every cell in the table and on the rows above the table. Keep each cell's bold and alignment.");
            sb.AppendLine("- Set the font to Times New Roman at 18 point on every cell below the table (the signatory and the other footer lines).");
            sb.AppendLine("- Repeat only the table-header rows at the top of the second page and every later page: the column-header row, and the number row under it when the table has one. Do not repeat the letter heading or the list title. When the signatory does not fit under the table, Visa2026 moves the last person to the next page, with the table header above and the signatory below.");
            sb.AppendLine("- Turn wrap text on for every cell. A long value wraps inside its column at a word boundary. Do not split a word in the middle.");
            sb.AppendLine("- Auto-fit every column width and every row height when the workbook is generated, including the column-header row, every data row, every row above the table (the letter heading and the list title), and every row below the table (the signatory and the other footer lines). Each of those rows grows or shrinks to its text. A downloaded workbook must already fit, so the officer does not adjust column widths, the header row height, the rows above the table, the rows below the table, or data row heights by hand.");
            sb.AppendLine("- Stretch the table to use as much of the page width as possible. Do not leave a narrow table with empty page beside it. Size each column to its own content. Do not stretch a column to fill the page.");
            sb.AppendLine("- Match Example A, the correct preview: each word stays whole and the columns and rows already fit. Do not match the bad example image-0494b77b-3d4c-45ee-a0cd-9f84b9ac11b5.png, where content is broken and wrapped inside the cell.");
            sb.AppendLine("- In a yellow cell, write the placeholder and remove the yellow fill. Leave the words in every other cell as they are.");
        }
        else
        {
            sb.AppendLine("- A field to replace is text with Word **yellow highlight** (Text Highlight Color).");
            sb.AppendLine("- Leave every word that is not highlighted.");
            sb.AppendLine("- A yellow span that holds several values, often separated by commas, becomes several placeholders in that same order. Keep the commas and the surrounding words.");
            sb.AppendLine("- Remove every yellow highlight from the finished document.");
            sb.AppendLine("- Match the yellow words to the **Turkmen** column first, then English.");
            if (onePageForm)
            {
                sb.AppendLine("- Keep every printed paragraph. Do not add a page break.");
                sb.AppendLine("- The finished BORÇNAMA is one A4 portrait page. The heading, every legal paragraph, and the signature block stay on that page.");
                sb.AppendLine("- Set the page size to A4 portrait.");
                sb.AppendLine("- Keep Times New Roman. Keep the font sizes, the page margins, the line breaks, and the paragraph spacing from the yellow-marked file.");
                sb.AppendLine("- If the signature block would sit on a second page, reduce paragraph spacing, then line spacing, then font size, until the whole form fits on page 1. Keep at least 0.64 cm on each margin. Keep every printed word.");
                sb.AppendLine("- After the placeholders are written, open Print Preview and confirm the document is one page.");
            }
            else
            {
                sb.AppendLine("- Keep the original layout. Do not move paragraphs, and do not change alignment or bold.");
                sb.AppendLine("- Set the page size to A4 portrait.");
                sb.AppendLine("- Set the page margins to left 3 cm, right 1 cm, top 2 cm, and bottom 2.65 cm.");
                sb.AppendLine("- Set the font to Times New Roman at 16 point on every text. Keep each run's bold and the paragraph alignment.");
                sb.AppendLine("- Keep the line breaks and the paragraph spacing from the yellow-marked letter.");
            }
            sb.AppendLine("- A right-aligned line stays right-aligned. A centered line stays centered. A justified line stays justified. Bold stays bold.");
            sb.AppendLine("- Change only the yellow words: write the placeholder in their place and remove the yellow. Leave every other word.");
        }

        sb.AppendLine();
    }

    private static void AppendWordListRules(StringBuilder sb)
    {
        sb.AppendLine("## What to replace");
        sb.AppendLine();
        sb.AppendLine("- A field to replace is text with Word **yellow highlight** (Text Highlight Color) inside a table cell.");
        sb.AppendLine("- Also read that cell's **column header**. The header is not a field to replace. Leave it as printed words. It names the field; the yellow sample shows the value.");
        sb.AppendLine("- Choose the code from the header and the yellow sample together. Match the header to the **Turkmen** column first, then English, and keep that code only when the yellow sample fits the **Example**.");
        sb.AppendLine("- If the header and the sample point at different codes, do not guess. Show both in the confirmation table and ask the officer.");
        sb.AppendLine("- Remove every yellow highlight from the finished document.");
        sb.AppendLine("- Keep the original layout. Do not move paragraphs or table columns, and do not change alignment, borders, or bold.");
        sb.AppendLine("- In a yellow cell, write the placeholder and remove the yellow. Leave the words in every other cell as they are.");
        sb.AppendLine("- Set the table-header rows to repeat at the top of every page (Word: Table Layout, **Repeat Header Rows**): the column-header row, and the number row under it when the table has one. Do not set Repeat Header Rows on the row with the placeholders, and do not repeat the letter heading or the list title.");
        sb.AppendLine("- Do not set **Keep with next** on the row with the placeholders. Visa2026 copies that row for every person. When the signatory does not fit under the table, Visa2026 moves the last person to the next page, with the table header above and the signatory below.");
        sb.AppendLine("- Keep the signatory directly below the table. Do not put a page break or a section break between them.");
        sb.AppendLine();
    }

    private static void AppendClose(StringBuilder sb, bool excel)
    {
        sb.AppendLine("## Confirm each field before you edit");
        sb.AppendLine();
        sb.AppendLine("Do not return the file in your first reply. First show every yellow field, one row, and wait.");
        sb.AppendLine();
        if (excel)
        {
            sb.AppendLine("| # | Column header | Sample | Will write | Prints |");
            sb.AppendLine("| --- | --- | --- | --- | --- |");
            sb.AppendLine("| 1 | The column header, copied exactly | The yellow words in that column, copied exactly | The placeholder, exactly as a table above shows it | The Turkmen label of that code |");
            sb.AppendLine();
            sb.AppendLine("- **Column header** and **Sample** are both required. A row with either one blank is not ready to confirm.");
        }
        else
        {
            sb.AppendLine("| # | Where | Sample | Will write | Prints |");
            sb.AppendLine("| --- | --- | --- | --- | --- |");
            sb.AppendLine("| 1 | The heading beside the yellow words | The yellow words, copied exactly | The placeholder, exactly as a table above shows it | The Turkmen label of that code |");
            sb.AppendLine();
        }

        sb.AppendLine("- One yellow cell that becomes several placeholders is still one row. Put every token in **Will write**, in the same order, and every Turkmen label in **Prints**.");
        sb.AppendLine("- One yellow cell that becomes several placeholders is still one row. Put every token in **Will write**, in the same order, and every Turkmen label in **Prints**.");
        sb.AppendLine("- A yellow field you will not replace is also a row. **Will write** is `leave as printed`.");
        sb.AppendLine("- Use only codes from the tables. If nothing matches, that row is `leave as printed`.");
        sb.AppendLine("- Stop after the table. Ask the officer to reply **yes** to accept every row, or to name the row number and the code to use instead.");
        sb.AppendLine("- If the officer names a code that is not in the tables, say so and ask again. Do not write that code.");
        sb.AppendLine("- When the officer changes a row, show only that row again and wait. Do not return the file until every row is accepted.");
        sb.AppendLine();
        sb.AppendLine("## Return");
        sb.AppendLine();
        sb.AppendLine("After the officer accepts every row, return only the edited Word or Excel file. Do not return a PDF, a screenshot, or the confirmation table again.");
    }

    private static void AppendTable(StringBuilder sb, TemplateAuthorPromptPlaceholderTable table)
    {
        sb.AppendLine("## " + table.Heading);
        sb.AppendLine();
        if (table.Rows.Count == 0)
        {
            sb.AppendLine(table.ExcelColumns
                ? "_This profile has no placeholders for this list._"
                : "_This profile has no placeholders for this part._");
            sb.AppendLine();
            return;
        }

        sb.AppendLine(table.ExcelColumns
            ? "| Code | On the person row | Outside the list | English | Turkmen | Example |"
            : "| Code | Write | English | Turkmen | Example |");
        sb.AppendLine(table.ExcelColumns
            ? "| --- | --- | --- | --- | --- | --- |"
            : "| --- | --- | --- | --- | --- |");

        foreach (var row in table.Rows)
        {
            sb.Append("| ").Append(Cell(row.Code));
            sb.Append(" | ").Append(Cell(row.Write));
            if (table.ExcelColumns)
                sb.Append(" | ").Append(Cell(row.Outside));
            sb.Append(" | ").Append(Cell(row.English));
            sb.Append(" | ").Append(Cell(row.Turkmen));
            sb.Append(" | ").Append(Cell(row.Example));
            sb.AppendLine(" |");
        }

        sb.AppendLine();
    }

    private static void AppendExcelSourceChoice(StringBuilder sb, TemplateAuthorPromptPlaceholderTable table, bool extensionList)
    {
        sb.AppendLine("## Same column title, two sources");
        sb.AppendLine();
        sb.AppendLine("The column header and the yellow sample decide together. The header names the field. The sample shows whether the value is the case request or the person's own record. A header match alone is not enough when the sample is a different kind of value.");
        sb.AppendLine();
        sb.AppendLine("- The yellow text is the **same on every person row**. It is case data (visa period, visa category, application number, signatory). On the data row still write the **On the person row** token, `{{.CODE}}`. `{{ds.CODE}}` belongs only in a cell above the list or in the footer.");
        sb.AppendLine("- The yellow text **changes from person to person** (name, passport, that person's visa number or visa dates). Use the person code.");
        sb.AppendLine("- Border zone, Address 1, and Address 2 come from the linked person, not from the case, even when every row shows the same words.");
        sb.AppendLine();
        AppendExcelLinesInsideCell(sb, table);

        if (!extensionList && Has(table, "AVPRD") && Has(table, "AVCAT"))
        {
            var invitationStay = string.Equals(
                ExampleOf(table, "AVPRD"),
                EmployeeInvitationLetterPrompt.VisaPeriodExample,
                StringComparison.Ordinal);
            if (invitationStay)
            {
                sb.AppendLine("**Möhleti — the case request**");
                sb.AppendLine();
                sb.AppendLine("A stay such as `30 (otuz) gün` is the visa period this case asks for. It is the same on every person row. `{{.AVPRD}}` already includes gün. In that cell write three lines, each starting on its own line:");
                sb.AppendLine();
                sb.AppendLine("```");
                sb.AppendLine("Çakylyk.");
                sb.AppendLine("{{.AVPRD}},");
                sb.AppendLine("{{.AVCAT}}");
                sb.AppendLine("```");
                sb.AppendLine();
                sb.AppendLine("`Çakylyk.` is printed words, not a placeholder. Keep the period after Çakylyk. Keep the comma after the period. `{{.AVCAT}}` is the category, such as `iki gezeklik`, on its own line.");
                sb.AppendLine();
            }
            else
            {
                sb.AppendLine("**Möhleti we gezekligi — the case request**");
                sb.AppendLine();
                sb.AppendLine("Use this when the yellow text is the visa this case asks for. It contains `çaklyk`, or it contains `gezeklik` together with `aý` (for example `6 aý, köp gezeklik`), and it has no visa number. Every person row shows the same words. Write `{{.AVPRD}}, {{.AVCAT}}`. Those print the case visa period and the case visa category on each row.");
                if (Has(table, "VBLK"))
                {
                    sb.AppendLine("Do not write `{{.VBLK}}` for that sample. `{{.VBLK}}` is the visa already issued to the person and stays empty when no visa has been issued.");
                }

                sb.AppendLine();
            }
        }

        if (Has(table, "PGND") && Has(table, "PGNI"))
        {
            sb.AppendLine("**Jynsy — full word or first letter**");
            sb.AppendLine();
            sb.AppendLine("Write `{{.PGND}}` for gender. It prints the full word, `Erkek` or `Aýal`. Write `{{.PGNI}}` only when the yellow sample in the submitted file is the single letter `E` or `A`. It prints that one letter. The sample alone decides. A narrow column or a short header is not a reason to use `{{.PGNI}}`.");
            sb.AppendLine();
        }

        if (Has(table, "ADRS"))
        {
            sb.AppendLine("**Türkmenistandaky salgysy — linked record**");
            sb.AppendLine();
            sb.AppendLine("Address 1 and Address 2 come from the linked person, not from the case Address 1 or Address 2. Address 2 is optional. On the data row write `{{.ADRS}}` only. That prints the linked record's Address 1, then Address 2 when the linked record has one. Do not write `{{.BTAD}}`, `{{.ADR1}}`, or `{{.ADR2}}` in that cell.");
            sb.AppendLine();
        }

        if (Has(table, "PBZLN"))
        {
            sb.AppendLine("**Barjak serhet ýakasy — linked record**");
            sb.AppendLine();
            sb.AppendLine("That column is the border zone on the linked person, not the case border zone. It can differ from person to person. On the data row write `{{.PBZLN}}`. Do not write `{{.ABZLN}}` or `{{ds.ABZLN}}`. Those print the case border zone, the same place on every row.");
            sb.AppendLine();
        }

        if (extensionList)
            VisaWorkPermitExtensionLetterPrompt.AppendListRules(sb);

        if (!extensionList && Has(table, "VNUM"))
        {
            sb.AppendLine("**Möhleti we gezekligi — this person's visa**");
            sb.AppendLine();
            sb.Append("The yellow text is that person's own visa: a visa number, dates, and a type such as WP, FM, BS, EX, or OF. Write ");
            sb.Append(JoinPresent(table, "VNUM", "VTYP", "VSTD", "VEDT"));
            sb.AppendLine(" in the order they appear in the cell.");
            sb.AppendLine();
        }
    }

    private static void AppendExcelLinesInsideCell(StringBuilder sb, TemplateAuthorPromptPlaceholderTable table)
    {
        var birth = Has(table, "PDBT") && Has(table, "PCBT") && Has(table, "PBPL");
        var passport = Has(table, "PPN") && Has(table, "PPED");
        var education = Has(table, "EGLV") && Has(table, "EGIN");
        if (!birth && !passport && !education)
            return;

        sb.AppendLine("## Several values in one cell");
        sb.AppendLine();
        sb.AppendLine("A line break inside the cell is not a new spreadsheet row. Each value below starts on its own line. Wrap stays on, so a long institution name or address wraps inside the column, and the row height grows to show every line.");
        sb.AppendLine();
        if (birth)
        {
            sb.AppendLine("**Doglan senesi we ýeri** — date of birth, birth country, and birth place, each on its own line:");
            sb.AppendLine();
            sb.AppendLine("```");
            sb.AppendLine("{{.PDBT}}");
            sb.AppendLine("{{.PCBT}}");
            sb.AppendLine("{{.PBPL}}");
            sb.AppendLine("```");
            sb.AppendLine();
        }

        if (passport)
        {
            sb.AppendLine("**Pasport belgisi we möhleti** — passport number, then the expiry date, each on its own line:");
            sb.AppendLine();
            sb.AppendLine("```");
            sb.AppendLine("{{.PPN}}");
            sb.AppendLine("{{.PPED}}");
            sb.AppendLine("```");
            sb.AppendLine();
        }

        if (education)
        {
            sb.AppendLine("**Bilimi we okan ýeri** — the education level on its own line, with a period after it, then the institution. The institution may wrap:");
            sb.AppendLine();
            sb.AppendLine("```");
            sb.AppendLine("{{.EGLV}}.");
            sb.AppendLine("{{.EGIN}}");
            sb.AppendLine("```");
            sb.AppendLine();
        }
    }

    private static bool Has(TemplateAuthorPromptPlaceholderTable table, string shortCode) =>
        table.Rows.Any(row => string.Equals(row.Code, shortCode, StringComparison.OrdinalIgnoreCase));

    private static string ExampleOf(TemplateAuthorPromptPlaceholderTable table, string shortCode) =>
        table.Rows.FirstOrDefault(row => string.Equals(row.Code, shortCode, StringComparison.OrdinalIgnoreCase))
            ?.Example
        ?? "";

    private static string JoinPresent(TemplateAuthorPromptPlaceholderTable table, params string[] shortCodes)
    {
        var tokens = shortCodes
            .Where(code => Has(table, code))
            .Select(code => "`{{." + code + "}}`")
            .ToList();
        return tokens.Count == 0 ? "the person-visa codes from the table" : string.Join(", ", tokens);
    }

    private static string OutsideToken(UserReportPlaceholderCatalogEntry entry)
    {
        if (entry.IsImage)
            return "—";
        if (entry.Scope == UserReportPlaceholderScope.Row)
            return "—";
        return entry.BuildExcelToken(UserReportPlaceholderScope.Header);
    }

    private static string Cell(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return "";
        return value.Replace("|", "/").Replace("\r", " ").Replace("\n", " ").Trim();
    }

    private static string FileSlug(string profileName)
    {
        var sb = new StringBuilder(profileName.Length);
        var dash = false;
        foreach (var c in profileName.Trim())
        {
            if (char.IsLetterOrDigit(c))
            {
                sb.Append(c);
                dash = false;
            }
            else if (!dash && sb.Length > 0)
            {
                sb.Append('-');
                dash = true;
            }
        }

        var slug = sb.ToString().Trim('-');
        if (slug.Length > 40)
            slug = slug[..40].Trim('-');
        return slug.Length == 0 ? "profile" : slug;
    }
}
