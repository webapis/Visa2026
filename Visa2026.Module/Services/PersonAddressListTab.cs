using System.Globalization;
using DevExpress.Data.Filtering;

namespace Visa2026.Module.Services;

/// <summary>
/// Filter tabs on Employee addresses and Family member addresses:
/// All, Empty Address 1, Filled, and Search.
/// </summary>
public static class PersonAddressListTab
{
    public const string CriteriaKey = "PersonAddressListTab";

    public const string All = "all";
    public const string Empty = "empty";
    public const string Filled = "filled";
    public const string Search = "search";

    public readonly record struct TabInfo(string Key, string Label, string BackgroundHex, int Count);

    public static bool IsSearch(string? key) =>
        string.Equals(key?.Trim(), Search, StringComparison.OrdinalIgnoreCase);

    public static string Normalize(string? key)
    {
        if (IsSearch(key))
            return Search;
        if (string.Equals(key?.Trim(), Empty, StringComparison.OrdinalIgnoreCase))
            return Empty;
        if (string.Equals(key?.Trim(), Filled, StringComparison.OrdinalIgnoreCase))
            return Filled;
        return All;
    }

    public static string Label(string key)
    {
        var name = CultureInfo.CurrentUICulture.Name ?? string.Empty;
        var turkish = name.StartsWith("tr", StringComparison.OrdinalIgnoreCase);
        var turkmen = name.StartsWith("tk", StringComparison.OrdinalIgnoreCase);
        var russian = name.StartsWith("ru", StringComparison.OrdinalIgnoreCase);
        var normalized = Normalize(key);
        if (IsSearch(normalized))
            return turkish ? "Arama" : turkmen ? "Gözleg" : russian ? "Поиск" : "Search";
        if (normalized == Empty)
            return turkish ? "Boş Adres 1" : turkmen ? "Boş Address 1" : russian ? "Пустой адрес 1" : "Empty Address 1";
        if (normalized == Filled)
            return turkish ? "Dolu" : turkmen ? "Doly" : russian ? "Заполненные" : "Filled";
        return turkish ? "Tümü" : turkmen ? "Hemmesi" : russian ? "Все" : "All";
    }

    public static string BackgroundHex(string key) =>
        Normalize(key) switch
        {
            Empty => "#fdba74",
            Filled => "#86efac",
            _ => "#94a3b8",
        };

    public static CriteriaOperator? CriteriaFor(string? key) =>
        Normalize(key) switch
        {
            Empty => CriteriaOperator.Parse("IsNullOrEmpty([Address1Text])"),
            Filled => CriteriaOperator.Parse("Not IsNullOrEmpty([Address1Text])"),
            _ => null,
        };

    public static TabInfo Describe(string key, int count) =>
        new(Normalize(key), Label(key), IsSearch(key) ? string.Empty : BackgroundHex(key), count);

    public static string Hint(bool familyMembers)
    {
        var name = CultureInfo.CurrentUICulture.Name ?? string.Empty;
        var turkish = name.StartsWith("tr", StringComparison.OrdinalIgnoreCase);
        var turkmen = name.StartsWith("tk", StringComparison.OrdinalIgnoreCase);
        var russian = name.StartsWith("ru", StringComparison.OrdinalIgnoreCase);
        if (familyMembers)
        {
            return turkish
                ? "Her aile üyesi için Adres 1'i burada girin. Boş hücrede + görünür. Dolu Adres 1'e tıklayarak değiştirin. Değer, Kişi Girişi Kayıtlı veriler Adres 1 ile aynıdır."
                : turkmen
                    ? "Her maşgala agzasy üçin Salgy 1-i şu ýerde giriziň. Boş öýjükde + görünýär. Doly Salgy 1-e basyp üýtgediň. Gymmat, Şahsy giriş Ýatda saklanan maglumatlar Salgy 1 bilen deňdir."
                    : russian
                        ? "Укажите адрес 1 для каждого родственника здесь. В пустой ячейке показан +. Нажмите заполненный адрес 1, чтобы изменить его. Это тот же адрес 1, что на шаге сохранённых данных анкеты."
                        : "Set Address 1 here for every family member. Empty cells show +. Click a filled Address 1 to change it. The value is the same Address 1 shown on Person Intake, Saved data.";
        }

        return turkish
            ? "Her çalışan için Adres 1'i burada girin. Boş hücrede + görünür. Dolu Adres 1'e tıklayarak değiştirin. Değer, Kişi Girişi Kayıtlı veriler Adres 1 ile aynıdır."
            : turkmen
                ? "Her işgär üçin Salgy 1-i şu ýerde giriziň. Boş öýjükde + görünýär. Doly Salgy 1-e basyp üýtgediň. Gymmat, Şahsy giriş Ýatda saklanan maglumatlar Salgy 1 bilen deňdir."
                : russian
                    ? "Укажите адрес 1 для каждого сотрудника здесь. В пустой ячейке показан +. Нажмите заполненный адрес 1, чтобы изменить его. Это тот же адрес 1, что на шаге сохранённых данных анкеты."
                    : "Set Address 1 here for every employee. Empty cells show +. Click a filled Address 1 to change it. The value is the same Address 1 shown on Person Intake, Saved data.";
    }
}