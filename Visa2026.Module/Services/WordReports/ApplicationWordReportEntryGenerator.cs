using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using DevExpress.ExpressApp;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Visa2026.Module.BusinessObjects;
using Visa2026.Module.Services;
using Visa2026.Module.Services.ExcelReports;
using Visa2026.Module.Services.UserReports;

namespace Visa2026.Module.Services.WordReports;

public sealed class ApplicationWordReportGeneratedFile
{
    public required string FileName { get; init; }

    public required byte[] Content { get; init; }

    public required string ContentType { get; init; }
}

/// <summary>Generates one or many Resminamalar reports by stable catalog <see cref="ApplicationWordReportPackageCatalogEntry.EntryKey"/>.</summary>
public sealed class ApplicationWordReportEntryGenerator
{
    private readonly IServiceProvider serviceProvider;

    public ApplicationWordReportEntryGenerator(IServiceProvider serviceProvider)
    {
        this.serviceProvider = serviceProvider;
    }

    public Task<ApplicationWordReportGeneratedFile?> TryGenerateSingleAsync(
        IObjectSpace objectSpace,
        ApplicationProfileInstance application,
        string entryKey,
        CancellationToken cancellationToken = default) =>
        TryGenerateSingleAsync(objectSpace, application, entryKey, WordReportGenerationContext.ForApplication(), cancellationToken);

    public async Task<ApplicationWordReportGeneratedFile?> TryGenerateSingleAsync(
        IObjectSpace objectSpace,
        ApplicationProfileInstance application,
        string entryKey,
        WordReportGenerationContext context,
        CancellationToken cancellationToken = default)
    {
        if (objectSpace == null)
            throw new ArgumentNullException(nameof(objectSpace));
        if (application == null)
            throw new ArgumentNullException(nameof(application));
        if (context == null)
            throw new ArgumentNullException(nameof(context));
        if (string.IsNullOrWhiteSpace(entryKey))
            return null;

        var outputs = await GenerateEntryOutputsAsync(
                objectSpace,
                application,
                entryKey,
                context,
                Array.Empty<ApplicationWordReportPackageCatalogEntry>(),
                cancellationToken)
            .ConfigureAwait(false);
        var first = outputs.FirstOrDefault();
        if (first.Stream == null)
            return null;

        await using (first.Stream)
        {
            first.Stream.Position = 0;
            var bytes = first.Stream.ToArray();
            if (bytes.Length == 0)
                return null;

            return new ApplicationWordReportGeneratedFile
            {
                FileName = first.FileName,
                Content = bytes,
                ContentType = GetContentType(first.FileName)
            };
        }
    }

    public Task<IReadOnlyList<(string FileName, MemoryStream Stream)>> GenerateManyAsync(
        IObjectSpace objectSpace,
        ApplicationProfileInstance application,
        IReadOnlySet<string>? selectedEntryKeys,
        CancellationToken cancellationToken = default) =>
        GenerateManyAsync(objectSpace, application, selectedEntryKeys, WordReportGenerationContext.ForApplication(), cancellationToken);

    public async Task<IReadOnlyList<(string FileName, MemoryStream Stream)>> GenerateManyAsync(
        IObjectSpace objectSpace,
        ApplicationProfileInstance application,
        IReadOnlySet<string>? selectedEntryKeys,
        WordReportGenerationContext context,
        CancellationToken cancellationToken = default)
    {
        if (objectSpace == null)
            throw new ArgumentNullException(nameof(objectSpace));
        if (application == null)
            throw new ArgumentNullException(nameof(application));
        if (context == null)
            throw new ArgumentNullException(nameof(context));

        // Preview always asks for one catalog key. Rebuilding the full catalog (dry-run on
        // every nested template) doubled open time before any Word/PDF work started.
        if (selectedEntryKeys is { Count: 1 })
        {
            return await GenerateEntryOutputsAsync(
                    objectSpace,
                    application,
                    selectedEntryKeys.First(),
                    context,
                    Array.Empty<ApplicationWordReportPackageCatalogEntry>(),
                    cancellationToken)
                .ConfigureAwait(false);
        }

        var catalogService = serviceProvider.GetRequiredService<ApplicationWordReportPackageCatalogService>();
        var catalog = catalogService.Build(objectSpace, application, context);
        var keys = selectedEntryKeys == null || selectedEntryKeys.Count == 0
            ? catalog.Entries.Select(entry => entry.EntryKey).ToList()
            : catalog.Entries
                .Where(entry => selectedEntryKeys.Contains(entry.EntryKey))
                .Select(entry => entry.EntryKey)
                .ToList();

        var results = new List<(string FileName, MemoryStream Stream)>();
        foreach (var entryKey in keys)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var outputs = await GenerateEntryOutputsAsync(objectSpace, application, entryKey, context, catalog.Entries, cancellationToken)
                .ConfigureAwait(false);
            results.AddRange(outputs);
        }

