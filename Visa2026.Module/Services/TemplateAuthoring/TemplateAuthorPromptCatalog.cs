#nullable enable

using Visa2026.Module.BusinessObjects;

namespace Visa2026.Module.Services.TemplateAuthoring;

/// <summary>
/// Prompt cards an application profile instance may offer.
/// Only prompts written for that profile are listed. Shared-catalog prompts are a separate list.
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
            ];
        }

        return [];
    }

    /// <summary>Prompts for templates saved to the shared catalog. Empty until those prompts are written.</summary>
    public static IReadOnlyList<TemplateAuthorPromptShape> Shared { get; } = [];
}