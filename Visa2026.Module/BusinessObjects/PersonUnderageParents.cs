namespace Visa2026.Module.BusinessObjects;

/// <summary>
/// One parent-information line for a family member under 18.
/// Printed on the standard application form under item 18 and on item 49.
/// </summary>
public static class PersonUnderageParents
{
    public static bool IsShown(Person? person) =>
        person != null
        && person.PersonRole == PersonRecordRole.FamilyMember
        && person.DateOfBirth != default
        && person.Age < 18;

    public static string? FormatLine(Person? person)
    {
        var text = person?.UnderageParentInformation?.Trim();
        return string.IsNullOrWhiteSpace(text) ? null : text;
    }

    public static string? FormatDetail(string? parents, string? stayAddress)
    {
        var left = parents?.Trim();
        var right = stayAddress?.Trim();
        if (string.IsNullOrWhiteSpace(left))
            return string.IsNullOrWhiteSpace(right) ? null : right;
        if (string.IsNullOrWhiteSpace(right))
            return left;
        if (left.EndsWith(",", StringComparison.Ordinal))
            return left + " " + right;
        return left + ", " + right;
    }
}