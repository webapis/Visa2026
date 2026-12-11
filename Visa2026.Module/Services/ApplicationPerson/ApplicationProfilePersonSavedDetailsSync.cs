using Visa2026.Module.BusinessObjects;

namespace Visa2026.Module.Services.ApplicationPersonRoster;

/// <summary>
/// Reusable person details saved from Linked Records and shown read-only on the Person Intake
/// "Saved data" step: <see cref="Person.Address1Text"/>, <see cref="Person.WorkPermitLocationText"/>
/// and <see cref="Person.BorderZoneLocationText"/>. Profiles opt in with
/// <see cref="ApplicationProfile.SyncPersonSavedDetails"/>.
/// The dialog autofills from the person when the case has no value of its own; saving the dialog
/// copies a non-empty value back onto the person. Clearing the dialog never clears the person.
/// </summary>
public static class ApplicationProfilePersonSavedDetailsSync
{
    public const int LocationMaxLength = 500;

    /// <summary>Switch is on for this profile (locations need nothing else).</summary>
    public static bool IsEnabled(ApplicationProfile? profile) =>
        profile != null && profile.SyncPersonSavedDetails;

    public static bool IsEnabled(ApplicationProfileInstance? application) =>
        IsEnabled(application?.ApplicationProfile);

    /// <summary>Address 1 also needs an Address 1 slot (Address 1 on, or the legacy person-address flag).</summary>
    public static bool IsAddress1Enabled(ApplicationProfile? profile) =>
        IsEnabled(profile) && ApplicationProfilePersonAddressMaxCount.EffectiveRequireAddress1(profile);

    public static bool IsAddress1Enabled(ApplicationProfileInstance? application) =>
        IsAddress1Enabled(application?.ApplicationProfile);

    /// <summary>One-line, trimmed, capped at <see cref="CaseAddressAutocomplete.MaxLength"/>; empty when blank.</summary>
    public static string Normalize(string? text) => CaseAddressAutocomplete.NormalizeDisplay(text);

    /// <summary>Comma-separated chips, trimmed and capped; empty when blank or the dash placeholder.</summary>
    public static string NormalizeLocation(string? locations)
    {
        var text = locations?.Trim();
        if (string.IsNullOrEmpty(text) || text == "—")
            return string.Empty;
        return text.Length > LocationMaxLength ? text[..LocationMaxLength] : text;
    }

    /// <summary>The person's saved Address 1 for autofill, or null when sync is off or nothing is saved.</summary>
    public static string? ResolveAddress1(ApplicationProfileInstance? application, Person? person)
    {
        if (person == null || !IsAddress1Enabled(application))
            return null;
        var text = Normalize(person.Address1Text);
        return text.Length == 0 ? null : text;
    }

    /// <summary>
    /// Copies a non-empty dialog Address 1 onto the person. Returns true when the person changed.
    /// No-op when sync is off or the dialog value is blank (clearing keeps the saved person address).
    /// </summary>
    public static bool ApplyAddress1(ApplicationProfileInstance? application, Person? person, string? address1)
    {
        if (person == null || !IsAddress1Enabled(application))
            return false;
        var text = Normalize(address1);
        if (text.Length == 0)
            return false;
        if (string.Equals(person.Address1Text, text, System.StringComparison.Ordinal))
            return false;
        person.Address1Text = text;
        return true;
    }

    /// <summary>The person's saved requested location for autofill, or null when sync is off or nothing is saved.</summary>
    public static string? ResolveLocation(
        ApplicationProfileInstance? application,
        Person? person,
        ApplicationProfileInstancePersonRequestedLocationKind kind)
    {
        if (person == null || !IsEnabled(application))
            return null;
        var text = NormalizeLocation(kind == ApplicationProfileInstancePersonRequestedLocationKind.WorkPermit
            ? person.WorkPermitLocationText
            : person.BorderZoneLocationText);
        return text.Length == 0 ? null : text;
    }

    /// <summary>
    /// Copies the non-empty dialog locations onto the person. Returns true when the person changed.
    /// No-op when sync is off or the value is blank (clearing keeps the saved person value).
    /// </summary>
    public static bool ApplyLocation(
        ApplicationProfileInstance? application,
        Person? person,
        ApplicationProfileInstancePersonRequestedLocationKind kind,
        string? locations)
    {
        if (person == null || !IsEnabled(application))
            return false;
        var text = NormalizeLocation(locations);
        if (text.Length == 0)
            return false;
        if (kind == ApplicationProfileInstancePersonRequestedLocationKind.WorkPermit)
        {
            if (string.Equals(person.WorkPermitLocationText, text, System.StringComparison.Ordinal))
                return false;
            person.WorkPermitLocationText = text;
            return true;
        }

        if (string.Equals(person.BorderZoneLocationText, text, System.StringComparison.Ordinal))
            return false;
        person.BorderZoneLocationText = text;
        return true;
    }
}
