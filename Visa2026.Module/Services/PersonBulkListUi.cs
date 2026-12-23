using System.Globalization;

namespace Visa2026.Module.Services;

/// <summary>Shared labels for Bulk Address and Travel list loading.</summary>
public static class PersonBulkListUi
{
    public static string LoadingLabel()
    {
        var name = CultureInfo.CurrentUICulture.Name ?? string.Empty;
        if (name.StartsWith("tr", StringComparison.OrdinalIgnoreCase))
            return "Yükleniyor…";
        if (name.StartsWith("tk", StringComparison.OrdinalIgnoreCase))
            return "Ýüklenýär…";
        if (name.StartsWith("ru", StringComparison.OrdinalIgnoreCase))
            return "Загрузка…";
        return "Loading…";
    }
}