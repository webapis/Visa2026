using DevExpress.ExpressApp;
using Visa2026.Module.BusinessObjects;

namespace Visa2026.Module.Services;

/// <summary>External country leave and arrival rows for the travel-list detail tree.</summary>
public static class PersonTravelHistoryQuery
{
    public static IReadOnlyList<PersonTravelHistoryLine> Load(IObjectSpace? objectSpace, Guid personId)
    {
        if (objectSpace == null || personId == Guid.Empty)
            return Array.Empty<PersonTravelHistoryLine>();

        return objectSpace.GetObjectsQuery<TravelHistory>()
            .Where(row => row.Person != null && row.Person.ID == personId)
            .Where(row => row.TravelType == TravelType.External)
            .OrderByDescending(row => row.TravelDate)
            .ThenByDescending(row => row.ID)
            .AsEnumerable()
            .Select(row => new PersonTravelHistoryLine(
                row.ID,
                row.TravelDate,
                row.MovementType is MovementType.Entry or MovementType.Exit
                    ? row.MovementType.Value
                    : MovementType.Exit,
                PersonLastTravelSync.MovementLabel(row.MovementType),
                PersonLastTravelSync.LookupName(row.CheckPoint),
                row.Notes?.Trim() ?? string.Empty))
            .ToList();
    }
}