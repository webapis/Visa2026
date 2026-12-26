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

        var entries = new List<ApplicationWordReportPackageCatalogEntry>();

        if (ApplicationProfileNestedTemplateCatalogHelper.UsesProfileNestedCatalog(application, objectSpace))
        {
            entries.AddRange(BuildProfileNestedEntries(objectSpace, application));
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
                var fileSizes = ApplicationProfileNestedTemplateCatalogHelper.ReadStoredFileSizes(
                    objectSpace,
                    ApplicationProfileNestedTemplateCatalogHelper.TryFileDataId(
                        objectSpace,
                        template,
                        nameof(UserReportTemplate.TemplateFile)) is Guid fileId
                        ? new[] { fileId }
                        : Array.Empty<Guid>());
                var (level, messageKey) = EvaluateCaseReadiness(template, 0, fileSizes.Values.Sum());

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
        ApplicationProfileInstance application)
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
                profileTemplate.TemplateKind,
                allowUnmatchedFallback: false);

            var profileFileSize = FileSize(
                fileSizes, objectSpace, profileTemplate, nameof(ApplicationProfileTemplate.TemplateFile));
            var userFileSize = userTemplate == null
                ? 0
                : FileSize(fileSizes, objectSpace, userTemplate, nameof(UserReportTemplate.TemplateFile));
            if (userTemplate == null && profileFileSize > 0)
            {
                userTemplate = TryRepairMissingFormatMatchedMaster(objectSpace, profileTemplate);
                if (userTemplate != null)
                    userFileSize = profileFileSize;
            }
            var (level, messageKey) = EvaluateCaseReadiness(userTemplate, profileFileSize, userFileSize);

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
                profileTemplate.TemplateKind,
                allowUnmatchedFallback: false);
            var profileFileSize = FileSize(
                fileSizes, objectSpace, profileTemplate, nameof(ApplicationProfileTemplate.TemplateFile));
            var userFileSize = userTemplate == null
                ? 0
                : FileSize(fileSizes, objectSpace, userTemplate, nameof(UserReportTemplate.TemplateFile));
            if (userTemplate == null && profileFileSize > 0)
            {
                userTemplate = TryRepairMissingFormatMatchedMaster(objectSpace, profileTemplate);
                if (userTemplate != null)
                    userFileSize = profileFileSize;
            }
            var (level, messageKey) = EvaluateClonableReadiness(
                userTemplate,
                profileFileSize,
                userFileSize);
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

        var recycledKeys = new HashSet<string>(
            (recycleBinEntries ?? Array.Empty<ApplicationWordReportPackageCatalogEntry>())
                .Where(entry => !string.IsNullOrWhiteSpace(entry.DisplayName))
                .Select(entry => SharedNameKindKey(entry.DisplayName, entry.Kind)),
            StringComparer.OrdinalIgnoreCase);

        var includedByKey = thisProfileEntries
            .Where(entry => entry.ShowsSharedChip && !string.IsNullOrWhiteSpace(entry.DisplayName))
            .GroupBy(entry => SharedNameKindKey(entry.DisplayName, entry.Kind), StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.First(), StringComparer.OrdinalIgnoreCase);

        var list = new List<ApplicationWordReportPackageCatalogEntry>(sharedRows.Count);
        foreach (var row in sharedRows)
        {
            var kind = row.Kind == ApplicationProfileTemplateKind.Excel
                ? ApplicationWordReportPackageEntryKind.UserExcel
                : ApplicationWordReportPackageEntryKind.UserWord;
            var key = SharedNameKindKey(row.Name, kind);
            if (recycledKeys.Contains(key))
                continue;

            if (includedByKey.TryGetValue(key, out var included))
            {
                list.Add(included);
                continue;
            }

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
                profileTemplate.TemplateKind,
                allowUnmatchedFallback: false);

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

    /// <summary>
    /// Officers do not get warnings about empty fields or placeholders on a case template.
    /// Only a template that cannot be generated at all (no link, no file) is flagged.
    /// </summary>
    internal static (ApplicationWordReportPackageReadinessLevel Level, string? MessageKey)
        EvaluateCaseReadiness(UserReportTemplate? userTemplate, int profileFileSize, int userFileSize)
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

    internal static string BuildUserEntryKey(UserReportTemplate template) =>
        BuildUserEntryKey(template.ID);

    internal static string SharedNameKindKey(string? name, ApplicationWordReportPackageEntryKind kind) =>
        $"{(int)kind}|{(name ?? string.Empty).Trim()}";

    /// <summary>
    /// Self-heals an existing nested Word/Excel row whose master <see cref="UserReportTemplate"/>
    /// was previously overwritten by a same-name template of the other format. Uses an isolated
    /// non-secured ObjectSpace so the caller's ObjectSpace is never mutated or committed.
    /// </summary>
    private UserReportTemplate? TryRepairMissingFormatMatchedMaster(
        IObjectSpace callerObjectSpace,
        ApplicationProfileTemplate profileTemplate)
    {
        if (profileTemplate == null || profileTemplate.ID == Guid.Empty)
            return null;

        var factory = serviceProvider.GetService<INonSecuredObjectSpaceFactory>();
        if (factory == null)
            return null;

        Guid createdId;
        using (var repairOs = factory.CreateNonSecuredObjectSpace<UserReportTemplate>())
        {
            var reloaded = ApplicationProfileNestedTemplateCatalogHelper.LoadProfileTemplate(
                repairOs,
                profileTemplate.ID);
            if (reloaded == null || reloaded.TemplateFile == null || reloaded.TemplateFile.Content is not { Length: > 0 })
                return null;

            var linked = ApplicationProfileTemplateUserReportBridge.EnsureLinkedUserReportTemplate(
                repairOs,
                reloaded,
                ApplicationProfileWizardTemplateCatalog.RootBoFromDataScope(reloaded.DataScope));
            repairOs.CommitChanges();
            createdId = linked.ID;
        }

        if (createdId == Guid.Empty)
            return null;

        return callerObjectSpace.GetObjectsQuery<UserReportTemplate>()
            .Include(t => t.Placeholders)
            .FirstOrDefault(t => t.ID == createdId && t.IsActive);
    }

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
