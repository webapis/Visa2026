using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DevExpress.ExpressApp;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Visa2026.Module.BusinessObjects;
using Visa2026.Module.Services;
using Visa2026.Module.Services.UserReports;

namespace Visa2026.Module.Services.WordReports;

public enum ApplicationWordReportPackageEntryKind
{
    UserWord = 0,
    UserExcel = 1
}

public sealed class ApplicationWordReportPackageCatalogEntry
{
    public required string EntryKey { get; init; }

    public required string DisplayName { get; init; }

    public string? OutputFileName { get; init; }

    public ApplicationWordReportPackageEntryKind Kind { get; init; }

    public ApplicationWordReportPackageReadinessLevel Readiness { get; init; }

    public string? ReadinessMessageKey { get; init; }

    public IReadOnlyList<ApplicationWordReportPackageReadinessHint> ReadinessHints { get; init; } =
        Array.Empty<ApplicationWordReportPackageReadinessHint>();

    public Guid? UserReportTemplateId { get; init; }

    public Guid? ApplicationProfileTemplateId { get; init; }

    /// <summary>Officer Word/Excel nested row (this-profile or Shared) — catalog Delete moves it to Recycle Bin.</summary>
    public bool CanMoveToRecycleBin { get; init; }

    public DateTime? CreatedOnUtc { get; init; }

    public string? CreatedByUserName { get; init; }

    public DateTime? ModifiedOnUtc { get; init; }

    public string? ModifiedByUserName { get; init; }

    public DateTime? RecycledAtUtc { get; init; }

    public string? RecycledByUserName { get; init; }

    public ApplicationProfileTemplateCatalogScope CatalogScope { get; init; }

    public ApplicationProfileTemplateDataScope DataScope { get; init; }

    public int SortOrder { get; init; }

    public string? CategoryKey { get; init; }

    /// <summary>Shared library row that is included for this profile (ON).</summary>
    public bool IsSharedIncluded { get; init; }

    public bool ShowsSharedChip =>
        ApplicationProfileWizardTemplateScopeHelper.IsShared(CatalogScope);
}

public sealed class ApplicationWordReportPackageCatalog
{
    public required IReadOnlyList<ApplicationWordReportPackageCatalogEntry> Entries { get; init; }

    public IReadOnlyList<ApplicationWordReportPackageCatalogEntry> RecycleBinEntries { get; init; } =
        Array.Empty<ApplicationWordReportPackageCatalogEntry>();

    /// <summary>
    /// Full shared library for the Shared tab (included and not). Empty only when the
    /// catalog is the legacy seeded fallback (instance has no Application Profile).
    /// </summary>
    public IReadOnlyList<ApplicationWordReportPackageCatalogEntry> SharedEntries { get; init; } =
        Array.Empty<ApplicationWordReportPackageCatalogEntry>();

    /// <summary>Clonable library for this application profile. Same list on every case of the profile.</summary>
    public IReadOnlyList<ApplicationWordReportPackageCatalogEntry> ClonableEntries { get; init; } =
        Array.Empty<ApplicationWordReportPackageCatalogEntry>();

    /// <summary>
    /// Instance is bound to an Application Profile. Use This profile / Shared tabs
    /// even when This profile is empty; do not dump the seeded library as a flat list.
    /// </summary>
    public bool HasProfileNestedCatalog { get; init; }

    public int TotalCount => Entries.Count;

    public ApplicationWordReportPackageReadinessSummary ReadinessSummary =>
        ApplicationWordReportPackageReadinessSummary.Compute(Entries);
}

/// <summary>
/// Lists user-defined Word/Excel report templates visible for an application (Resminamalar catalog).
/// </summary>
public sealed class ApplicationWordReportPackageCatalogService
{
    private readonly IServiceProvider serviceProvider;

    public ApplicationWordReportPackageCatalogService(IServiceProvider serviceProvider)
    {
        this.serviceProvider = serviceProvider;
    }

    public ApplicationWordReportPackageCatalog Build(IObjectSpace objectSpace, ApplicationProfileInstance application) =>
        Build(objectSpace, application, WordReportGenerationContext.ForApplication());

