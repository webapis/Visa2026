using System;
using System.Collections.Generic;
using System.Linq;
using Visa2026.Module.Localization;
using Visa2026.Module.Services;

namespace Visa2026.Module.Services.ApplicationItemLinkedDocuments;

/// <summary>
/// Groups linked-record document copies by family (Passport, Visa, …)
/// for the workspace By type catalog. Preview key is <c>Family:{family}</c>.
/// </summary>
public static class ApplicationItemDocumentCopiesTypeCatalog
{
    public const string FamilyPreviewPrefix = "Family:";

    public const string ApplicationFormFamily = "ApplicationForm";
    public const string ApplicationFormSlotKey = "ApplicationForm";
    public const string ApplicationFormWorkPermitFamily = "ApplicationFormWorkPermit";
    public const string ApplicationFormWorkPermitSlotKey = "ApplicationFormWorkPermit";
    public const string PhotosFamily = "Photos";
    public const string PhotosSlotKey = "Photos";

    private static readonly string[] FamilyOrder =
    [
        "Passport",
        "Education",
        "AddressOfResidence",
        "Visa",
        "Invitation",
        "WorkPermit",
        "MedicalRecord",
        "Rejection",
        "BorderZone",
        "EmploymentCertificate",
        "FamilyRelationship",
        ApplicationFormFamily,
    ];

    public static string? FamilyKey(string? slotKey)
    {
        if (string.IsNullOrWhiteSpace(slotKey))
            return null;

        if (FamilyOrder.Contains(slotKey, StringComparer.Ordinal))
            return slotKey;

        if (string.Equals(slotKey, ApplicationFormSlotKey, StringComparison.Ordinal))
            return ApplicationFormFamily;

        if (string.Equals(slotKey, ApplicationFormWorkPermitSlotKey, StringComparison.Ordinal))
            return ApplicationFormWorkPermitFamily;

        if (string.Equals(slotKey, PhotosSlotKey, StringComparison.Ordinal))
            return PhotosFamily;

        if (slotKey.StartsWith("AddressOfResidence.", StringComparison.Ordinal))
            return "AddressOfResidence";

        var dot = slotKey.IndexOf('.');
        if (dot <= 0)
            return null;

        var family = slotKey[..dot];
        return FamilyOrder.Contains(family, StringComparer.Ordinal) ? family : null;
    }

    public static string FamilyTitle(string familyKey, string? cultureName = null) => familyKey switch
    {
        "Passport" => VisaUiMessages.Get("ApplicationItemDocumentCopies.Family.Passport", cultureName),
        "Education" => VisaUiMessages.Get("ApplicationItemDocumentCopies.Family.Education", cultureName),
        "AddressOfResidence" => VisaUiMessages.Get("ApplicationItemDocumentCopies.Family.Address", cultureName),
        "Visa" => VisaUiMessages.Get("ApplicationItemDocumentCopies.Family.Visa", cultureName),
        "Invitation" => VisaUiMessages.Get("ApplicationItemDocumentCopies.Family.Invitation", cultureName),
        "WorkPermit" => VisaUiMessages.Get("ApplicationItemDocumentCopies.Family.WorkPermit", cultureName),
        "MedicalRecord" => VisaUiMessages.Get("ApplicationItemDocumentCopies.Family.Medical", cultureName),
        "Rejection" => VisaUiMessages.Get("ApplicationItemDocumentCopies.Family.Rejection", cultureName),
        "BorderZone" => VisaUiMessages.Get("ApplicationItemDocumentCopies.Family.BorderZone", cultureName),
        "EmploymentCertificate" => VisaUiMessages.Get("ApplicationItemDocumentCopies.Family.EmploymentCertificate", cultureName),
        "FamilyRelationship" => VisaUiMessages.Get("ApplicationItemDocumentCopies.Family.FamilyRelationship", cultureName),
        ApplicationFormFamily => VisaUiMessages.Get("ApplicationItemDocumentCopies.Family.ApplicationForm", cultureName),
        ApplicationFormWorkPermitFamily => VisaUiMessages.Get("ApplicationItemDocumentCopies.Slot.ApplicationForm.WorkPermit", cultureName),
        PhotosFamily => VisaUiMessages.Get("ApplicationItemDocumentCopies.Family.Photos", cultureName),
        _ => familyKey,
    };

