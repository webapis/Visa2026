using Visa2026.Module.BusinessObjects;

namespace Visa2026.Module.Services;

/// <summary>
/// Writes Person Intake Saved data Address 1 from the Employee / Family member addresses lists.
/// Empty text clears the saved person value. Does not change Address 1 on open applications.
/// </summary>
public static class PersonAddress1Saver
{
    public static string Normalize(string? text) =>
        CaseAddressAutocomplete.NormalizeDisplay(text);

    /// <summary>Sets or clears <see cref="Person.Address1Text"/>. Returns true when the person changed.</summary>
    public static bool Apply(Person? person, string? address1)
    {
        if (person == null)
            return false;

        var text = Normalize(address1);
        var next = text.Length == 0 ? null : text;
        var current = Normalize(person.Address1Text);
        var currentStored = current.Length == 0 ? null : current;
        if (string.Equals(currentStored, next, StringComparison.Ordinal))
            return false;

        person.Address1Text = next;
        return true;
    }
}