#nullable enable

using System.Collections.Generic;
using DevExpress.ExpressApp;
using Visa2026.Module.BusinessObjects;
using Visa2026.Module.Services.WordReports;

namespace Visa2026.Module.Services.UserReports;

/// <summary>
/// Copies a clonable template onto the open case as This profile only.
/// Project contract and Department come from the case. Data stays with the source.
/// </summary>
public static class ApplicationProfileClonableTemplate
{
    public static ApplicationProfileTemplate CloneOntoCase(
        IObjectSpace objectSpace,
        ApplicationProfileInstance application,
        Guid sourceTemplateId,
        string templateName)
    {
        ArgumentNullException.ThrowIfNull(objectSpace);
        ArgumentNullException.ThrowIfNull(application);

        var source = objectSpace.GetObjectByKey<ApplicationProfileTemplate>(sourceTemplateId)
            ?? throw new UserFriendlyException("The clonable template is no longer available.");
        var profile = application.ApplicationProfile
            ?? throw new UserFriendlyException("This case has no application profile.");
        if (source.CatalogScope != ApplicationProfileTemplateCatalogScope.Clonable
            || source.ApplicationProfileId != profile.ID)
        {
            throw new UserFriendlyException("Clone a template from this application type.");
        }

        var sourceUser = ApplicationProfileNestedTemplateCatalogHelper.TryResolveMergeTemplate(objectSpace, source);
        if (sourceUser == null || !HasPassedValidation(sourceUser))
            throw new UserFriendlyException("This template did not pass validation, so it cannot be cloned.");

        var viaMinistry = profile.ProgressRoute == ApplicationProfileInstanceProgressRouteKind.ViaMinistries;
        var bytes = source.TemplateFile?.Content;
        if (bytes == null || bytes.Length == 0)
            throw new UserFriendlyException("The clonable template has no file.");

        var inherited = SnapshotPlaceholders(sourceUser);
        var cloneName = ApplicationReportPackageCatalogSortHelper.WithFreshCloneName(templateName);
        var request = new ApplicationProfileTemplateSaveRequest
        {
            ObjectSpace = objectSpace,
            Profile = profile,
            TemplateName = cloneName,
            TemplateKind = source.TemplateKind,
            DataScope = source.DataScope,
            CatalogScope = ApplicationProfileTemplateCatalogScope.ProfileSpecific,
            Content = bytes,
            FileName = cloneName
                + (source.TemplateKind == ApplicationProfileTemplateKind.Excel ? ".xlsx" : ".docx"),
            SetApplicability = true,
            ApplicableProjectContractId = viaMinistry ? application.ProjectContract?.ID : null,
            ApplicableDepartmentId = viaMinistry ? application.Department?.ID : null,
            ApplicableMigrationServiceId = viaMinistry ? null : application.MigrationService?.ID,
            AllowOverwriteByName = false,
            UniqueNameExceptTemplateId = source.ID,
        };
        var saved = ApplicationProfileTemplateSaveHelper.Save(request);
        saved.ValidationInherited = true;
        var savedUser = request.LinkedUserTemplate
            ?? throw new UserFriendlyException("The cloned template could not be prepared.");
        CopyMergeSetup(objectSpace, sourceUser, savedUser, inherited);
        objectSpace.CommitChanges();
        return saved;
    }

    /// <summary>True when add-to-clonable already extracted placeholders and every one is valid.</summary>
    public static bool HasPassedValidation(UserReportTemplate? userTemplate)
    {
        var placeholders = userTemplate?.Placeholders;
        return placeholders != null
            && placeholders.Count > 0
            && placeholders.All(placeholder => placeholder != null && placeholder.IsValid);
    }

    private static List<PlaceholderSnapshot> SnapshotPlaceholders(UserReportTemplate sourceUser)
    {
        var inherited = new List<PlaceholderSnapshot>();
        if (sourceUser.Placeholders == null)
            return inherited;

        foreach (var placeholder in sourceUser.Placeholders)
        {
            if (placeholder == null || string.IsNullOrWhiteSpace(placeholder.PlaceholderKey))
                continue;

            inherited.Add(new PlaceholderSnapshot(
                placeholder.PlaceholderKey,
                placeholder.IsValid,
                placeholder.ResolvedPropertyPath ?? string.Empty,
                placeholder.ExampleValue ?? string.Empty,
                placeholder.ValidationError ?? string.Empty));
        }

        return inherited;
    }

    private static void CopyMergeSetup(
        IObjectSpace objectSpace,
        UserReportTemplate sourceUser,
        UserReportTemplate savedUser,
        List<PlaceholderSnapshot> inherited)
    {
        if (sourceUser.ID == savedUser.ID)
            return;

        savedUser.ExcelMergeMode = sourceUser.ExcelMergeMode;
        savedUser.TemplateOutputFormat = sourceUser.TemplateOutputFormat;
        savedUser.RootBoType = sourceUser.RootBoType;
        if (savedUser.Placeholders is { Count: > 0 } || inherited.Count == 0)
            return;

        foreach (var placeholder in inherited)
        {
            var copy = objectSpace.CreateObject<UserReportPlaceholder>();
            copy.Template = savedUser;
            copy.PlaceholderKey = placeholder.Key;
            copy.IsValid = placeholder.IsValid;
            copy.ResolvedPropertyPath = placeholder.ResolvedPropertyPath;
            copy.ExampleValue = placeholder.ExampleValue;
            copy.ValidationError = placeholder.ValidationError;
            savedUser.Placeholders.Add(copy);
        }
    }

    private sealed record PlaceholderSnapshot(
        string Key,
        bool IsValid,
        string ResolvedPropertyPath,
        string ExampleValue,
        string ValidationError);
}