    public static string NavIconKey(string familyKey) => familyKey switch
    {
        "Passport" => "Passports",
        "Education" => "Education",
        "AddressOfResidence" => "Addresses",
        "WorkPermit" => "WorkPermits",
        "Invitation" => "Invitations",
        "Rejection" => "Rejections",
        "MedicalRecord" => "MedicalRecords",
        "EmploymentCertificate" => "EmploymentCertificate",
        "FamilyRelationship" => "FamilyRelationDocuments",
        ApplicationFormFamily => "ApplicationForm",
        ApplicationFormWorkPermitFamily => "ApplicationForm",
        PhotosFamily => "Passports",
        _ => "Documents",
    };

    public static string SectionId(string familyKey) => "type:" + familyKey;

    public static string FamilyPreviewKey(string familyKey) => FamilyPreviewPrefix + familyKey;

    public static bool TryParseFamilyPreviewKey(string? slotKey, out string familyKey)
    {
        familyKey = string.Empty;
        if (string.IsNullOrWhiteSpace(slotKey)
            || !slotKey.StartsWith(FamilyPreviewPrefix, StringComparison.Ordinal))
        {
            return false;
        }

        familyKey = slotKey[FamilyPreviewPrefix.Length..].Trim();
        return familyKey.Length > 0;
    }

    public static bool IsApplicationFormPreview(string? slotKey, string? familyKey = null) =>
        TryGetApplicationFormVariant(slotKey, familyKey, out _);

    public static bool TryGetApplicationFormVariant(
        string? slotKey,
        string? familyKey,
        out ApplicationFormVariant variant)
    {
        if (IsWorkPermitFormKey(familyKey) || IsWorkPermitFormKey(slotKey))
        {
            variant = ApplicationFormVariant.WorkPermit;
            return true;
        }

        if (TryParseFamilyPreviewKey(slotKey, out var parsed) && IsWorkPermitFormKey(parsed))
        {
            variant = ApplicationFormVariant.WorkPermit;
            return true;
        }

        if (IsStandardFormKey(familyKey) || IsStandardFormKey(slotKey))
        {
            variant = ApplicationFormVariant.Standard;
            return true;
        }

        if (TryParseFamilyPreviewKey(slotKey, out parsed) && IsStandardFormKey(parsed))
        {
            variant = ApplicationFormVariant.Standard;
            return true;
        }

        variant = ApplicationFormVariant.Standard;
        return false;
    }

    private static bool IsStandardFormKey(string? key) =>
        string.Equals(key, ApplicationFormFamily, StringComparison.Ordinal)
        || string.Equals(key, ApplicationFormSlotKey, StringComparison.Ordinal);

    private static bool IsWorkPermitFormKey(string? key) =>
        string.Equals(key, ApplicationFormWorkPermitFamily, StringComparison.Ordinal)
        || string.Equals(key, ApplicationFormWorkPermitSlotKey, StringComparison.Ordinal);

    public static string RecordCaption(string familyKey, string? slotLabel, string? sourceCaption)
    {
        if (!string.IsNullOrWhiteSpace(sourceCaption))
            return sourceCaption.Trim();

        var label = slotLabel?.Trim() ?? string.Empty;
        var title = FamilyTitle(familyKey);
        if (label.StartsWith(title, StringComparison.OrdinalIgnoreCase))
        {
            var rest = label[title.Length..].Trim(' ', '-', '—');
            if (rest.Length > 0)
                return rest;
        }

        return label.Length > 0 ? label : title;
    }

