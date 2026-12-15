namespace Visa2026.Module.Services.OfficerShell;

/// <summary>Per-user Application Profile instance case workspace layout preference.</summary>
public static class CaseWorkspaceLayoutPreference
{
    public const string Section = "Section";
    public const string Hybrid = "Hybrid";

    /// <summary>Null/empty/unknown → Section (default).</summary>
    public static string Normalize(string? value) =>
        string.Equals(value, Hybrid, StringComparison.OrdinalIgnoreCase) ? Hybrid : Section;

    public static bool IsSection(string? value) =>
        string.Equals(Normalize(value), Section, StringComparison.OrdinalIgnoreCase);

    public static bool IsHybrid(string? value) =>
        string.Equals(Normalize(value), Hybrid, StringComparison.OrdinalIgnoreCase);
}