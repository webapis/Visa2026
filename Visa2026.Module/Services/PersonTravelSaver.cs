using DevExpress.ExpressApp;
using Visa2026.Module.BusinessObjects;

namespace Visa2026.Module.Services;

/// <summary>
/// Adds or updates one country leave or arrival on <see cref="Person.TravelHistories"/>
/// and refreshes the last-travel snapshot on Person Intake Saved data.
/// </summary>
public static class PersonTravelSaver
{
    public const int ReasonMaxLength = 500;

    public static string? Validate(DateTime travelDate, MovementType? movement, CheckPoint? checkPoint, string? reason)
    {
        if (travelDate.Year <= 1900)
            return PersonBulkListUi.EnterTravelDate();
        if (movement is not (MovementType.Entry or MovementType.Exit))
            return PersonBulkListUi.ChooseEntryOrLeave();
        if (checkPoint == null)
            return PersonBulkListUi.ChooseCustoms();
        if ((reason ?? string.Empty).Trim().Length > ReasonMaxLength)
            return PersonBulkListUi.ReasonTooLong();
        return null;
    }

    public static TravelHistory Add(
        IObjectSpace objectSpace,
        Person person,
        DateTime travelDate,
        MovementType movement,
        CheckPoint checkPoint,
        string? reason)
    {
        var error = Validate(travelDate, movement, checkPoint, reason);
        if (error != null)
            throw new InvalidOperationException(error);

        TravelHistory row = movement == MovementType.Exit
            ? objectSpace.CreateObject<ExternalDeparture>()
            : objectSpace.CreateObject<ExternalArrival>();
        row.Person = person;
        row.TravelDate = travelDate.Date;
        row.TravelType = TravelType.External;
        row.MovementType = movement;
        row.CheckPoint = checkPoint;
        row.Country ??= objectSpace.GetObjectsQuery<Country>().FirstOrDefault(country => country.IsDefault);
        var notes = reason?.Trim();
        row.Notes = string.IsNullOrEmpty(notes) ? null : notes;
        if (person.TravelHistories != null && !person.TravelHistories.Contains(row))
            person.TravelHistories.Add(row);
        PersonLastTravelSync.Apply(person, row);
        return row;
    }

    public static TravelHistory Update(
        IObjectSpace objectSpace,
        TravelHistory row,
        DateTime travelDate,
        MovementType movement,
        CheckPoint checkPoint,
        string? reason)
    {
        if (row == null)
            throw new InvalidOperationException("This travel record is no longer on the list.");

        var error = Validate(travelDate, movement, checkPoint, reason);
        if (error != null)
            throw new InvalidOperationException(error);

        var person = row.Person;
        if (MatchesMovement(row, movement))
        {
            ApplyFields(row, travelDate, movement, checkPoint, reason);
            PersonLastTravelSync.Apply(person, row);
            return row;
        }

        var created = Add(objectSpace, person, travelDate, movement, checkPoint, reason);
        created.Country = row.Country ?? created.Country;
        CopyApplicationLinks(row, created);
        objectSpace.Delete(row);
        PersonLastTravelSync.Apply(person, created, excluding: row);
        return created;
    }

    internal static void ApplyFields(
        TravelHistory row,
        DateTime travelDate,
        MovementType movement,
        CheckPoint checkPoint,
        string? reason)
    {
        row.TravelDate = travelDate.Date;
        row.TravelType = TravelType.External;
        row.MovementType = movement;
        row.CheckPoint = checkPoint;
        var notes = reason?.Trim();
        row.Notes = string.IsNullOrEmpty(notes) ? null : notes;
    }

    private static bool MatchesMovement(TravelHistory row, MovementType movement) =>
        movement == MovementType.Exit
            ? row is ExternalDeparture
            : row is ExternalArrival;

    private static void CopyApplicationLinks(TravelHistory from, TravelHistory to)
    {
        if (from.ApplicationProfileInstances == null || to.ApplicationProfileInstances == null)
            return;

        foreach (var application in from.ApplicationProfileInstances.ToList())
        {
            if (application != null && !to.ApplicationProfileInstances.Contains(application))
                to.ApplicationProfileInstances.Add(application);
        }
    }
}