    public static IReadOnlyList<ApplicationItemDocumentCopiesTypeSection> Build(
        IReadOnlyList<ApplicationItemLinkedDocumentsLineSnapshot>? lines,
        IReadOnlyCollection<string>? allowedFamilyKeys = null)
    {
        if (lines == null || lines.Count == 0)
            return Array.Empty<ApplicationItemDocumentCopiesTypeSection>();

        HashSet<string>? allowed = null;
        if (allowedFamilyKeys != null)
        {
            allowed = new HashSet<string>(
                allowedFamilyKeys.Where(k => !string.IsNullOrWhiteSpace(k)).Select(k => k.Trim()),
                StringComparer.OrdinalIgnoreCase);
        }

        var rowsByFamily = new Dictionary<string, List<ApplicationItemDocumentCopiesTypeRow>>(StringComparer.Ordinal);
        foreach (var line in lines)
        {
            if (line?.Groups == null || line.ApplicationItemId == Guid.Empty)
                continue;

            var personName = ApplicationItemDocumentCopiesPersonCatalog.DisplayPersonName(line.LineLabel);
            foreach (var group in line.Groups)
            {
                var family = FamilyKey(group.SlotKey);
                if (family == null)
                    continue;
                if (allowed != null && !allowed.Contains(family))
                    continue;

                if (!rowsByFamily.TryGetValue(family, out var rows))
                {
                    rows = [];
                    rowsByFamily[family] = rows;
                }

                var fileCount = group.Files?.Count(f => f.HasContent) ?? 0;
                rows.Add(new ApplicationItemDocumentCopiesTypeRow
                {
                    PersonId = line.ApplicationItemId,
                    PersonName = personName,
                    RecordLabel = RecordCaption(family, group.SlotLabel, group.SourceCaption),
                    SlotKey = group.SlotKey,
                    FileCount = fileCount,
                    IsReady = fileCount > 0,
                });
            }
        }

        IEnumerable<string> familyOrder = FamilyOrder
            .Where(family => !string.Equals(family, ApplicationFormFamily, StringComparison.Ordinal)
                && !string.Equals(family, ApplicationFormWorkPermitFamily, StringComparison.Ordinal));
        familyOrder = allowed != null
            ? familyOrder.Where(family => allowed.Contains(family) && rowsByFamily.ContainsKey(family))
            : familyOrder.Where(family => rowsByFamily.ContainsKey(family));

        var sections = familyOrder
            .Select(family =>
            {
                rowsByFamily.TryGetValue(family, out var rows);
                rows ??= [];
                return new ApplicationItemDocumentCopiesTypeSection
                {
                    FamilyKey = family,
                    Title = FamilyTitle(family),
                    NavIconKey = NavIconKey(family),
                    Rows = rows,
                    ReadyCount = rows.Count(r => r.IsReady),
                    TotalCount = rows.Count,
                };
            })
            .Where(section =>
                !string.Equals(section.FamilyKey, "EmploymentCertificate", StringComparison.Ordinal)
                || section.TotalCount > 0)
            .ToList();

        var photos = BuildPhotosSection(lines);
        var passportIndex = sections.FindIndex(section =>
            string.Equals(section.FamilyKey, "Passport", StringComparison.Ordinal));
        sections.Insert(passportIndex >= 0 ? passportIndex + 1 : 0, photos);

        sections.Add(BuildApplicationFormSection(lines, ApplicationFormVariant.Standard));
        sections.Add(BuildApplicationFormSection(lines, ApplicationFormVariant.WorkPermit));
        return sections;
    }

