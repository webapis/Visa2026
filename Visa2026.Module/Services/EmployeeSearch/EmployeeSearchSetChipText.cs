namespace Visa2026.Module.Services.EmployeeSearch;

/// <summary>Text for the Find employees active-filter strip. Layout stays in CSS.</summary>
public static class EmployeeSearchSetChipText
{
    public static string Body(string field, string value) =>
        string.IsNullOrWhiteSpace(value) ? (field ?? string.Empty).Trim() : $"{field} {value}".Trim();

    public static string Title(string group, string field, string value)
    {
        var body = string.IsNullOrWhiteSpace(value)
            ? (field ?? string.Empty).Trim()
            : $"{field}: {value}";
        return string.IsNullOrWhiteSpace(group) ? body : group + " — " + body;
    }
}
