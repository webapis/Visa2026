using Visa2026.Module.BusinessObjects;

namespace Visa2026.Module.Services.ApplicationPersonRoster;

/// <summary>
/// Family-member Wezipesi: sponsor current position + sponsor name + relationship.
/// Dependents do not own <see cref="EmployeePositionHistory"/>.
/// Example: <c>Taslamanyň müdiri Dursun Selci-ň gyzy</c>.
/// </summary>
public static class FamilyMemberSponsorPositionCaption
{
    public static bool UsesSponsorPosition(Person? person) =>
        person != null && !person.IsEmployee;

    /// <summary>
    /// Touch lazy navigations so Linked Records / People &amp; links can read sponsor position.
    /// </summary>
    public static void TouchSponsorGraph(Person? person)
    {
        if (person == null || !UsesSponsorPosition(person))
            return;

        _ = person.Relationship?.NameTm;
        var emp = person.SponsoringEmployee;
        if (emp == null)
            return;

        _ = emp.FullName;
        var history = emp.PositionHistory;
        if (history == null)
            return;

        foreach (var row in history)
            _ = PositionTitle(row?.Position);
    }

    public static string FormatTm(Person? person)
    {
        if (person == null)
            return string.Empty;

        if (!UsesSponsorPosition(person))
            return PositionTitle(PersonCurrentItems.GetCurrentPositionHistory(person)?.Position);

        TouchSponsorGraph(person);
        var emp = person.SponsoringEmployee;
        if (emp == null)
            return string.Empty;

        var pos = PositionTitle(PersonCurrentItems.GetCurrentPositionHistory(emp)?.Position);
        var name = emp.FullName?.Trim() ?? string.Empty;
        var rel = person.Relationship?.NameTm?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(name) && string.IsNullOrWhiteSpace(rel))
            return pos;

        var sponsor = string.IsNullOrWhiteSpace(rel)
            ? name
            : string.IsNullOrWhiteSpace(name)
                ? rel
                : $"{name}-\u0148 {rel}";
        return string.IsNullOrWhiteSpace(pos) ? sponsor : $"{pos} {sponsor}".Trim();
    }

    public static bool IsComplete(Person? person)
    {
        if (person == null || !UsesSponsorPosition(person))
            return true;

        TouchSponsorGraph(person);
        var emp = person.SponsoringEmployee;
        if (emp == null)
            return false;

        return !string.IsNullOrWhiteSpace(emp.FullName)
            && !string.IsNullOrWhiteSpace(person.Relationship?.NameTm);
    }

    private static string PositionTitle(Position? position)
    {
        if (position == null)
            return string.Empty;
        if (!string.IsNullOrWhiteSpace(position.NameTm))
            return position.NameTm.Trim();
#pragma warning disable CS0618
        return position.Name?.Trim() ?? string.Empty;
#pragma warning restore CS0618
    }
}