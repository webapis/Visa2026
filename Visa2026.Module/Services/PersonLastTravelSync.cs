using System.Globalization;
using Visa2026.Module.BusinessObjects;

namespace Visa2026.Module.Services;

/// <summary>
/// Copies the latest country leave or arrival onto Person so Person Intake Saved data
/// and the Travel lists can show last travel without opening every history row.
/// </summary>
public static class PersonLastTravelSync
{
    public static bool IsExternal(TravelHistory? row) =>
        row != null
        && row.TravelType == TravelType.External
        && row.MovementType is MovementType.Entry or MovementType.Exit;

    public static TravelHistory? LatestExternal(Person? person, TravelHistory? pending = null, TravelHistory? excluding = null)
    {
        if (person == null)
            return null;

        var rows = new List<TravelHistory>();
        if (person.TravelHistories != null)
        {
            foreach (var row in person.TravelHistories)
            {
                if (excluding != null && (ReferenceEquals(row, excluding) || row.ID == excluding.ID))
                    continue;
                if (IsExternal(row))
                    rows.Add(row);
            }
        }

        if (IsExternal(pending) && pending != null
            && (excluding == null || pending.ID != excluding.ID)
            && rows.All(row => row.ID != pending.ID))
            rows.Add(pending);

        return rows
            .OrderByDescending(row => row.TravelDate)
            .ThenByDescending(row => row.ID)
            .FirstOrDefault();
    }

    public static void Apply(Person? person, TravelHistory? pending = null, TravelHistory? excluding = null)
    {
        if (person == null)
            return;

        var last = LatestExternal(person, pending, excluding);
        if (last == null)
        {
            person.LastTravelDate = null;
            person.LastTravelMovement = null;
            person.LastTravelCustomsText = null;
            person.LastTravelReason = null;
            return;
        }

        person.LastTravelDate = last.TravelDate;
        person.LastTravelMovement = last.MovementType;
        person.LastTravelCustomsText = LookupName(last.CheckPoint);
        var reason = last.Notes?.Trim();
        person.LastTravelReason = string.IsNullOrEmpty(reason) ? null : reason;
    }

    public static string LookupName(LookupBase? lookup)
    {
        if (lookup == null)
            return string.Empty;
        if (!string.IsNullOrWhiteSpace(lookup.LocalizedDisplayName))
            return lookup.LocalizedDisplayName.Trim();
        if (!string.IsNullOrWhiteSpace(lookup.NameTm))
            return lookup.NameTm.Trim();
#pragma warning disable CS0618
        return lookup.Name?.Trim() ?? string.Empty;
#pragma warning restore CS0618
    }

    public static string MovementLabel(MovementType? movement)
    {
        var name = CultureInfo.CurrentUICulture.Name ?? string.Empty;
        var turkish = name.StartsWith("tr", StringComparison.OrdinalIgnoreCase);
        var turkmen = name.StartsWith("tk", StringComparison.OrdinalIgnoreCase);
        var russian = name.StartsWith("ru", StringComparison.OrdinalIgnoreCase);
        if (movement == MovementType.Exit)
            return turkish ? "Çıkış" : turkmen ? "Çykyş" : russian ? "Выезд" : "Leave";
        if (movement == MovementType.Entry)
            return turkish ? "Giriş" : turkmen ? "Giriş" : russian ? "Въезд" : "Entry";
        return string.Empty;
    }
}