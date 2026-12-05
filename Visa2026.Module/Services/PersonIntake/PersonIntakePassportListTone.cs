using System;
using System.Collections.Generic;
using System.Linq;

namespace Visa2026.Module.Services.PersonIntake;

/// <summary>
/// Row background on the Person Intake passport list.
/// Ýatyryldy wins. A passport that is not the newest by issue date is archived,
/// unless it is cancelled. Date colors apply only to the current passport.
/// </summary>
public enum PersonIntakePassportListTone
{
    None = 0,
    Cancelled,
    Expired,
    Expiring,
    Archived
}

public static class PersonIntakePassportListToneResolver
{
    public static PersonIntakePassportListTone Resolve(
        PersonIntakePassportDraft draft,
        IEnumerable<PersonIntakePassportDraft> drafts,
        int expiringSoonDays,
        DateTime? today = null)
    {
        if (draft == null)
            return PersonIntakePassportListTone.None;

        if (draft.IsCancelled)
            return PersonIntakePassportListTone.Cancelled;

        var todayDate = (today ?? DateTime.Today).Date;
        var current = (drafts ?? Array.Empty<PersonIntakePassportDraft>())
            .Where(item => item != null && item.IssueDate.HasValue)
            .OrderByDescending(item => item.IssueDate!.Value.Date)
            .ThenByDescending(item => item.ExistingId ?? Guid.Empty)
            .ThenByDescending(item => item.CardId)
            .FirstOrDefault();

        if (current == null || !ReferenceEquals(current, draft))
            return current == null
                ? PersonIntakePassportListTone.None
                : PersonIntakePassportListTone.Archived;

        if (!draft.ExpirationDate.HasValue)
            return PersonIntakePassportListTone.None;

        var days = (draft.ExpirationDate.Value.Date - todayDate).Days;
        if (days < 0)
            return PersonIntakePassportListTone.Expired;
        if (days <= expiringSoonDays)
            return PersonIntakePassportListTone.Expiring;
        return PersonIntakePassportListTone.None;
    }

    public static string CssClass(PersonIntakePassportListTone tone) => tone switch
    {
        PersonIntakePassportListTone.Cancelled => "pi-lv__row--cancelled",
        PersonIntakePassportListTone.Expired => "pi-lv__row--expired",
        PersonIntakePassportListTone.Expiring => "pi-lv__row--expiring",
        PersonIntakePassportListTone.Archived => "pi-lv__row--archived",
        _ => null
    };

    /// <summary>Key under <c>PersonIntake.</c> for the list-column words.</summary>
    public static string TextKey(PersonIntakePassportListTone tone) => tone switch
    {
        PersonIntakePassportListTone.Cancelled => "Passport.State.Cancelled",
        PersonIntakePassportListTone.Expired => "Passport.State.Expired",
        PersonIntakePassportListTone.Expiring => "Passport.State.Expiring",
        PersonIntakePassportListTone.Archived => "Passport.State.Previous",
        _ => "Passport.State.Current"
    };
}
