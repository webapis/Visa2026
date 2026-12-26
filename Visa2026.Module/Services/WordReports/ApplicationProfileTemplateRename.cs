#nullable enable

using System;
using System.IO;
using System.Linq;
using DevExpress.ExpressApp;
using DevExpress.Persistent.BaseImpl.EF;
using Visa2026.Module.BusinessObjects;
using Visa2026.Module.Localization;
using Visa2026.Module.Services.UserReports;

namespace Visa2026.Module.Services.WordReports;

/// <summary>
/// Renames a nested Resminamalar template after it has been added.
/// </summary>
public static class ApplicationProfileTemplateRename
{
    public const int MaxNameLength = 255;

    public static string? RejectionKey(string? requestedName, string? currentName, System.Collections.Generic.IEnumerable<string?> siblingNames)
    {
        var name = requestedName?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(name))
            return "ApplicationReportPackage.Rename.NameRequired";
        if (name.Length > MaxNameLength)
            return "ApplicationReportPackage.Rename.NameTooLong";
        if (string.Equals(name, currentName?.Trim(), StringComparison.OrdinalIgnoreCase))
            return null;

        foreach (var sibling in siblingNames ?? Array.Empty<string?>())
        {
            if (string.Equals(sibling?.Trim(), name, StringComparison.OrdinalIgnoreCase))
                return "ApplicationReportPackage.Rename.NameTaken";
        }

        return null;
    }

    public static void Rename(IObjectSpace objectSpace, ApplicationProfileTemplate template, string? requestedName)
    {
        ArgumentNullException.ThrowIfNull(objectSpace);
        ArgumentNullException.ThrowIfNull(template);

        var current = template.TemplateName?.Trim() ?? string.Empty;
        var templateKind = template.TemplateKind;
        var siblings = objectSpace.GetObjectsQuery<ApplicationProfileTemplate>()
            .Where(row => row.ID != template.ID
                && row.ApplicationProfileId == template.ApplicationProfileId
                && row.TemplateKind == templateKind)
            .Select(row => row.TemplateName)
            .ToList();
        var rejection = RejectionKey(requestedName, current, siblings);
        if (rejection != null)
            throw new UserFriendlyException(VisaUiMessages.Get(rejection));

        var name = requestedName!.Trim();
        if (string.Equals(name, current, StringComparison.OrdinalIgnoreCase))
            return;

        var linked = ApplicationProfileNestedTemplateCatalogHelper.TryResolveMergeTemplate(
            objectSpace,
            template,
            allowUnmatchedFallback: false);
        var othersUseCurrentName = !string.IsNullOrEmpty(current)
            && objectSpace.GetObjectsQuery<ApplicationProfileTemplate>()
                .Where(row => row.ID != template.ID
                    && row.TemplateKind == templateKind
                    && row.TemplateName != null)
                .Select(row => row.TemplateName)
                .ToList()
                .Any(rowName => string.Equals(rowName?.Trim(), current, StringComparison.OrdinalIgnoreCase));

        template.TemplateName = name;
        if (template.ValidationInherited
            || ApplicationReportPackageCatalogSortHelper.IsFreshCloneName(current))
        {
            template.ValidationInherited = true;
        }

        RenameMatchingFile(template.TemplateFile, current, name);

        if (linked != null && !othersUseCurrentName)
        {
            linked.TemplateName = name;
            RenameMatchingFile(linked.TemplateFile, current, name);
        }

        ApplicationProfileTemplateUserReportBridge.EnsureLinkedUserReportTemplate(objectSpace, template);
    }

    /// <summary>
    /// Renames a Shared catalog file that is not a nested row on the open profile.
    /// Shared includes that use the same name are renamed with it.
    /// </summary>
    public static void RenameSharedMaster(
        IObjectSpace objectSpace,
        Guid userReportTemplateId,
        string? requestedName)
    {
        ArgumentNullException.ThrowIfNull(objectSpace);
        var user = objectSpace.GetObjectByKey<UserReportTemplate>(userReportTemplateId)
            ?? throw new UserFriendlyException(VisaUiMessages.Get("ApplicationReportPackage.Rename.Failed"));

        var current = user.TemplateName?.Trim() ?? string.Empty;
        var masterIsExcel = user.GetEffectiveOutputFormat() == TemplateOutputFormat.Excel;
        var masterKind = masterIsExcel
            ? ApplicationProfileTemplateKind.Excel
            : ApplicationProfileTemplateKind.Word;
        var siblings = objectSpace.GetObjectsQuery<UserReportTemplate>()
            .Where(row => row.ID != user.ID)
            .AsEnumerable()
            .Where(row => (row.GetEffectiveOutputFormat() == TemplateOutputFormat.Excel) == masterIsExcel)
            .Select(row => row.TemplateName)
            .ToList();
        siblings.AddRange(objectSpace.GetObjectsQuery<ApplicationProfileTemplate>()
            .Where(row => row.TemplateKind == masterKind)
            .Select(row => row.TemplateName)
            .ToList()
            .Where(name => !string.Equals(name?.Trim(), current, StringComparison.OrdinalIgnoreCase)));

        var rejection = RejectionKey(requestedName, current, siblings);
        if (rejection != null)
            throw new UserFriendlyException(VisaUiMessages.Get(rejection));

        var name = requestedName!.Trim();
        if (string.Equals(name, current, StringComparison.OrdinalIgnoreCase))
            return;

        user.TemplateName = name;
        RenameMatchingFile(user.TemplateFile, current, name);

        var sharedRows = objectSpace.GetObjectsQuery<ApplicationProfileTemplate>()
            .Where(row => row.TemplateKind == masterKind && row.TemplateName != null)
            .ToList();
        foreach (var row in sharedRows)
        {
            if (!string.Equals(row.TemplateName?.Trim(), current, StringComparison.OrdinalIgnoreCase))
                continue;
            if (!ApplicationProfileWizardTemplateScopeHelper.IsShared(row.CatalogScope))
                continue;
            row.TemplateName = name;
            RenameMatchingFile(row.TemplateFile, current, name);
        }
    }

    private static void RenameMatchingFile(FileData? file, string oldName, string newName)
    {
        if (file == null || string.IsNullOrWhiteSpace(file.FileName) || string.IsNullOrWhiteSpace(oldName))
            return;

        var stem = Path.GetFileNameWithoutExtension(file.FileName);
        if (!string.Equals(stem, oldName, StringComparison.OrdinalIgnoreCase))
            return;

        var extension = Path.GetExtension(file.FileName);
        file.FileName = newName + extension;
    }
}
