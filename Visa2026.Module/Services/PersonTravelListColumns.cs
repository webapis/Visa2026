using Visa2026.Module.BusinessObjects;

namespace Visa2026.Module.Services;

/// <summary>Display text for Employee travel / Family member travel last-travel columns.</summary>
public static class PersonTravelListColumns
{
    public static string LastDate(Person? person)
    {
        if (person?.LastTravelDate is not { } value || value.Year <= 1900)
            return string.Empty;
        return value.ToString("dd.MM.yyyy");
    }

    public static string Movement(Person? person) =>
        PersonLastTravelSync.MovementLabel(person?.LastTravelMovement);

    public static string Customs(Person? person) =>
        person?.LastTravelCustomsText?.Trim() ?? string.Empty;

    public static string Reason(Person? person) =>
        person?.LastTravelReason?.Trim() ?? string.Empty;

    /// <summary>Address and travel lists: date, entry or leave, customs, and reason on one line.</summary>
    public static string Summary(Person? person)
    {
        var parts = new List<string>(4);
        Add(parts, LastDate(person));
        Add(parts, Movement(person));
        Add(parts, Customs(person));
        Add(parts, Reason(person));
        return string.Join(", ", parts);
    }

    private static void Add(List<string> parts, string? value)
    {
        if (!string.IsNullOrWhiteSpace(value))
            parts.Add(value.Trim());
    }
}

/// <summary>One External Arrival or Departure row shown under a travel-list person.</summary>
public readonly record struct PersonTravelHistoryLine(
    Guid Id,
    DateTime TravelDate,
    MovementType MovementType,
    string Movement,
    string Customs,
    string Reason);