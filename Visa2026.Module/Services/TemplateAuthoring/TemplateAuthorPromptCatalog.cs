#nullable enable

using Visa2026.Module.BusinessObjects;

namespace Visa2026.Module.Services.TemplateAuthoring;

/// <summary>
/// Prompt cards an application profile instance may offer.
/// Every profile offers the Word list and the Excel list, with the placeholders that profile can fill.
/// The case header is listed only where a letter prompt was written for the profile.
/// Shared-catalog prompts are a separate list.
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
                TemplateAuthorPromptShape.WordList,
                TemplateAuthorPromptShape.ExcelList,
            ];
        }

        if (profile != null && VisaWorkPermitExtensionLetterPrompt.Applies(profile))
        {
            return
            [
                TemplateAuthorPromptShape.CaseHeader,
                TemplateAuthorPromptShape.WordList,
                TemplateAuthorPromptShape.ExcelList,
                TemplateAuthorPromptShape.ExcelListGurlusyk,
                TemplateAuthorPromptShape.ExcelListGurlusykElektron,
            ];
        }

        if (GurlusykListPrompt.Applies(profile))
        {
            return
            [
                TemplateAuthorPromptShape.WordList,
                TemplateAuthorPromptShape.ExcelList,
                TemplateAuthorPromptShape.ExcelListGurlusyk,
                TemplateAuthorPromptShape.ExcelListGurlusykElektron,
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

    /// <summary>Prompts for templates saved to the shared catalog. Empty until those prompts are written.</summary>
    public static IReadOnlyList<TemplateAuthorPromptShape> Shared { get; } = [];
}