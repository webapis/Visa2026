using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using DevExpress.ExpressApp;
using Visa2026.Module.BusinessObjects;
using Visa2026.Module.Services;

namespace Visa2026.Module.Services.WordReports;

public sealed class WordReportBundleBuilder : IWordReportBundleBuilder
{
    private readonly ApplicationWordReportEntryGenerator entryGenerator;

    public WordReportBundleBuilder(ApplicationWordReportEntryGenerator entryGenerator)
    {
        this.entryGenerator = entryGenerator;
    }

    public async Task<WordReportBundleResult> BuildZipAsync(
        ApplicationProfileInstance application,
        IObjectSpace objectSpace,
        Stream zipStream,
        IReadOnlySet<string>? selectedEntryKeys = null,
        WordReportGenerationContext? context = null,
        CancellationToken cancellationToken = default)
    {
        if (application == null)
            throw new ArgumentNullException(nameof(application));
        if (objectSpace == null)
            throw new ArgumentNullException(nameof(objectSpace));
        if (zipStream == null)
            throw new ArgumentNullException(nameof(zipStream));

        context ??= WordReportGenerationContext.ForApplication();

        var generated = await entryGenerator
            .GenerateManyAsync(objectSpace, application, selectedEntryKeys, context, cancellationToken)
            .ConfigureAwait(false);

        if (generated.Count == 0)
            throw new InvalidOperationException("No applicable reports for this application.");

        var results = generated
            .Select(item => (
                ZipEntryFileNameSanitizer.ToBundleEntryName(item.FileName, application.FullApplicationNumber),
                item.Stream))
            .ToList();

        try
        {
            var usedEntryNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            using (var archive = new ZipArchive(zipStream, ZipArchiveMode.Create, leaveOpen: true))
            {
                foreach (var (fileName, stream) in results)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    string entryName = ZipEntryFileNameSanitizer.EnsureUnique(fileName, usedEntryNames);
                    var entry = archive.CreateEntry(entryName, CompressionLevel.Fastest);
                    await using var entryStream = entry.Open();
                    stream.Position = 0;
                    await stream.CopyToAsync(entryStream, cancellationToken).ConfigureAwait(false);
                }
            }

            string zipName = BuildPackageZipFileName(application);

            return new WordReportBundleResult
            {
                ReportCount = results.Count,
                ZipFileName = zipName
            };
        }
        finally
        {
            foreach (var (_, stream) in results)
                stream.Dispose();
        }
    }

    /// <summary>
    /// Outer ZIP download name: application number with application date in parentheses
    /// (<c>11_-008 (10.11.2023).zip</c>) — no "Resminamalar" prefix.
    /// </summary>
    internal static string BuildPackageZipFileName(ApplicationProfileInstance application)
    {
        string number = ZipEntryFileNameSanitizer.FlattenApplicationNumber(application.FullApplicationNumber);
        DateTime date = application.ApplicationDate == default ? DateTime.Now : application.ApplicationDate;
        string zipName = ZipEntryFileNameSanitizer.Sanitize(
            $"{number} ({date:dd.MM.yyyy}).zip",
            maxLength: 180);
        if (!zipName.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
            zipName += ".zip";
        return zipName;
    }
}