        return results;
    }

    private async Task<List<(string FileName, MemoryStream Stream)>> GenerateEntryOutputsAsync(
        IObjectSpace objectSpace,
        ApplicationProfileInstance application,
        string entryKey,
        WordReportGenerationContext context,
        IReadOnlyList<ApplicationWordReportPackageCatalogEntry> catalogEntries,
        CancellationToken cancellationToken)
    {
        if (ApplicationProfileNestedTemplateCatalogHelper.TryParseEntryKey(entryKey, out var profileTemplateId))
        {
            return AlignOutputNames(await GenerateProfileEntryOutputsAsync(
                    objectSpace,
                    application,
                    profileTemplateId,
                    context,
                    catalogEntries,
                    cancellationToken)
                .ConfigureAwait(false));
        }

        if (entryKey.StartsWith("user:", StringComparison.Ordinal)
            && Guid.TryParse(entryKey.AsSpan(5), out var templateId))
        {
            return AlignOutputNames(await GenerateUserEntryOutputsAsync(
                    objectSpace,
                    application,
                    templateId,
                    context,
                    catalogEntries,
                    cancellationToken)
                .ConfigureAwait(false));
        }

        return new List<(string, MemoryStream)>();
    }

    private async Task<List<(string FileName, MemoryStream Stream)>> GenerateProfileEntryOutputsAsync(
        IObjectSpace objectSpace,
        ApplicationProfileInstance application,
        Guid profileTemplateId,
        WordReportGenerationContext context,
        IReadOnlyList<ApplicationWordReportPackageCatalogEntry> catalogEntries,
        CancellationToken cancellationToken)
    {
        var profileTemplate = ApplicationProfileNestedTemplateCatalogHelper.LoadProfileTemplate(
            objectSpace,
            profileTemplateId);
        if (profileTemplate == null
            || application.ApplicationProfile == null
            || profileTemplate.ApplicationProfileId != application.ApplicationProfile.ID)
        {
            return new List<(string, MemoryStream)>();
        }

        var userTemplate = ApplicationProfileNestedTemplateCatalogHelper.TryResolveMergeTemplate(
            objectSpace,
            profileTemplate);
        if (userTemplate == null)
            return new List<(string, MemoryStream)>();

        return await GenerateUserEntryOutputsAsync(
                objectSpace,
                application,
                userTemplate.ID,
                context,
                catalogEntries,
                cancellationToken,
                skipVisibilityCheck: true,
                profileFileSource: profileTemplate)
            .ConfigureAwait(false);
    }

    private async Task<List<(string FileName, MemoryStream Stream)>> GenerateUserEntryOutputsAsync(
        IObjectSpace objectSpace,
        ApplicationProfileInstance application,
        Guid templateId,
        WordReportGenerationContext context,
        IReadOnlyList<ApplicationWordReportPackageCatalogEntry> catalogEntries,
        CancellationToken cancellationToken,
        bool skipVisibilityCheck = false,
        ApplicationProfileTemplate? profileFileSource = null)
    {
        var visibilityService = serviceProvider.GetService<IUserReportVisibilityService>();
        if (visibilityService == null && !skipVisibilityCheck)
            return new List<(string, MemoryStream)>();

        IQueryable<UserReportTemplate> templateQuery = objectSpace.GetObjectsQuery<UserReportTemplate>()
            .Include(t => t.TemplateFile)
            .Include(t => t.Placeholders);
        if (!skipVisibilityCheck)
        {
            templateQuery = templateQuery
                .Include(t => t.ApplicableTypeLinks)
                    .ThenInclude(l => l.ApplicationType)
                .Include(t => t.ApplicableGroupLinks)
                    .ThenInclude(l => l.ApplicationTypeGroup)
                        .ThenInclude(g => g.Members)
                .Include(t => t.ApplicableProjectContractLinks)
                    .ThenInclude(l => l.ProjectContract);
        }

        var template = templateQuery.FirstOrDefault(t => t.ID == templateId && t.IsActive);

        if (template == null
            || (visibilityService != null
                && !skipVisibilityCheck
                && !visibilityService.IsTemplateVisible(template, application)))
            return new List<(string, MemoryStream)>();

        if (profileFileSource != null)
            template = ApplicationProfileNestedTemplateCatalogHelper.WithProfileFile(template, profileFileSource);

        var defaultFileName = ResolveDownloadFileName(template, catalogEntries);

        if (!UsesPerItemWordOutput(template, context, catalogEntries))
        {
            var stream = await GenerateUserEntryAsync(objectSpace, application, template, context, cancellationToken)
                .ConfigureAwait(false);
            return stream == null
                ? new List<(string, MemoryStream)>()
                : new List<(string, MemoryStream)> { (defaultFileName, stream) };
        }

        var selectedItems = context.ResolveApplicationItems(objectSpace, application);
        if (selectedItems.Count <= 1)
        {
            var outputs = new List<(string FileName, MemoryStream Stream)>();
            var only = selectedItems.FirstOrDefault();
            if (only == null)
                return outputs;

            cancellationToken.ThrowIfCancellationRequested();
            var ms = await GenerateUserEntryForItemAsync(template, only, cancellationToken).ConfigureAwait(false);
            if (ms != null)
                outputs.Add((BuildPerItemUserTemplateFileName(template, only), ms));
            return outputs;
        }

        var generated = await Task.WhenAll(selectedItems.Select(async item =>
        {
            cancellationToken.ThrowIfCancellationRequested();
            var ms = await GenerateUserEntryForItemAsync(template, item, cancellationToken).ConfigureAwait(false);
            return (Item: item, Stream: ms);
        })).ConfigureAwait(false);

        return generated
            .Where(pair => pair.Stream != null)
            .Select(pair => (BuildPerItemUserTemplateFileName(template, pair.Item), pair.Stream!))
            .ToList();
    }

    private async Task<MemoryStream?> GenerateUserEntryAsync(
        IObjectSpace objectSpace,
        ApplicationProfileInstance application,
        UserReportTemplate template,
        WordReportGenerationContext context,
        CancellationToken cancellationToken)
    {
        var selectedItems = context.ResolveApplicationItems(objectSpace, application);
        cancellationToken.ThrowIfCancellationRequested();
        var ms = new MemoryStream();
        if (template.GetEffectiveOutputFormat() == TemplateOutputFormat.Excel)
        {
            var excelReportGenerator = serviceProvider.GetService<IExcelReportGenerator>();
            if (excelReportGenerator == null)
                return null;

            await excelReportGenerator
                .GenerateAsync(template, application, ms, selectedItems)
                .ConfigureAwait(false);
        }
        else
        {
            var userReportGenerator = serviceProvider.GetService<IUserReportGenerator>();
            if (userReportGenerator == null)
                return null;

            await userReportGenerator
                .GenerateAsync(template, application, ms, selectedItems)
                .ConfigureAwait(false);
        }

        return ms;
    }

    private async Task<MemoryStream?> GenerateUserEntryForItemAsync(
        UserReportTemplate template,
        ApplicationRosterMergeLine applicationItem,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var ms = new MemoryStream();
        if (template.GetEffectiveOutputFormat() == TemplateOutputFormat.Excel)
        {
            var excelReportGenerator = serviceProvider.GetService<IExcelReportGenerator>();
            if (excelReportGenerator == null)
                return null;

            await excelReportGenerator.GenerateAsync(template, applicationItem, ms).ConfigureAwait(false);
        }
        else
        {
            var userReportGenerator = serviceProvider.GetService<IUserReportGenerator>();
            if (userReportGenerator == null)
                return null;

            await userReportGenerator.GenerateAsync(template, applicationItem, ms).ConfigureAwait(false);
        }

        return ms;
    }

    internal static bool UsesPerItemWordOutput(
        UserReportTemplate template,
        WordReportGenerationContext context,
        IReadOnlyList<ApplicationWordReportPackageCatalogEntry>? catalogEntries = null)
    {
        if (context.Scope != WordReportPackageScope.RosterPerson)
            return false;
        if (template.GetEffectiveOutputFormat() != TemplateOutputFormat.Word)
            return false;
        if (UserReportMergeDataHelper.UsesSingleDocumentItemList(template))
            return false;
        if (UserReportMergeDataHelper.IsApplicationHeaderOnlyWordTemplate(template))
            return false;
        if (UserReportMergeDataHelper.TemplateHasRowsLoop(template)
            && !UserReportMergeDataHelper.IsSahsyKagyzUserReportTemplate(template)
            && !UserReportMergeDataHelper.IsForma16UserReportTemplate(template)
            && !UserReportMergeDataHelper.TemplateUsesSahsyKagyzRowPlaceholders(template, template.Placeholders)
            && !UserReportMergeDataHelper.TemplateUsesRegistrationForm16RowPlaceholders(template, template.Placeholders))
        {
            return false;
        }
        if (catalogEntries != null)
        {
            foreach (var entry in catalogEntries)
            {
                var entryIsExcel = entry.Kind == ApplicationWordReportPackageEntryKind.UserExcel;
                var templateIsExcel = template.GetEffectiveOutputFormat() == TemplateOutputFormat.Excel;
                var sameTemplate = entry.UserReportTemplateId == template.ID
                    || (entryIsExcel == templateIsExcel
                        && string.Equals(entry.DisplayName, template.TemplateName, StringComparison.OrdinalIgnoreCase));
                if (sameTemplate
                    && entry.DataScope != ApplicationProfileTemplateDataScope.PeopleM2M)
                {
                    return false;
                }
            }
        }

        return template.RootBoType is UserReportBoType.ApplicationItem or UserReportBoType.Person
            || UserReportMergeDataHelper.IsSahsyKagyzUserReportTemplate(template)
            || UserReportMergeDataHelper.TemplateUsesSahsyKagyzRowPlaceholders(template, template.Placeholders);
    }

    private static string BuildPerItemUserTemplateFileName(UserReportTemplate template, ApplicationRosterMergeLine item)
    {
        var extension = template.GetEffectiveOutputFormat() == TemplateOutputFormat.Excel ? ".xlsx" : ".docx";
        var personPart = $"{item.Person_LastName}_{item.Person_FirstName}".Trim('_');
        if (string.IsNullOrWhiteSpace(personPart))
            personPart = item.ID.ToString("N")[..8];

        var label = $"{template.TemplateName}_{personPart}";
        return ZipEntryFileNameSanitizer.BuildReportEntryName(label, extension);
    }

    /// <summary>
    /// Nested profile catalogs use <c>profile:{id}</c> keys, not <c>user:{id}</c>. Matching only the
    /// user key made Excel merges download as <c>report_yyyyMMdd.docx</c>, so Preview ran Word PDF
    /// on spreadsheet bytes and showed a blank page.
    /// </summary>
    internal static string ResolveDownloadFileName(
        UserReportTemplate template,
        IReadOnlyList<ApplicationWordReportPackageCatalogEntry> catalogEntries)
    {
        ArgumentNullException.ThrowIfNull(template);

        var extension = template.GetEffectiveOutputFormat() == TemplateOutputFormat.Excel
            ? ".xlsx"
            : ".docx";

        catalogEntries ??= Array.Empty<ApplicationWordReportPackageCatalogEntry>();

        var catalogEntry = catalogEntries.FirstOrDefault(entry =>
                template.ID != Guid.Empty && entry.UserReportTemplateId == template.ID)
            ?? catalogEntries.FirstOrDefault(entry =>
                string.Equals(
                    entry.EntryKey,
                    ApplicationWordReportPackageCatalogService.BuildUserEntryKey(template),
                    StringComparison.Ordinal));

        if (catalogEntry?.OutputFileName is { Length: > 0 } outputFileName)
        {
            if (outputFileName.EndsWith(extension, StringComparison.OrdinalIgnoreCase))
                return outputFileName;

            return ZipEntryFileNameSanitizer.BuildReportEntryName(
                Path.GetFileNameWithoutExtension(outputFileName),
                extension);
        }

        var displayName = catalogEntry?.DisplayName;
        if (string.IsNullOrWhiteSpace(displayName))
            displayName = template.TemplateName;

        return ZipEntryFileNameSanitizer.BuildReportEntryName(displayName, extension);
    }

    /// <summary>
    /// Docker Preview runs LibreOffice, which picks Word vs Excel from the file extension.
    /// A <c>.docx</c> name on spreadsheet bytes downloaded as Word. Sniff the package and rename.
    /// </summary>
    private static List<(string FileName, MemoryStream Stream)> AlignOutputNames(
        List<(string FileName, MemoryStream Stream)> outputs)
    {
        if (outputs == null || outputs.Count == 0)
            return outputs ?? new List<(string, MemoryStream)>();

        var aligned = new List<(string FileName, MemoryStream Stream)>(outputs.Count);
        foreach (var (fileName, stream) in outputs)
        {
            if (stream == null || !stream.CanSeek || stream.Length == 0)
            {
                aligned.Add((fileName, stream));
                continue;
            }

            stream.Position = 0;
            var bytes = stream.ToArray();
            stream.Position = 0;
            aligned.Add((
                ApplicationWordReportOfficePreviewPdfConverter.AlignDownloadFileName(fileName, bytes),
                stream));
        }

        return aligned;
    }

    private static string GetContentType(string fileName)
    {
        if (fileName.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase)
            || fileName.EndsWith(".xlsm", StringComparison.OrdinalIgnoreCase))
        {
            return "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
        }

        return "application/vnd.openxmlformats-officedocument.wordprocessingml.document";
    }
}
