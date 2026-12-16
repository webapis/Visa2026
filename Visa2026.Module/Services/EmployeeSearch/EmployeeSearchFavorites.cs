using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using DevExpress.ExpressApp;
using Visa2026.Module.BusinessObjects;

namespace Visa2026.Module.Services.EmployeeSearch;

/// <summary>
/// Shared favorite criteria for Find employees. The JSON array is the drag order.
/// </summary>
public static class EmployeeSearchFavorites
{
    private static readonly HashSet<string> Known = new(StringComparer.Ordinal)
    {
        "first", "last", "middle", "full", "personal", "email", "gender", "marital", "archive",
        "birth", "birthYear", "age", "ageAsOf", "birthCountry", "birthPlace",
        "nationality", "differs", "otherPassport", "foreignCountry", "foreignAddress",
        "family", "relationship", "familyCount", "familyVisa", "familyText", "familyEmpty",
        "photo", "incomplete", "gaps",
        "department", "position", "actual", "period", "positionYear", "hire", "years",
        "changedDepartment", "changedPosition", "severalPositions", "previous",
        "contract", "contractYear", "contractActive", "contractText", "severalContracts", "subcontractor",
        "salary", "salaryYear", "salaryChanged",
        "specialty", "eduCountry", "level", "institution", "grad", "hasEducation", "outside", "differsSpecialty", "diploma",
        "visaYear", "visaDates", "visaOn", "valid", "expiring", "visaExpired", "neverVisa", "firstVisa", "lastVisa",
        "covered", "allowedGap", "hadGap", "visaNumber", "visaType", "visaCategory", "visaPlace", "extended",
        "extensionRequired", "registration", "visaBorder", "stay",
        "passport", "passportCurrent", "passportType", "passportCountry", "passportIssued", "passportExpires",
        "passportExpired", "passportExpiring", "passportCancelled", "severalPassports",
        "invitationMode", "invitation", "invitationYear", "invitationCategory", "invitationPeriod", "invitationOn",
        "invitationExpired", "invitationCancelled",
        "permitMode", "permit", "asNumber", "permitYear", "permitLocation", "permitPosition", "permitExtended",
        "residence", "region", "city", "lodging", "hotel", "hospital", "otherSite", "address", "addressExpired",
        "borderMode", "borderYear", "borderNumber", "borderPlace", "rejected",
        "medical", "medicalNumber", "medicalYear", "medicalOn", "medicalExpired",
    };

    public static List<string> Resolve(IObjectSpace objectSpace)
    {
        var settings = EmployeeSearchFavoriteSettings.TryGetInstance(objectSpace);
        return Parse(settings?.FavoritesJson)
            .Where(key => Known.Contains(key))
            .Distinct(StringComparer.Ordinal)
            .ToList();
    }

    public static void Save(IObjectSpace objectSpace, IReadOnlyList<string> keys)
    {
        var settings = EmployeeSearchFavoriteSettings.GetOrCreateInstance(objectSpace);
        settings.FavoritesJson = JsonSerializer.Serialize(
            keys.Where(key => Known.Contains(key)).Distinct(StringComparer.Ordinal).ToList());
        objectSpace.CommitChanges();
    }

    private static List<string> Parse(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return [];

        try
        {
            return JsonSerializer.Deserialize<List<string>>(json) ?? [];
        }
        catch (JsonException)
        {
            return [];
        }
    }
}
