#nullable enable

using Visa2026.Module.BusinessObjects;

namespace Visa2026.Module.Services.TemplateAuthoring;

/// <summary>
/// Prompt cards an application profile instance may offer.
/// Every profile offers the Word list, except where those list prompts sit on the clonable tab.
/// Most profiles also offer the Excel list on this tab.
/// On Wizany KP>Täze Pasporta Geçirmek that Excel list prompt is the two-table passport-change list.
/// On Wiza we Iş Rugsatnamany Ýatyrmak that Excel list prompt is the cancellation list.
/// The case header is listed only where a letter prompt was written for the profile.
/// On Wizany KP>Täze Pasporta Geçirmek the case header is the passport-change letter.
/// On Wiza we Iş Rugsatnamany Ýatyrmak the case header is the cancellation letter.
/// On Çakylygy üýtgetmek the case header is the change-invitation letter.
/// On Çakylyk we Iş Rugsatnamasyny Ýatyrmak the case header is the invitation and work-permit cancellation letter.
/// On that profile the Excel list prompt and the Word list prompt are the invitation and work-permit cancellation list.
/// On Çakylygy Ýatyrmak the case header is the invitation cancellation letter.
/// Shared-catalog prompts and clonable prompts are separate lists.
/// </summary>
public static class TemplateAuthorPromptCatalog
{
    public static IReadOnlyList<TemplateAuthorPromptShape> ForProfile(ApplicationProfile? profile)
    {
        if (profile != null && EmployeeInvitationLetterPrompt.Applies(profile))
            return [];

        if (profile != null && VisaWorkPermitExtensionLetterPrompt.Applies(profile))
            return [];

        if (GurlusykListPrompt.Applies(profile))
        {
            return
            [
                TemplateAuthorPromptShape.WordList,
                TemplateAuthorPromptShape.ExcelList,
            ];
        }

        if (PassportChangeLetterPrompt.Applies(profile)
            || CancelVisaWorkPermitLetterPrompt.Applies(profile)
            || CancelInvitationWorkPermitLetterPrompt.Applies(profile)
            || CancelInvitationLetterPrompt.Applies(profile)
            || ChangeInvitationLetterPrompt.Applies(profile))
        {
            return
            [
                TemplateAuthorPromptShape.CaseHeader,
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
        TemplateAuthorPromptShape.SahsyKagyz,
    ];

    /// <summary>
    /// Clonable prompts for this profile.
    /// The Gurluşyk lists sit here on every profile that offers them.
    /// The visa and work permit extension letter, Word list, Excel list, and Gurluşyk lists sit here on that profile.
    /// The employee invitation letter, Word list, and Excel list sit here on that profile only.
    /// The Seretmezlik Case and people letter sits here on that profile only.
    /// </summary>
    public static IReadOnlyList<TemplateAuthorPromptShape> ClonableForProfile(ApplicationProfile? profile)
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

        if (profile != null && SeretmezlikLetterPrompt.Applies(profile))
            return [TemplateAuthorPromptShape.HeaderWithPeopleList];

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