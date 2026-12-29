#nullable enable

using Visa2026.Module.BusinessObjects;

namespace Visa2026.Module.Services.TemplateAuthoring;

/// <summary>
/// Prompt cards an application profile instance may offer.
/// Every profile offers the Word list, except where those list prompts sit on the clonable tab.
/// Most profiles also offer the Excel list on this tab.
/// The case header is listed only where a letter prompt was written for the profile.
/// Shared-catalog prompts and clonable prompts are separate lists.
/// </summary>
public static class TemplateAuthorPromptCatalog
{
    public static IReadOnlyList<TemplateAuthorPromptShape> ForProfile(ApplicationProfile? profile)
    {
        if (profile != null && EmployeeInvitationLetterPrompt.Applies(profile))
        {
            return
            [
                TemplateAuthorPromptShape.CaseHeader,
            ];
        }

        if (profile != null && VisaWorkPermitExtensionLetterPrompt.Applies(profile))
        {
            return
            [
                TemplateAuthorPromptShape.CaseHeader,
                TemplateAuthorPromptShape.WordList,
            ];
        }

        if (GurlusykListPrompt.Applies(profile))
        {
            return
            [
                TemplateAuthorPromptShape.WordList,
                TemplateAuthorPromptShape.ExcelList,
            ];
        }

        return profile == null
            ? []
            :
            [
                TemplateAuthorPromptShape.WordList,
                TemplateAuthorPromptShape.ExcelList,
            ];
    }

    /// <summary>Prompts for templates saved to the shared catalog.</summary>
    public static IReadOnlyList<TemplateAuthorPromptShape> Shared { get; } =
    [
        TemplateAuthorPromptShape.Borcnama,
    ];

    /// <summary>
    /// Clonable prompts for this profile.
    /// The Gurluşyk lists sit here on every profile that offers them.
    /// The visa and work permit extension Excel list sits here on that profile only.
    /// The employee invitation Word list and Excel list sit here on that profile only.
    /// </summary>
    public static IReadOnlyList<TemplateAuthorPromptShape> ClonableForProfile(ApplicationProfile? profile)
    {
        if (profile != null && EmployeeInvitationLetterPrompt.Applies(profile))
        {
            return
            [
                TemplateAuthorPromptShape.WordList,
                TemplateAuthorPromptShape.ExcelList,
            ];
        }

        if (profile != null && VisaWorkPermitExtensionLetterPrompt.Applies(profile))
        {
            return
            [
                TemplateAuthorPromptShape.ExcelList,
                TemplateAuthorPromptShape.ExcelListGurlusyk,
                TemplateAuthorPromptShape.ExcelListGurlusykElektron,
            ];
        }

        if (GurlusykListPrompt.Applies(profile))
        {
            return
            [
                TemplateAuthorPromptShape.ExcelListGurlusyk,
                TemplateAuthorPromptShape.ExcelListGurlusykElektron,
            ];
        }

        return [];
    }
}