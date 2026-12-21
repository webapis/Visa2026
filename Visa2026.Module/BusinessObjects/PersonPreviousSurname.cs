using Visa2026.Module.Localization;

namespace Visa2026.Module.BusinessObjects;

/// <summary>
/// Surname at birth (application form field 2) is collected for a woman who is married or divorced.
/// Lookup keys in the database may be lowercase; match the resolved key, not the raw stored casing.
/// </summary>
public static class PersonPreviousSurname
{
    public static bool IsShown(Person? person)
    {
        if (person == null)
            return false;

        return IsWoman(person.Gender) && IsMarriedOrDivorced(person.MaritalStatus);
    }

    public static bool IsWoman(Gender? gender) =>
        KeyEquals(gender, "Female");

    public static bool IsMarriedOrDivorced(MaritalStatus? status) =>
        KeyEquals(status, "Married") || KeyEquals(status, "Divorced");

    private static bool KeyEquals(LookupBase? lookup, string expected)
    {
        if (lookup == null)
            return false;

        if (string.Equals(LookupLocalization.GetEffectiveKey(lookup), expected, System.StringComparison.OrdinalIgnoreCase))
            return true;

        return string.Equals(lookup.LocalizationKey, expected, System.StringComparison.OrdinalIgnoreCase)
            || string.Equals(lookup.Code, expected, System.StringComparison.OrdinalIgnoreCase);
    }
}