    public ApplicationWordReportPackageCatalog Build(
        IObjectSpace objectSpace,
        ApplicationProfileInstance application,
        WordReportGenerationContext context)
    {
        if (objectSpace == null)
            throw new ArgumentNullException(nameof(objectSpace));
        if (application == null)
            throw new ArgumentNullException(nameof(application));
        if (context == null)
            throw new ArgumentNullException(nameof(context));

        var selectedItems = context.ResolveApplicationItems(objectSpace, application);
        var entries = new List<ApplicationWordReportPackageCatalogEntry>();

        if (ApplicationProfileNestedTemplateCatalogHelper.UsesProfileNestedCatalog(application, objectSpace))
        {
            entries.AddRange(BuildProfileNestedEntries(objectSpace, application, selectedItems));
            var recycleBin = BuildRecycleBinEntries(objectSpace, application).ToList();
            return new ApplicationWordReportPackageCatalog
            {
                Entries = entries,
                RecycleBinEntries = recycleBin,
                SharedEntries = BuildSharedLibraryEntries(objectSpace, entries, recycleBin),
                ClonableEntries = BuildClonableEntries(objectSpace, application),
                HasProfileNestedCatalog = true,
            };
        }

        var visibilityService = serviceProvider.GetService<IUserReportVisibilityService>();
        if (visibilityService != null)
        {
            var userTemplates = UserReportTemplateVisibilityHelper.GetVisibleActiveTemplates(
                objectSpace, visibilityService, application)
                .Where(template => WordReportDefinitionScopeHelper.MatchesUserTemplateScope(
                    template.RootBoType, context.Scope));

            foreach (var template in userTemplates.OrderBy(t => t.SortOrder).ThenBy(t => t.TemplateName))
            {
                var loadedTemplate = objectSpace.GetObjectsQuery<UserReportTemplate>()
                    .Include(t => t.Placeholders)
                    .FirstOrDefault(t => t.ID == template.ID)
                    ?? template;
                var fileSizes = ApplicationProfileNestedTemplateCatalogHelper.ReadStoredFileSizes(
                    objectSpace,
                    ApplicationProfileNestedTemplateCatalogHelper.TryFileDataId(
                        objectSpace,
                        loadedTemplate,
                        nameof(UserReportTemplate.TemplateFile)) is Guid fileId
                        ? new[] { fileId }
                        : Array.Empty<Guid>());
                var hasFile = fileSizes.Values.Any(size => size > 0);

                var (level, messageKey) = hasFile
                    ? ApplicationWordReportPackageReadinessEvaluator.EvaluateUserTemplate(
                        objectSpace, application, loadedTemplate, selectedItems, requireLoadedTemplateFile: false)
                    : (ApplicationWordReportPackageReadinessLevel.Warning,
                        "ApplicationReportPackage.Readiness.NoTemplateFile");
                var dryRunHints = ApplicationWordReportPackageDryRunEvaluator.CollectUserTemplateHints(
                    objectSpace, application, loadedTemplate, selectedItems);
                (level, messageKey) = ApplicationWordReportPackageReadinessEvaluator.ApplyDryRunHints(
                    level, messageKey, dryRunHints);

                entries.Add(new ApplicationWordReportPackageCatalogEntry
                {
                    EntryKey = BuildUserEntryKey(template),
                    DisplayName = template.TemplateName ?? string.Empty,
                    OutputFileName = template.TemplateOutputFormat == TemplateOutputFormat.Excel
                        ? ZipEntryFileNameSanitizer.BuildReportEntryName(template.TemplateName, ".xlsx")
                        : ZipEntryFileNameSanitizer.BuildReportEntryName(template.TemplateName, ".docx"),
                    Kind = template.TemplateOutputFormat == TemplateOutputFormat.Excel
                        ? ApplicationWordReportPackageEntryKind.UserExcel
                        : ApplicationWordReportPackageEntryKind.UserWord,
                    Readiness = level,
                    ReadinessMessageKey = messageKey,
                    ReadinessHints = ApplicationWordReportPackageReadinessEvaluator.WithInvalidPlaceholderHints(
                        loadedTemplate,
                        dryRunHints),
                    UserReportTemplateId = template.ID,
                    CreatedOnUtc = template.CreatedOnUtc,
                    CreatedByUserName = template.CreatedByUserName,
                    ModifiedOnUtc = template.ModifiedOnUtc,
                    ModifiedByUserName = template.ModifiedByUserName
                });
            }
        }

        return new ApplicationWordReportPackageCatalog
        {
            Entries = entries,
            HasProfileNestedCatalog = false,
        };
    }

