using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Caching.Memory;
using Visa2026.Module.Services.WordReports;

namespace Visa2026.Blazor.Server.Services;

/// <summary>
/// Generates the same Word/Excel bytes as Resminamalar Preview and opens them in desktop Office.
/// Preview files land in %LOCALAPPDATA%\Visa2026\ReportPreview with no template .meta.json, so Home Sync stays hidden.
/// </summary>
public sealed class ReportOfficePreviewBroker
{
    public const string FolderRelativePath = @"Visa2026\ReportPreview";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };

    private readonly IMemoryCache _cache;
    private readonly IServiceScopeFactory _scopeFactory;

    public ReportOfficePreviewBroker(IMemoryCache cache, IServiceScopeFactory scopeFactory)
    {
        _cache = cache;
        _scopeFactory = scopeFactory;
    }

    public ReportOfficePreviewLaunch Prepare(
        HttpContext http,
        Guid applicationId,
        string entryKey,
        IReadOnlyList<Guid>? applicationItemIds,
        string userName)
    {
        var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();
        var session = new ReportOfficePreviewSession
        {
            Token = token,
            UserName = userName,
            ApplicationId = applicationId,
            EntryKey = entryKey,
            ApplicationItemIds = applicationItemIds?.ToArray() ?? Array.Empty<Guid>(),
        };
        _cache.Set(CacheKey(token), session, TimeSpan.FromMinutes(5));
        _ = GenerateAsync(token);

        var baseUri = $"{http.Request.Scheme}://{http.Request.Host}";
        var launchUrl = "visa2026edit:preview"
            + "?token=" + token
            + "&base=" + Uri.EscapeDataString(baseUri)
            + "&folder=" + Uri.EscapeDataString(FolderRelativePath);
        return new ReportOfficePreviewLaunch
        {
            Token = token,
            LaunchUrl = launchUrl,
            UseOpener = !TemplateEditStagingPathHints.CanWriteOnThisMachine(http),
        };
    }

    public async Task<ReportOfficePreviewWriteResponse> WriteOnThisMachineAsync(
        HttpContext http,
        string token,
        string userName,
        CancellationToken cancellationToken)
    {
        if (!TemplateEditStagingPathHints.CanWriteOnThisMachine(http))
            return new ReportOfficePreviewWriteResponse { Available = false };

        var session = await WaitUntilReadyAsync(token, userName, cancellationToken).ConfigureAwait(false);
        if (session == null)
            return new ReportOfficePreviewWriteResponse { Available = true, Code = "exportFailed", Error = "The preview file is not ready." };

        if (session.Status == ReportOfficePreviewStatus.Failed)
        {
            return new ReportOfficePreviewWriteResponse
            {
                Available = true,
                Code = "exportFailed",
                Error = session.ErrorMessage,
            };
        }

        var folder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            FolderRelativePath);
        Directory.CreateDirectory(folder);

        var openedAny = false;
        string? lastPath = null;
        string? lastName = null;
        string? lastFormat = null;
        foreach (var file in session.Files)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var path = WritePreviewFile(folder, file);
            lastPath = path;
            lastName = Path.GetFileName(path);
            lastFormat = file.OutputFormat;
            if (TryStartOffice(path))
                openedAny = true;
        }

        return new ReportOfficePreviewWriteResponse
        {
            Available = true,
            Code = openedAny ? "opened" : "exported",
            Opened = openedAny,
            FileName = lastName ?? string.Empty,
            FolderName = folder,
            CopyPath = lastPath,
            OutputFormat = lastFormat ?? string.Empty,
            FileCount = session.Files.Count,
        };
    }

    public async Task<ReportOfficePreviewFilePayload?> ReadReadyFilesAsync(
        string token,
        CancellationToken cancellationToken)
    {
        if (!TryGet(token, out var session))
            return null;

        await WaitUntilSettledAsync(session, cancellationToken).ConfigureAwait(false);
        if (session.Status != ReportOfficePreviewStatus.Ready || session.Files.Count == 0)
            return null;

        return new ReportOfficePreviewFilePayload
        {
            FolderRelative = FolderRelativePath,
            Files = session.Files.Select(file => new ReportOfficePreviewFileItem
            {
                FileName = file.FileName,
                OutputFormat = file.OutputFormat,
                FileBase64 = Convert.ToBase64String(file.Content),
            }).ToList(),
        };
    }

    public bool TryReadStatus(string token, out bool pending, out bool failed, out string? error)
    {
        pending = false;
        failed = false;
        error = null;
        if (!TryGet(token, out var session))
            return false;

        pending = session.Status == ReportOfficePreviewStatus.Pending;
        failed = session.Status == ReportOfficePreviewStatus.Failed;
        error = session.ErrorMessage;
        return true;
    }

    public bool Complete(string token, JsonElement result)
    {
        if (!TryGet(token, out var session))
            return false;

        session.Completed = true;
        session.ResultJson = result.GetRawText();
        _cache.Set(CacheKey(token), session, TimeSpan.FromMinutes(5));
        return true;
    }

    /// <summary>
    /// An opener installed before <c>visa2026edit:preview</c> treats the link as Edit template and asks the
    /// template endpoint for this token. That request means the opener on the officer PC is out of date.
    /// </summary>
    public bool TryMarkOpenerOutdated(string token)
    {
        if (!TryGet(token, out var session))
            return false;

        if (session.Completed)
            return true;

        return Complete(token, JsonSerializer.SerializeToElement(new { code = "helperOutdated", opened = false }, JsonOptions));
    }

    public bool TryReadResult(string token, string userName, out bool completed, out JsonElement? result)
    {
        completed = false;
        result = null;
        if (!TryGet(token, out var session))
            return false;

        if (!string.Equals(session.UserName, userName, StringComparison.OrdinalIgnoreCase))
            return false;

        completed = session.Completed;
        if (!string.IsNullOrWhiteSpace(session.ResultJson))
            result = JsonSerializer.Deserialize<JsonElement>(session.ResultJson, JsonOptions);

        return true;
    }

    private async Task GenerateAsync(string token)
    {
        if (!TryGet(token, out var session))
            return;

        try
        {
            using var scope = _scopeFactory.CreateScope();
            var fileAccess = scope.ServiceProvider.GetRequiredService<ApplicationWordReportPackageFileAccess>();
            var itemIds = session.ApplicationItemIds.Length == 0 ? null : session.ApplicationItemIds;
            var bundle = await fileAccess
                .TryBuildPreviewBundleAsync(session.ApplicationId, session.EntryKey, itemIds)
                .ConfigureAwait(false);
            if (bundle == null || bundle.Originals.Count == 0)
            {
                session.Status = ReportOfficePreviewStatus.Failed;
                session.ErrorMessage = "The report could not be generated.";
            }
            else
            {
                var officeFiles = WordPerPersonDocumentMerger.CombineForOfficeOpen(
                    bundle.Originals,
                    bundle.CatalogOutputFileName);
                session.Files = officeFiles.Select(ToPreviewFile).Where(file => file.Content.Length > 0).ToList();
                session.Status = session.Files.Count == 0
                    ? ReportOfficePreviewStatus.Failed
                    : ReportOfficePreviewStatus.Ready;
                if (session.Status == ReportOfficePreviewStatus.Failed)
                    session.ErrorMessage = "The report could not be generated.";
            }
        }
        catch (Exception ex)
        {
            session.Status = ReportOfficePreviewStatus.Failed;
            session.ErrorMessage = ex.Message;
        }

        session.Ready.TrySetResult(true);
        _cache.Set(CacheKey(token), session, TimeSpan.FromMinutes(5));
    }

    private async Task<ReportOfficePreviewSession?> WaitUntilReadyAsync(
        string token,
        string userName,
        CancellationToken cancellationToken)
    {
        if (!TryGet(token, out var session))
            return null;

        if (!string.Equals(session.UserName, userName, StringComparison.OrdinalIgnoreCase))
            return null;

        await WaitUntilSettledAsync(session, cancellationToken).ConfigureAwait(false);
        return session;
    }

    private static async Task WaitUntilSettledAsync(ReportOfficePreviewSession session, CancellationToken cancellationToken)
    {
        if (session.Status != ReportOfficePreviewStatus.Pending)
            return;

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromMinutes(2));
        try
        {
            await session.Ready.Task.WaitAsync(timeout.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            session.Status = ReportOfficePreviewStatus.Failed;
            session.ErrorMessage = "The report took too long to generate.";
            session.Ready.TrySetResult(true);
        }
    }

    private static ReportOfficePreviewStoredFile ToPreviewFile(ApplicationWordReportGeneratedFile file)
    {
        var name = SanitizeFileName(
            ApplicationWordReportPackagePreviewBundle.BuildTimestampedOfficeDownloadFileName(file.FileName));
        var excel = name.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase)
            || name.EndsWith(".xlsm", StringComparison.OrdinalIgnoreCase);
        return new ReportOfficePreviewStoredFile
        {
            FileName = name,
            Content = file.Content,
            OutputFormat = excel ? "Excel" : "Word",
        };
    }

    private static string WritePreviewFile(string folder, ReportOfficePreviewStoredFile file)
    {
        var path = Path.Combine(folder, file.FileName);
        if (File.Exists(path))
        {
            try
            {
                File.SetAttributes(path, File.GetAttributes(path) & ~FileAttributes.ReadOnly);
                File.WriteAllBytes(path, file.Content);
            }
            catch (IOException)
            {
                var stem = Path.GetFileNameWithoutExtension(file.FileName);
                var ext = Path.GetExtension(file.FileName);
                path = Path.Combine(folder, stem + "-" + DateTime.Now.ToString("HHmmss") + ext);
                File.WriteAllBytes(path, file.Content);
            }
        }
        else
        {
            File.WriteAllBytes(path, file.Content);
        }

        File.SetAttributes(path, File.GetAttributes(path) | FileAttributes.ReadOnly);
        return path;
    }

    private static bool TryStartOffice(string path)
    {
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
            return false;

        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = path,
                UseShellExecute = true,
            });
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    private static string SanitizeFileName(string? fileName)
    {
        var name = Path.GetFileName(string.IsNullOrWhiteSpace(fileName) ? "report.docx" : fileName.Trim());
        foreach (var invalid in Path.GetInvalidFileNameChars())
            name = name.Replace(invalid, '_');

        return string.IsNullOrWhiteSpace(name) ? "report.docx" : name;
    }

    private bool TryGet(string token, out ReportOfficePreviewSession session)
    {
        session = null!;
        if (string.IsNullOrWhiteSpace(token) || token.Length > 128)
            return false;

        return _cache.TryGetValue(CacheKey(token), out session!) && session != null;
    }

    private static string CacheKey(string token) => "report-office-preview:" + token;
}

