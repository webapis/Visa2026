using System;
using System.Linq;
using DevExpress.ExpressApp;
using DevExpress.Persistent.BaseImpl.EF;
using Microsoft.EntityFrameworkCore;
using Visa2026.Module.BusinessObjects;
using Visa2026.Module.Services.WordReports;

namespace Visa2026.Module.Services.UserReports;

/// <summary>
/// Bridges <see cref="ApplicationProfileTemplate"/> rows to master <see cref="UserReportTemplate"/>
/// (files + staging) by template name — used from the Application Profile configuration wizard.
/// </summary>
public static class ApplicationProfileTemplateUserReportBridge
{
    public static UserReportTemplate? TryFindByName(
        IObjectSpace objectSpace,
        string? templateName,
        ApplicationProfileTemplateKind? kind = null)
    {
        if (objectSpace == null || string.IsNullOrWhiteSpace(templateName))
            return null;

        var name = templateName.Trim();
        var matches = objectSpace.GetObjectsQuery<UserReportTemplate>()
            .AsEnumerable()
            .Where(t =>
                t.IsActive
                && string.Equals(t.TemplateName, name, StringComparison.OrdinalIgnoreCase))
            .OrderBy(t => t.ID)
            .ToList();

        if (kind is ApplicationProfileTemplateKind expectedKind)
        {
            return ApplicationProfileNestedTemplateCatalogHelper.PickMergeTemplate(
                matches,
                expectedKind,
                allowUnmatchedFallback: false);
        }

        return matches.FirstOrDefault();
    }

    /// <summary>
    /// Finds or creates an active <see cref="UserReportTemplate"/> matching the profile nested row name
    /// and format (Word vs Excel), so Word and Excel templates may share the same display name.
    /// Copies nested <see cref="ApplicationProfileTemplate.TemplateFile"/> onto the master when the master has no content.
    /// </summary>
    public static UserReportTemplate EnsureLinkedUserReportTemplate(
        IObjectSpace objectSpace,
        ApplicationProfileTemplate profileTemplate,
        UserReportBoType? rootBoType = null)
    {
        ArgumentNullException.ThrowIfNull(objectSpace);
        ArgumentNullException.ThrowIfNull(profileTemplate);

        var name = profileTemplate.TemplateName?.Trim();
        if (string.IsNullOrEmpty(name))
            throw new InvalidOperationException("Profile template name is required.");

        var existing = ApplicationProfileNestedTemplateCatalogHelper.TryResolveMergeTemplate(
            objectSpace,
            profileTemplate,
            allowUnmatchedFallback: false);
        if (existing != null)
        {
            SyncKind(existing, profileTemplate, rootBoType);
            EnsureMasterHasFile(objectSpace, existing, profileTemplate);
            return existing;
        }

        // Inactive / soft-deleted name match — prefer revive over duplicate, but never
        // revive the other format (Word vs Excel) that shares this display name.
        var lowered = name.ToLower();
        var inactiveMatches = objectSpace.GetObjectsQuery<UserReportTemplate>()
            .Include(t => t.TemplateFile)
            .Where(t => !t.IsActive
                && t.TemplateName != null
                && t.TemplateName.ToLower() == lowered)
            .OrderBy(t => t.ID)
            .ToList();
        var inactive = ApplicationProfileNestedTemplateCatalogHelper.PickMergeTemplate(
            inactiveMatches,
            profileTemplate.TemplateKind,
            allowUnmatchedFallback: false);
        if (inactive != null)
        {
            inactive.IsActive = true;
            SyncKind(inactive, profileTemplate, rootBoType);
            EnsureMasterHasFile(objectSpace, inactive, profileTemplate);
            return inactive;
        }

        var created = objectSpace.CreateObject<UserReportTemplate>();
        created.TemplateName = name;
        created.IsActive = true;
        created.SortOrder = profileTemplate.SortOrder;
        SyncKind(created, profileTemplate, rootBoType);
        EnsureMasterHasFile(objectSpace, created, profileTemplate);
        return created;
    }

    public static bool HasExportableContent(UserReportTemplate template) =>
        template?.TemplateFile is { Size: > 0 }
        || (template?.TemplateFile?.Content?.Length > 0);

    public static void WriteMasterFile(
        IObjectSpace objectSpace,
        UserReportTemplate template,
        byte[] content,
        string fileName)
    {
        ArgumentNullException.ThrowIfNull(objectSpace);
        ArgumentNullException.ThrowIfNull(template);
        ArgumentNullException.ThrowIfNull(content);

        var resolvedName = string.IsNullOrWhiteSpace(fileName)
            ? (template.TemplateName + GetExtension(template))
            : fileName;
        if (template.GetEffectiveOutputFormat() == TemplateOutputFormat.Excel
            || resolvedName.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase)
            || resolvedName.EndsWith(".xlsm", StringComparison.OrdinalIgnoreCase))
        {
            content = ExcelPreviewPageLayout.StampFromContent(content);
        }

        template.TemplateFile ??= objectSpace.CreateObject<FileData>();
        template.TemplateFile.FileName = resolvedName;
        template.TemplateFile.Content = content;
        TemplateCatalogAuditStamp.Touch(template, SecuritySystem.CurrentUserName);
    }

    private static void SyncKind(
        UserReportTemplate userTemplate,
        ApplicationProfileTemplate profileTemplate,
        UserReportBoType? rootBoType)
    {
        userTemplate.TemplateOutputFormat = profileTemplate.TemplateKind == ApplicationProfileTemplateKind.Excel
            ? TemplateOutputFormat.Excel
            : TemplateOutputFormat.Word;
        userTemplate.RootBoType = rootBoType
            ?? ApplicationProfileWizardTemplateCatalog.RootBoFromDataScope(profileTemplate.DataScope);
    }

    private static void EnsureMasterHasFile(
        IObjectSpace objectSpace,
        UserReportTemplate userTemplate,
        ApplicationProfileTemplate profileTemplate)
    {
        if (HasExportableContent(userTemplate))
            return;

        var nested = profileTemplate.TemplateFile;
        var nestedBytes = nested?.Content;
        if (nestedBytes == null || nestedBytes.Length == 0)
            return;

        WriteMasterFile(
            objectSpace,
            userTemplate,
            nestedBytes,
            nested?.FileName ?? (userTemplate.TemplateName + GetExtension(userTemplate)));
    }

    private static string GetExtension(UserReportTemplate template) =>
        template.GetEffectiveOutputFormat() == TemplateOutputFormat.Excel ? ".xlsx" : ".docx";
}