    private IEnumerable<ApplicationWordReportPackageCatalogEntry> BuildProfileNestedEntries(
        IObjectSpace objectSpace,
        ApplicationProfileInstance application,
        IList<ApplicationRosterMergeLine> selectedItems)
    {
        var profileTemplates = ApplicationProfileNestedTemplateCatalogHelper
            .GetOrderedTemplates(application, objectSpace);
        var userByName = ApplicationProfileNestedTemplateCatalogHelper.LoadActiveUserTemplatesByName(
            objectSpace,
            profileTemplates.Select(template => template.TemplateName));
        var fileSizes = ApplicationProfileNestedTemplateCatalogHelper.ReadStoredFileSizes(
            objectSpace,
            CollectCatalogFileIds(objectSpace, profileTemplates, userByName));

        foreach (var profileTemplate in profileTemplates)
        {
            userByName.TryGetValue(profileTemplate.TemplateName ?? string.Empty, out var nameMatches);
            var userTemplate = ApplicationProfileNestedTemplateCatalogHelper.PickMergeTemplate(
                nameMatches,
                profileTemplate.TemplateKind);

            var profileFileSize = FileSize(
                fileSizes, objectSpace, profileTemplate, nameof(ApplicationProfileTemplate.TemplateFile));
            var userFileSize = userTemplate == null
                ? 0
                : FileSize(fileSizes, objectSpace, userTemplate, nameof(UserReportTemplate.TemplateFile));
            var inheritedValidation = InheritsClonableValidation(profileTemplate);
            ApplicationWordReportPackageReadinessLevel level;
            string? messageKey;
            IReadOnlyList<ApplicationWordReportPackageReadinessHint> dryRunHints;
            if (inheritedValidation)
            {
                (level, messageKey) = EvaluateInheritedCloneReadiness(
                    userTemplate, profileFileSize, userFileSize);
                dryRunHints = Array.Empty<ApplicationWordReportPackageReadinessHint>();
            }
            else
            {
                (level, messageKey) = EvaluateProfileTemplateReadiness(
                    objectSpace,
                    application,
                    userTemplate,
                    selectedItems,
                    profileFileSize,
                    userFileSize);
                dryRunHints = userTemplate != null
                    ? ApplicationWordReportPackageDryRunEvaluator.CollectUserTemplateHints(
                        objectSpace, application, userTemplate, selectedItems)
                    : Array.Empty<ApplicationWordReportPackageReadinessHint>();
                (level, messageKey) = ApplicationWordReportPackageReadinessEvaluator.ApplyDryRunHints(
                    level, messageKey, dryRunHints);
            }

            yield return new ApplicationWordReportPackageCatalogEntry
            {
                EntryKey = ApplicationProfileNestedTemplateCatalogHelper.BuildEntryKey(profileTemplate),
                DisplayName = profileTemplate.TemplateName ?? string.Empty,
                OutputFileName = ApplicationProfileNestedTemplateCatalogHelper.ResolveOutputFileName(
                    profileTemplate,
                    userTemplate),
                Kind = ApplicationProfileNestedTemplateCatalogHelper.ResolveEntryKind(
                    profileTemplate,
                    userTemplate),
                Readiness = level,
                ReadinessMessageKey = messageKey,
                ReadinessHints = inheritedValidation
                    ? dryRunHints
                    : ApplicationWordReportPackageReadinessEvaluator.WithInvalidPlaceholderHints(
                        userTemplate,
                        dryRunHints),
                UserReportTemplateId = userTemplate?.ID,
                ApplicationProfileTemplateId = profileTemplate.ID,
                CanMoveToRecycleBin = ApplicationProfileTemplateRecycleBin.CanMoveToRecycleBin(
                    profileTemplate),
                CreatedOnUtc = profileTemplate.CreatedOnUtc ?? userTemplate?.CreatedOnUtc,
                CreatedByUserName = profileTemplate.CreatedByUserName ?? userTemplate?.CreatedByUserName,
                ModifiedOnUtc = profileTemplate.ModifiedOnUtc ?? userTemplate?.ModifiedOnUtc,
                ModifiedByUserName = profileTemplate.ModifiedByUserName ?? userTemplate?.ModifiedByUserName,
                CatalogScope = profileTemplate.CatalogScope,
                DataScope = profileTemplate.DataScope,
                SortOrder = profileTemplate.SortOrder,
                CategoryKey = profileTemplate.CategoryKey,
                IsSharedIncluded = ApplicationProfileWizardTemplateScopeHelper.IsShared(
                    profileTemplate.CatalogScope),
            };
        }
    }

