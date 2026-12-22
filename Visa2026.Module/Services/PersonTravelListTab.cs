using System.Globalization;
using DevExpress.Data.Filtering;

namespace Visa2026.Module.Services;

/// <summary>
/// Filter tabs on Employee travel and Family member travel:
/// All, Currently abroad, In country, and Search.
/// </summary>
public static class PersonTravelListTab
{
    public const string CriteriaKey = "PersonTravelListTab";

    public const string All = "all";
    public const string Abroad = "abroad";
    public const string InCountry = "incountry";
    public const string Search = "search";

    public readonly record struct TabInfo(string Key, string Label, string BackgroundHex, int Count);

    public static bool IsSearch(string? key) =>
        string.Equals(key?.Trim(), Search, StringComparison.OrdinalIgnoreCase);

    public static string Normalize(string? key)
    {
        if (IsSearch(key))
            return Search;
        if (string.Equals(key?.Trim(), Abroad, StringComparison.OrdinalIgnoreCase))
            return Abroad;
        if (string.Equals(key?.Trim(), InCountry, StringComparison.OrdinalIgnoreCase))
            return InCountry;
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
        if (normalized == Abroad)
            return turkish ? "Yurt dışında" : turkmen ? "Daşary ýurtda" : russian ? "За границей" : "Currently abroad";
        if (normalized == InCountry)
            return turkish ? "Ülkede" : turkmen ? "Ýurtda" : russian ? "В стране" : "In country";
        return turkish ? "Tümü" : turkmen ? "Hemmesi" : russian ? "Все" : "All";
    }

    public static string BackgroundHex(string key) =>
        Normalize(key) switch
        {
            Abroad => "#fdba74",
            InCountry => "#86efac",
            _ => "#94a3b8",
        };

    public static CriteriaOperator? CriteriaFor(string? key) =>
        Normalize(key) switch
        {
            Abroad => CriteriaOperator.Parse("[LastTravelMovement] = 1"),
            InCountry => CriteriaOperator.Parse("[LastTravelMovement] Is Null Or [LastTravelMovement] = 0"),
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
                ? "Her aile üyesi için ülkeden çıkış ve giriş kaydedin. Satırı açınca seyahat geçmişi görünür; bir kaydı düzenleyebilir veya silebilirsiniz. Son seyahat, Kişi Girişi Kayıtlı verilerde salt okunur gösterilir."
                : turkmen
                    ? "Her maşgala agzasy üçin ýurtdan çykyş we giriş ýazyň. Setiri açanyňyzda syýahat taryhy görünýär; ýazgyny üýtgedip ýa-da pozup bilersiňiz. Soňky syýahat Şahsy giriş Saklanan maglumatlarda diňe okamak üçin görkezilýär."
                    : russian
                        ? "Запишите выезд и въезд для каждого родственника. Раскройте строку, чтобы увидеть историю поездок, изменить или удалить запись. Последняя поездка показана только для чтения в сохранённых данных анкеты."
                        : "Record country leave and arrival for every family member. Expand a row to see travel history and edit or delete a record. Last travel is shown read-only on Person Intake, Saved data.";
        }

        return turkish
            ? "Her çalışan için ülkeden çıkış ve giriş kaydedin. Satırı açınca seyahat geçmişi görünür; bir kaydı düzenleyebilir veya silebilirsiniz. Son seyahat, Kişi Girişi Kayıtlı verilerde salt okunur gösterilir."
            : turkmen
                ? "Her işgär üçin ýurtdan çykyş we giriş ýazyň. Setiri açanyňyzda syýahat taryhy görünýär; ýazgyny üýtgedip ýa-da pozup bilersiňiz. Soňky syýahat Şahsy giriş Saklanan maglumatlarda diňe okamak üçin görkezilýär."
                : russian
                    ? "Запишите выезд и въезд для каждого сотрудника. Раскройте строку, чтобы увидеть историю поездок, изменить или удалить запись. Последняя поездка показана только для чтения в сохранённых данных анкеты."
                    : "Record country leave and arrival for every employee. Expand a row to see travel history and edit or delete a record. Last travel is shown read-only on Person Intake, Saved data.";
    }
}