public enum ReportOfficePreviewStatus
{
    Pending,
    Ready,
    Failed,
}

public sealed class ReportOfficePreviewSession
{
    public string Token { get; init; } = string.Empty;

    public string UserName { get; init; } = string.Empty;

    public Guid ApplicationId { get; init; }

    public string EntryKey { get; init; } = string.Empty;

    public Guid[] ApplicationItemIds { get; init; } = Array.Empty<Guid>();

    public ReportOfficePreviewStatus Status { get; set; } = ReportOfficePreviewStatus.Pending;

    public string? ErrorMessage { get; set; }

    public List<ReportOfficePreviewStoredFile> Files { get; set; } = new();

    public TaskCompletionSource<bool> Ready { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public bool Completed { get; set; }

    public string? ResultJson { get; set; }
}

public sealed class ReportOfficePreviewStoredFile
{
    public string FileName { get; init; } = string.Empty;

    public byte[] Content { get; init; } = Array.Empty<byte>();

    public string OutputFormat { get; init; } = "Word";
}

public sealed class ReportOfficePreviewLaunch
{
    public string Token { get; set; } = string.Empty;

    public string LaunchUrl { get; set; } = string.Empty;

    public bool UseOpener { get; set; }
}

public sealed class ReportOfficePreviewWriteResponse
{
    public bool Available { get; set; }

    public string Code { get; set; } = string.Empty;

    public bool Opened { get; set; }

    public string FileName { get; set; } = string.Empty;

    public string FolderName { get; set; } = string.Empty;

    public string? CopyPath { get; set; }

    public string OutputFormat { get; set; } = string.Empty;

    public int FileCount { get; set; }

    public string? Error { get; set; }
}

public sealed class ReportOfficePreviewFilePayload
{
    public string FolderRelative { get; set; } = string.Empty;

    public List<ReportOfficePreviewFileItem> Files { get; set; } = new();
}

public sealed class ReportOfficePreviewFileItem
{
    public string FileName { get; set; } = string.Empty;

    public string OutputFormat { get; set; } = string.Empty;

    public string FileBase64 { get; set; } = string.Empty;
}

public sealed class ReportOfficePreviewPrepareRequest
{
    public string EntryKey { get; set; } = string.Empty;

    public string? ItemIds { get; set; }
}