    public static bool IsPhotosPreview(string? slotKey, string? familyKey = null)
    {
        if (string.Equals(familyKey, PhotosFamily, StringComparison.OrdinalIgnoreCase)
            || string.Equals(slotKey, PhotosSlotKey, StringComparison.OrdinalIgnoreCase)
            || string.Equals(slotKey, PhotosFamily, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return TryParseFamilyPreviewKey(slotKey, out var parsed)
            && string.Equals(parsed, PhotosFamily, StringComparison.OrdinalIgnoreCase);
    }

    private static ApplicationItemDocumentCopiesTypeSection BuildPhotosSection(
        IReadOnlyList<ApplicationItemLinkedDocumentsLineSnapshot> lines)
    {
        var record = VisaUiMessages.Get("ApplicationItemDocumentCopies.Photo.Record");
        var rows = lines
            .Where(line => line != null && line.ApplicationItemId != Guid.Empty)
            .Select(line => new ApplicationItemDocumentCopiesTypeRow
            {
                PersonId = line.ApplicationItemId,
                PersonName = ApplicationItemDocumentCopiesPersonCatalog.DisplayPersonName(line.LineLabel),
                RecordLabel = record,
                SlotKey = PhotosSlotKey,
                FileCount = line.HasPhoto ? 1 : 0,
                IsReady = line.HasPhoto,
            })
            .ToList();

        return new ApplicationItemDocumentCopiesTypeSection
        {
            FamilyKey = PhotosFamily,
            Title = FamilyTitle(PhotosFamily),
            NavIconKey = NavIconKey(PhotosFamily),
            Rows = rows,
            ReadyCount = rows.Count(row => row.IsReady),
            TotalCount = rows.Count,
        };
    }

    private static ApplicationItemDocumentCopiesTypeSection BuildApplicationFormSection(
        IReadOnlyList<ApplicationItemLinkedDocumentsLineSnapshot> lines,
        ApplicationFormVariant variant)
    {
        var family = variant == ApplicationFormVariant.WorkPermit
            ? ApplicationFormWorkPermitFamily
            : ApplicationFormFamily;
        var slotKey = variant == ApplicationFormVariant.WorkPermit
            ? ApplicationFormWorkPermitSlotKey
            : ApplicationFormSlotKey;
        var rows = lines
            .Where(line => line != null && line.ApplicationItemId != Guid.Empty)
            .Select(line => new ApplicationItemDocumentCopiesTypeRow
            {
                PersonId = line.ApplicationItemId,
                PersonName = ApplicationItemDocumentCopiesPersonCatalog.DisplayPersonName(line.LineLabel),
                RecordLabel = FamilyTitle(family),
                SlotKey = slotKey,
                FileCount = 0,
                IsReady = true,
            })
            .ToList();

        return new ApplicationItemDocumentCopiesTypeSection
        {
            FamilyKey = family,
            Title = FamilyTitle(family),
            NavIconKey = NavIconKey(family),
            Rows = rows,
            ReadyCount = rows.Count,
            TotalCount = rows.Count,
        };
    }

    public static IReadOnlyList<ApplicationItemLinkedDocumentFileEntry> CollectFamilyFiles(
        IReadOnlyList<ApplicationItemLinkedDocumentsLineSnapshot>? lines,
        string familyKey)
    {
        if (lines == null || string.IsNullOrWhiteSpace(familyKey))
            return Array.Empty<ApplicationItemLinkedDocumentFileEntry>();

        var entries = new List<ApplicationItemLinkedDocumentFileEntry>();
        foreach (var line in lines)
        {
            if (line?.Groups == null)
                continue;

            foreach (var group in line.Groups)
            {
                if (!string.Equals(FamilyKey(group.SlotKey), familyKey, StringComparison.Ordinal))
                    continue;

                foreach (var file in group.Files ?? [])
                {
                    if (!file.HasContent || file.FileDataId == Guid.Empty)
                        continue;

                    entries.Add(new ApplicationItemLinkedDocumentFileEntry
                    {
                        ApplicationItemId = line.ApplicationItemId,
                        LineLabel = line.LineLabel ?? string.Empty,
                        File = file,
                    });
                }
            }
        }

        return entries;
    }
}

public sealed class ApplicationItemDocumentCopiesTypeSection
{
    public string FamilyKey { get; init; } = string.Empty;

    public string Title { get; init; } = string.Empty;

    public string NavIconKey { get; init; } = string.Empty;

    public int ReadyCount { get; init; }

    public int TotalCount { get; init; }

    public IReadOnlyList<ApplicationItemDocumentCopiesTypeRow> Rows { get; init; } =
        Array.Empty<ApplicationItemDocumentCopiesTypeRow>();
}

public sealed class ApplicationItemDocumentCopiesTypeRow
{
    public Guid PersonId { get; init; }

    public string PersonName { get; init; } = string.Empty;

    public string RecordLabel { get; init; } = string.Empty;

    public string SlotKey { get; init; } = string.Empty;

    public int FileCount { get; init; }

    public bool IsReady { get; init; }
}