namespace Visa2026.Module.Services;

/// <summary>
/// Active-visa population for Employee addresses and Family member addresses.
/// Matches Report Dashboard aktiv personeller / aktiv aile üyeleri:
/// a current visa that is not expired, not closed by an issued cancellation,
/// and not closed by an issued check-out. Archived people are omitted, same as the dashboard query.
/// </summary>
public static class PersonAddressListActiveVisa
{
    public const string VisaCriteria =
        "[StartDate] > #1900-01-01# And [ExpirationDate] Is Not Null And [ExpirationDate] >= LocalDateTimeToday()"
        + " And Not [ApplicationProfileInstances][[ApplicationProfile.ActionFamily] = ##Enum#Visa2026.Module.BusinessObjects.ApplicationProfileActionFamily,Cancellation# And [LatestPrimaryStateCode] = 'PROCESS_ISSUED']"
        + " And Not [ApplicationProfileInstances][[ApplicationProfile.ActionFamily] = ##Enum#Visa2026.Module.BusinessObjects.ApplicationProfileActionFamily,Registration# And [ApplicationProfile.RegistrationKind] = ##Enum#Visa2026.Module.BusinessObjects.ApplicationProfileRegistrationKind,CheckOut# And [LatestPrimaryStateCode] = 'PROCESS_ISSUED']";

    public const string PersonCriteria =
        "[Passports][[Visas][" + VisaCriteria + "]] And [IsArchived] = False";

    public static string ForRole(string roleCriteria) =>
        "(" + roleCriteria + ") And (" + PersonCriteria + ")";
}
