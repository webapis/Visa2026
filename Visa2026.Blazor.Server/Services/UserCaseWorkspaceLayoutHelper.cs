#nullable enable
using DevExpress.ExpressApp;
using DevExpress.ExpressApp.Security;
using Visa2026.Blazor.Server.Localization;
using Visa2026.Module.BusinessObjects;
using Visa2026.Module.Services.OfficerShell;

namespace Visa2026.Blazor.Server.Services;

/// <summary>
/// Loads and persists <see cref="ApplicationUser.PreferredCaseWorkspaceLayout"/> (mirrors culture/theme helpers).
/// </summary>
public static class UserCaseWorkspaceLayoutHelper
{
    public static string LoadForCurrentUser(XafApplication? application)
    {
        if (application == null || SecuritySystem.CurrentUser is not ApplicationUser user)
            return CaseWorkspaceLayoutPreference.Section;

        try
        {
            using IObjectSpace objectSpace = application.CreateObjectSpace(typeof(ApplicationUser));
            ApplicationUser? stored = objectSpace.GetObjectByKey<ApplicationUser>(user.ID);
            return CaseWorkspaceLayoutPreference.Normalize(stored?.PreferredCaseWorkspaceLayout);
        }
        catch
        {
            return CaseWorkspaceLayoutPreference.Normalize(
                (SecuritySystem.CurrentUser as ApplicationUser)?.PreferredCaseWorkspaceLayout);
        }
    }

    public static void PersistForCurrentUser(XafApplication? application, string? layout)
    {
        if (application == null || SecuritySystem.CurrentUser is not ApplicationUser user)
            return;

        string normalized = CaseWorkspaceLayoutPreference.Normalize(layout);
        using IObjectSpace objectSpace = application.CreateObjectSpace(typeof(ApplicationUser));
        ApplicationUser? userInOs = objectSpace.GetObjectByKey<ApplicationUser>(user.ID);
        if (userInOs == null)
            return;

        if (string.Equals(
                CaseWorkspaceLayoutPreference.Normalize(userInOs.PreferredCaseWorkspaceLayout),
                normalized,
                StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        userInOs.PreferredCaseWorkspaceLayout = normalized;
        UserCultureHelper.TryCommitUserPreference(objectSpace);

        if (SecuritySystem.CurrentUser is ApplicationUser sessionUser)
            sessionUser.PreferredCaseWorkspaceLayout = normalized;
    }
}