    private IReadOnlyList<ApplicationWordReportPackageCatalogEntry> BuildClonableEntries(
        IObjectSpace objectSpace,
        ApplicationProfileInstance application)
    {
        var templates = ApplicationProfileNestedTemplateCatalogHelper.GetClonableTemplates(application, objectSpace);
        if (templates.Count == 0)
            return Array.Empty<ApplicationWordReportPackageCatalogEntry>();

        var userByName = ApplicationProfileNestedTemplateCatalogHelper.LoadActiveUserTemplatesByName(
            objectSpace,
            templates.Select(template => template.TemplateName));
        var fileSizes = ApplicationProfileNestedTemplateCatalogHelper.ReadStoredFileSizes(
            objectSpace,
            CollectCatalogFileIds(objectSpace, templates, userByName));
        var list = new List<ApplicationWordReportPackageCatalogEntry>(templates.Count);
        foreach (var profileTemplate in templates)
        {
            userByName.TryGetValue(profileTemplate.TemplateName ?? string.Empty, out var nameMatches);
            var userTemplate = ApplicationProfileNestedTemplateCatalogHelper.PickMergeTemplate(
                nameMatches,
                profileTemplate.TemplateKind);
            var (level, messageKey) = EvaluateClonableReadiness(
                userTemplate,
                FileSize(fileSizes, objectSpace, profileTemplate, nameof(ApplicationProfileTemplate.TemplateFile)),
                userTemplate == null
                    ? 0
                    : FileSize(fileSizes, objectSpace, userTemplate, nameof(UserReportTemplate.TemplateFile)));
            list.Add(new ApplicationWordReportPackageCatalogEntry
            {
                EntryKey = ApplicationProfileNestedTemplateCatalogHelper.BuildEntryKey(profileTemplate),
                DisplayName = profileTemplate.TemplateName ?? string.Empty,
                OutputFileName = ApplicationProfileNestedTemplateCatalogHelper.ResolveOutputFileName(
                    profileTemplate,
                    userTemplate),
                Kind = ApplicationProfileNestedTemplateCatalogHelper.ResolveEntryKind(
                    profileTemplate,
                    userTemplate),
                Readiness = level,
                ReadinessMessageKey = messageKey,
                ReadinessHints = level == ApplicationWordReportPackageReadinessLevel.Warning
                    ? ApplicationWordReportPackageReadinessEvaluator.WithInvalidPlaceholderHints(
                        userTemplate,
                        Array.Empty<ApplicationWordReportPackageReadinessHint>())
                    : Array.Empty<ApplicationWordReportPackageReadinessHint>(),
                UserReportTemplateId = userTemplate?.ID,
                ApplicationProfileTemplateId = profileTemplate.ID,
                CanMoveToRecycleBin = ApplicationProfileTemplateRecycleBin.CanMoveToRecycleBin(
                    profileTemplate),
                CreatedOnUtc = profileTemplate.CreatedOnUtc,
                CreatedByUserName = profileTemplate.CreatedByUserName,
                ModifiedOnUtc = profileTemplate.ModifiedOnUtc,
                ModifiedByUserName = profileTemplate.ModifiedByUserName,
                CatalogScope = profileTemplate.CatalogScope,
                DataScope = profileTemplate.DataScope,
                SortOrder = profileTemplate.SortOrder,
            });
        }

        return list;
    }

    private IReadOnlyList<ApplicationWordReportPackageCatalogEntry> BuildSharedLibraryEntries(
        IObjectSpace objectSpace,
        IReadOnlyList<ApplicationWordReportPackageCatalogEntry> thisProfileEntries,
        IReadOnlyList<ApplicationWordReportPackageCatalogEntry> recycleBinEntries)
    {
        var sharedRows = ApplicationProfileWizardTemplateCatalog.Build(objectSpace).Shared;
        if (sharedRows.Count == 0)
            return Array.Empty<ApplicationWordReportPackageCatalogEntry>();

        var recycledNames = new HashSet<string>(
            (recycleBinEntries ?? Array.Empty<ApplicationWordReportPackageCatalogEntry>())
                .Select(entry => entry.DisplayName)
                .Where(name => !string.IsNullOrWhiteSpace(name)),
            StringComparer.OrdinalIgnoreCase);

        var includedByName = thisProfileEntries
            .Where(entry => entry.ShowsSharedChip)
            .GroupBy(entry => entry.DisplayName, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.First(), StringComparer.OrdinalIgnoreCase);

        var list = new List<ApplicationWordReportPackageCatalogEntry>(sharedRows.Count);
        foreach (var row in sharedRows)
        {
            if (recycledNames.Contains(row.Name))
                continue;

            if (includedByName.TryGetValue(row.Name, out var included))
            {
                list.Add(included);
                continue;
            }

            var kind = row.Kind == ApplicationProfileTemplateKind.Excel
                ? ApplicationWordReportPackageEntryKind.UserExcel
                : ApplicationWordReportPackageEntryKind.UserWord;
            var extension = kind == ApplicationWordReportPackageEntryKind.UserExcel ? ".xlsx" : ".docx";
            list.Add(new ApplicationWordReportPackageCatalogEntry
            {
                EntryKey = BuildUserEntryKey(row.UserReportTemplateId),
                DisplayName = row.Name,
                OutputFileName = ZipEntryFileNameSanitizer.BuildReportEntryName(row.Name, extension),
                Kind = kind,
                Readiness = ApplicationWordReportPackageReadinessLevel.Ready,
                UserReportTemplateId = row.UserReportTemplateId,
                CanMoveToRecycleBin = true,
                CatalogScope = row.Scope,
                DataScope = row.DataScope,
                SortOrder = row.SortOrder,
                CategoryKey = row.CategoryKeys.FirstOrDefault(),
                IsSharedIncluded = false,
            });
        }

        return list;
    }

