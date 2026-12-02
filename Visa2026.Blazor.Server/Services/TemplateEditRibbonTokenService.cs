using System.Security.Cryptography;
using Microsoft.Extensions.Options;
using Visa2026.Module.Services.UserReports;

namespace Visa2026.Blazor.Server.Services;

/// <summary>Issues and checks ribbon-sync tokens. The secret never leaves this server.</summary>
public sealed class TemplateEditRibbonTokenService
{
    private readonly string _secret;

    public TemplateEditRibbonTokenService(IOptions<TemplateEditStagingOptions> options)
    {
        _secret = ResolveSecret(options.Value.RibbonSyncKey);
    }

    public string IssueHost(string userName) =>
        TemplateEditRibbonToken.IssueHost(_secret, userName, DateTimeOffset.UtcNow.AddHours(12));

    public bool TryValidateHost(string? token, out string userName) =>
        TemplateEditRibbonToken.TryValidateHost(_secret, token, DateTimeOffset.UtcNow, out userName);

    private static string ResolveSecret(string? configured)
    {
        if (!string.IsNullOrWhiteSpace(configured))
            return configured.Trim();

        foreach (var directory in CandidateDirectories())
        {
            try
            {
                var path = Path.Combine(directory, "ribbon-sync.key");
                Directory.CreateDirectory(directory);
                if (File.Exists(path))
                {
                    var existing = File.ReadAllText(path).Trim();
                    if (existing.Length >= 32)
                        return existing;
                }

                var created = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
                File.WriteAllText(path, created);
                return created;
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
        }

        // The container cannot create the key file. A process-lifetime key still
        // lets the installer download; ribbon tokens reset when the process restarts.
        return Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
    }

    /// <summary>
    /// LocalApplicationData is empty for the Linux container user, and the app
    /// directory is not writable. An empty folder path would create Visa2026
    /// under /app and throw, which fails the installer download with HTTP 500.
    /// </summary>
    private static IEnumerable<string> CandidateDirectories()
    {
        var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        if (!string.IsNullOrWhiteSpace(local))
            yield return Path.Combine(local, "Visa2026");

        var temp = Path.GetTempPath();
        if (!string.IsNullOrWhiteSpace(temp))
            yield return Path.Combine(temp, "visa2026");
    }
}