    private IEnumerable<ApplicationWordReportPackageCatalogEntry> BuildRecycleBinEntries(
        IObjectSpace objectSpace,
        ApplicationProfileInstance application)
    {
        var recycled = ApplicationProfileNestedTemplateCatalogHelper.GetRecycledTemplates(application, objectSpace);
        var userByName = ApplicationProfileNestedTemplateCatalogHelper.LoadActiveUserTemplatesByName(
            objectSpace,
            recycled.Select(template => template.TemplateName));

        foreach (var profileTemplate in recycled)
        {
            userByName.TryGetValue(profileTemplate.TemplateName ?? string.Empty, out var nameMatches);
            var userTemplate = ApplicationProfileNestedTemplateCatalogHelper.PickMergeTemplate(
                nameMatches,
                profileTemplate.TemplateKind);

            yield return new ApplicationWordReportPackageCatalogEntry
            {
                EntryKey = ApplicationProfileNestedTemplateCatalogHelper.BuildEntryKey(profileTemplate),
                DisplayName = profileTemplate.TemplateName ?? string.Empty,
                OutputFileName = ApplicationProfileNestedTemplateCatalogHelper.ResolveOutputFileName(
                    profileTemplate,
                    userTemplate),
                Kind = ApplicationProfileNestedTemplateCatalogHelper.ResolveEntryKind(
                    profileTemplate,
                    userTemplate),
                Readiness = ApplicationWordReportPackageReadinessLevel.Warning,
                ReadinessMessageKey = "ApplicationReportPackage.RecycleBin.InBin",
                UserReportTemplateId = userTemplate?.ID,
                ApplicationProfileTemplateId = profileTemplate.ID,
                RecycledAtUtc = profileTemplate.RecycledAtUtc,
                RecycledByUserName = profileTemplate.RecycledByUserName,
                CreatedOnUtc = profileTemplate.CreatedOnUtc ?? userTemplate?.CreatedOnUtc,
                CreatedByUserName = profileTemplate.CreatedByUserName ?? userTemplate?.CreatedByUserName,
                ModifiedOnUtc = profileTemplate.ModifiedOnUtc ?? userTemplate?.ModifiedOnUtc,
                ModifiedByUserName = profileTemplate.ModifiedByUserName ?? userTemplate?.ModifiedByUserName,
            };
        }
    }

    private static IEnumerable<Guid> CollectCatalogFileIds(
        IObjectSpace objectSpace,
        IEnumerable<ApplicationProfileTemplate> profileTemplates,
        IReadOnlyDictionary<string, IReadOnlyList<UserReportTemplate>> userByName)
    {
        foreach (var profileTemplate in profileTemplates)
        {
            if (ApplicationProfileNestedTemplateCatalogHelper.TryFileDataId(
                    objectSpace,
                    profileTemplate,
                    nameof(ApplicationProfileTemplate.TemplateFile)) is Guid profileFileId)
            {
                yield return profileFileId;
            }
        }

        foreach (var matches in userByName.Values)
        {
            foreach (var userTemplate in matches)
            {
                if (ApplicationProfileNestedTemplateCatalogHelper.TryFileDataId(
                        objectSpace,
                        userTemplate,
                        nameof(UserReportTemplate.TemplateFile)) is Guid userFileId)
                {
                    yield return userFileId;
                }
            }
        }
    }

    private static int FileSize(
        IReadOnlyDictionary<Guid, int> sizes,
        IObjectSpace objectSpace,
        object owner,
        string navigationName)
    {
        if (ApplicationProfileNestedTemplateCatalogHelper.TryFileDataId(objectSpace, owner, navigationName)
            is not Guid fileId)
        {
            return 0;
        }

        return sizes.TryGetValue(fileId, out var size) ? size : 0;
    }

    private static bool InheritsClonableValidation(ApplicationProfileTemplate profileTemplate) =>
        profileTemplate.ValidationInherited
        || ApplicationReportPackageCatalogSortHelper.IsFreshCloneName(profileTemplate.TemplateName);

    /// <summary>
    /// A clone already passed placeholder validation on the clonable source.
    /// Missing file still warns. Case dry-run and placeholder checks do not.
    /// </summary>
    private static (ApplicationWordReportPackageReadinessLevel Level, string? MessageKey)
        EvaluateInheritedCloneReadiness(UserReportTemplate? userTemplate, int profileFileSize, int userFileSize)
    {
        if (userTemplate == null)
        {
            return (ApplicationWordReportPackageReadinessLevel.Warning,
                "ApplicationReportPackage.Readiness.ProfileTemplateUnlinked");
        }

        if (profileFileSize <= 0 && userFileSize <= 0)
        {
            return (ApplicationWordReportPackageReadinessLevel.Warning,
                "ApplicationReportPackage.Readiness.NoTemplateFile");
        }

        return (ApplicationWordReportPackageReadinessLevel.Ready, null);
    }

    /// <summary>
    /// Validation stored when the template was added to Clonable. Not a case dry-run.
    /// </summary>
    private static (ApplicationWordReportPackageReadinessLevel Level, string? MessageKey)
        EvaluateClonableReadiness(UserReportTemplate? userTemplate, int profileFileSize, int userFileSize)
    {
        if (userTemplate == null)
        {
            return (ApplicationWordReportPackageReadinessLevel.Warning,
                "ApplicationReportPackage.Readiness.ProfileTemplateUnlinked");
        }

        if (profileFileSize <= 0 && userFileSize <= 0)
        {
            return (ApplicationWordReportPackageReadinessLevel.Warning,
                "ApplicationReportPackage.Readiness.NoTemplateFile");
        }

        var placeholders = userTemplate.Placeholders;
        if (placeholders == null || placeholders.Count == 0)
        {
            return (ApplicationWordReportPackageReadinessLevel.Warning,
                "ApplicationReportPackage.Readiness.NotValidated");
        }

        if (placeholders.Any(placeholder => placeholder != null && !placeholder.IsValid))
        {
            return (ApplicationWordReportPackageReadinessLevel.Warning,
                "ApplicationReportPackage.Readiness.InvalidPlaceholders");
        }

        return (ApplicationWordReportPackageReadinessLevel.Ready, null);
    }

    private static (ApplicationWordReportPackageReadinessLevel Level, string? MessageKey)
        EvaluateProfileTemplateReadiness(
            IObjectSpace objectSpace,
            ApplicationProfileInstance application,
            UserReportTemplate? userTemplate,
            IList<ApplicationRosterMergeLine> selectedItems,
            int profileFileSize,
            int userFileSize)
    {
        if (userTemplate == null)
        {
            return (ApplicationWordReportPackageReadinessLevel.Warning,
                "ApplicationReportPackage.Readiness.ProfileTemplateUnlinked");
        }

        if (profileFileSize <= 0 && userFileSize <= 0)
        {
            return (ApplicationWordReportPackageReadinessLevel.Warning,
                "ApplicationReportPackage.Readiness.NoTemplateFile");
        }

        return ApplicationWordReportPackageReadinessEvaluator.EvaluateUserTemplate(
            objectSpace,
            application,
            userTemplate,
            selectedItems,
            requireLoadedTemplateFile: false);
    }

    internal static string BuildUserEntryKey(UserReportTemplate template) =>
        BuildUserEntryKey(template.ID);

    internal static string BuildUserEntryKey(Guid templateId) =>
        $"user:{templateId:D}";

    internal static bool TryParseUserTemplateId(string entryKey, out Guid templateId)
    {
        templateId = Guid.Empty;
        if (!entryKey.StartsWith("user:", StringComparison.Ordinal))
            return false;

        return Guid.TryParse(entryKey.AsSpan(5), out templateId) && templateId != Guid.Empty;
    }
}
