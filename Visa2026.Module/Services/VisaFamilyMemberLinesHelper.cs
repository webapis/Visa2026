using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using DevExpress.ExpressApp;
using Visa2026.Module.BusinessObjects;

namespace Visa2026.Module.Services;

/// <summary>
/// Parse and format <see cref="Person.VisaApplicationFamilyMembersText"/> lines
/// ({FullName}; {dd.MM.yyyy}; {Relationship.NameTm}; {Country.Code}).
/// </summary>
public static class VisaFamilyMemberLinesHelper
{
    public const string DateFormat = "dd.MM.yyyy";

    /// <summary>Sentinel when the employee has no manual family lines (same convention as border-zone <c>Ýok</c>).</summary>
    public const string NoneValue = "Ýok";

    private static readonly string[] NewLineSeparators = ["\r\n", "\n"];

    public static bool IsNoneValue(string? text) =>
        string.Equals(text?.Trim(), NoneValue, StringComparison.OrdinalIgnoreCase);

    public static void ApplyEmployeeDefaultIfEmpty(Person person)
    {
        if (person == null || !person.IsEmployee)
        {
            return;
        }

        if (IsSingleMaritalStatus(person.MaritalStatus))
        {
            person.VisaApplicationFamilyMembersText = NoneValue;
            return;
        }

        if (string.IsNullOrWhiteSpace(person.VisaApplicationFamilyMembersText))
        {
            person.VisaApplicationFamilyMembersText = NoneValue;
        }
    }

    /// <summary>Legacy VISA2015 <c>MaritalStatus.Status</c> int as string; <c>1</c> = single.</summary>
    public static bool IsLegacySingleMaritalStatus(string? legacyStatusInt) =>
        string.Equals(legacyStatusInt?.Trim(), "1", StringComparison.Ordinal);

    public static bool IsSingleMaritalStatus(MaritalStatus? maritalStatus)
    {
        if (maritalStatus == null)
        {
            return false;
        }

        return string.Equals(maritalStatus.Code, "Sallah", StringComparison.OrdinalIgnoreCase)
            || string.Equals(maritalStatus.LocalizationKey, "Single", StringComparison.OrdinalIgnoreCase)
            || string.Equals(maritalStatus.NameTm, "Sallah", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Removes legacy punctuation noise (e.g. trailing "(" before dates) from imported names.</summary>
    public static string SanitizeFamilyMemberFullName(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return string.Empty;
        }

        var s = raw.Trim();
        s = Regex.Replace(s, @"[\(\)\[\]\{\}]", string.Empty);
        s = s.Trim().Trim(',', '-', '–', ':', ';', '.');
        return Regex.Replace(s, @"\s{2,}", " ").Trim();
    }

    public static IReadOnlyList<VisaFamilyMemberLineDto> Parse(string? text)
    {
        if (IsNoneValue(text))
        {
            return Array.Empty<VisaFamilyMemberLineDto>();
        }

        if (string.IsNullOrWhiteSpace(text))
        {
            return Array.Empty<VisaFamilyMemberLineDto>();
        }

        if (LegacyMaritalStatusLParser.LooksLikeLegacyStatusL(text))
        {
            return LegacyMaritalStatusLParser.Parse(text);
        }

        var lines = text.Split(NewLineSeparators, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var result = new List<VisaFamilyMemberLineDto>(lines.Length);
        foreach (var line in lines)
        {
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            result.Add(ParseLine(line));
        }

        return result;
    }

    public static string? Format(IEnumerable<VisaFamilyMemberLineDto>? lines)
    {
        if (lines == null)
        {
            return null;
        }

        var formatted = lines
            .Select(FormatStorageLine)
            .Where(l => !string.IsNullOrWhiteSpace(l))
            .ToList();

        return formatted.Count == 0 ? null : string.Join(Environment.NewLine, formatted);
    }

    /// <summary>
    /// Legacy visa PDF block (semicolon lines). Prefer <see cref="FormatForVisaPdfMaritalFamilyBlock"/>.
    /// </summary>
    public static string? FormatForVisaPdfAggregate(string? text)
    {
        if (IsNoneValue(text))
        {
            return null;
        }

        var lines = Parse(text);
        if (lines.Count == 0)
        {
            return null;
        }

        var formatted = lines
            .Select(FormatVisaPdfLine)
            .Where(l => !string.IsNullOrWhiteSpace(l))
            .ToList();

        return formatted.Count == 0 ? null : string.Join(Environment.NewLine, formatted);
    }

    /// <summary>
    /// Maşgala ýagdaýy family block for the TM visa XFA PDF (item 18 area). Each member keeps their own citizenship, e.g.
    /// <c>AYALY ESRA AKSOY 12.10.1989 TUR., OGLY YUSUF METE AKSOY 06.12.2012 TUR., GYZY ASYA AKSOY 26.03.2016 BGR.</c>
    /// </summary>
    public static string? FormatForVisaPdfMaritalFamilyBlock(string? text)
    {
        if (IsNoneValue(text))
        {
            return null;
        }

        return FormatVisaPdfMaritalFamilyBlockFromRows(Parse(text));
    }

    /// <summary>Same as <see cref="FormatForVisaPdfMaritalFamilyBlock"/> but from parsed manual rows.</summary>
    public static string? FormatVisaPdfMaritalFamilyBlockFromRows(IReadOnlyList<VisaFamilyMemberLineDto>? rows)
    {
        var segments = BuildVisaPdfMaritalFamilySegments(rows ?? Array.Empty<VisaFamilyMemberLineDto>());
        return segments.Count == 0 ? null : string.Join(", ", segments);
    }

    /// <summary>
    /// Printed character capacity of one item 18 family line.
    /// The ministry sample form placed 171 characters on the first line.
    /// </summary>
    internal const int VisaPdfMaritalFamilyLineCapacity = 171;

    /// <summary>
    /// Packs family segments onto the three text fields under item 18 (<c>_181</c>–<c>_183</c>).
    /// Members stay on the current line from the left until the next member no longer fits, then continue on the next line.
    /// </summary>
    public static (string? line1, string? line2, string? line3) SplitVisaPdfMaritalFamilyLines(
        IReadOnlyList<VisaFamilyMemberLineDto>? rows)
    {
        var segments = BuildVisaPdfMaritalFamilySegments(rows ?? Array.Empty<VisaFamilyMemberLineDto>());
        if (segments.Count == 0)
        {
            return (null, null, null);
        }

        var lines = new string?[3];
        var lineIndex = 0;
        foreach (var segment in segments)
        {
            if (lineIndex >= lines.Length)
            {
                lines[^1] = string.IsNullOrEmpty(lines[^1]) ? segment : lines[^1] + ", " + segment;
                continue;
            }

            if (string.IsNullOrEmpty(lines[lineIndex]))
            {
                lines[lineIndex] = segment;
                continue;
            }

            var candidate = lines[lineIndex] + ", " + segment;
            if (PrintedFamilyLineLength(candidate) <= VisaPdfMaritalFamilyLineCapacity)
            {
                lines[lineIndex] = candidate;
                continue;
            }

            lineIndex++;
            if (lineIndex >= lines.Length)
            {
                lines[^1] = lines[^1] + ", " + segment;
                continue;
            }

            lines[lineIndex] = segment;
        }

        return (lines[0], lines[1], lines[2]);
    }

    private static int PrintedFamilyLineLength(string text) =>
        PdfMappingHelper.ToPrintedPdfText(text)?.Length ?? 0;

    /// <summary>Şahsy kagyz Maşgala ýagdaýy (comma-separated segments).</summary>
    public static string? FormatSahsyKagyzFamilyStatus(string? text)
    {
        if (IsNoneValue(text))
        {
            return null;
        }

        var lines = Parse(text);
        if (lines.Count == 0)
        {
            return null;
        }

        var segments = new List<string>();
        foreach (var row in lines)
        {
            var segment = FormatSahsyKagyzSegment(row);
            if (!string.IsNullOrWhiteSpace(segment))
            {
                segments.Add(segment);
            }
        }

        return segments.Count == 0 ? null : string.Join(", ", segments);
    }

    public static string FormatDisplaySummary(string? text, string emptyMessage, string memberCountFormat)
    {
        if (IsNoneValue(text))
        {
            return NoneValue;
        }

        var rows = Parse(text);
        if (rows.Count == 0)
        {
            return emptyMessage;
        }

        var first = FormatLineForSummary(rows[0]);
        if (rows.Count == 1)
        {
            return first;
        }

        return string.Format(memberCountFormat, rows.Count) + " — " + first;
    }

    public static bool TryValidate(
        IReadOnlyList<VisaFamilyMemberLineDto> lines,
        out string? errorMessage)
    {
        errorMessage = null;
        if (lines == null || lines.Count == 0)
        {
            return true;
        }

        for (var i = 0; i < lines.Count; i++)
        {
            var row = lines[i];
            var lineNumber = i + 1;
            if (string.IsNullOrWhiteSpace(row.FullName))
            {
                errorMessage = $"Line {lineNumber}: full name is required.";
                return false;
            }

            if (!row.BirthDate.HasValue)
            {
                errorMessage = $"Line {lineNumber}: birth date is required.";
                return false;
            }

            if (string.IsNullOrWhiteSpace(row.RelationshipNameTm))
            {
                errorMessage = $"Line {lineNumber}: relationship is required.";
                return false;
            }

            if (string.IsNullOrWhiteSpace(row.CountryCode))
            {
                errorMessage = $"Line {lineNumber}: country of residence is required.";
                return false;
            }
        }

        return true;
    }

    public static IReadOnlyList<RelationshipLookupItem> LoadRelationshipOptions(IObjectSpace? objectSpace)
    {
        if (objectSpace == null)
        {
            return Array.Empty<RelationshipLookupItem>();
        }

        return objectSpace.GetObjects<Relationship>()
            .Where(r => r != null)
            .OrderBy(r => r.NameTm ?? r.Name ?? string.Empty, StringComparer.OrdinalIgnoreCase)
            .Select(r => new RelationshipLookupItem
            {
                Oid = r.ID,
                NameTm = (r.NameTm ?? r.Name ?? string.Empty).Trim(),
            })
            .Where(r => !string.IsNullOrEmpty(r.NameTm))
            .ToList();
    }

    public static IReadOnlyList<CountryLookupItem> LoadCountryOptions(IObjectSpace? objectSpace)
    {
        if (objectSpace == null)
        {
            return Array.Empty<CountryLookupItem>();
        }

        return objectSpace.GetObjects<Country>()
            .Where(c => c != null)
            .OrderBy(c => c.NameTm ?? c.Name ?? c.Code ?? string.Empty, StringComparer.OrdinalIgnoreCase)
            .Select(c => new CountryLookupItem
            {
                Oid = c.ID,
                Code = (c.Code ?? string.Empty).Trim(),
                NameTm = (c.NameTm ?? c.Name ?? string.Empty).Trim(),
            })
            .Where(c => !string.IsNullOrEmpty(c.Code))
            .ToList();
    }

    public static IReadOnlyList<RelationshipLookupItem> MergeRelationshipOptionsForRow(
        IReadOnlyList<RelationshipLookupItem> baseOptions,
        VisaFamilyMemberLineDto? row)
    {
        if (row == null || string.IsNullOrWhiteSpace(row.RelationshipNameTm))
        {
            return baseOptions;
        }

        var nameTm = row.RelationshipNameTm.Trim();
        if (baseOptions.Any(o => string.Equals(o.NameTm, nameTm, StringComparison.OrdinalIgnoreCase)))
        {
            return baseOptions;
        }

        var merged = baseOptions.ToList();
        merged.Add(new RelationshipLookupItem
        {
            Oid = row.RelationshipOid ?? Guid.Empty,
            NameTm = nameTm,
        });
        return merged;
    }

    public static IReadOnlyList<CountryLookupItem> MergeCountryOptionsForRow(
        IReadOnlyList<CountryLookupItem> baseOptions,
        VisaFamilyMemberLineDto? row)
    {
        if (row == null || string.IsNullOrWhiteSpace(row.CountryCode))
        {
            return baseOptions;
        }

        var code = row.CountryCode.Trim();
        if (baseOptions.Any(o => string.Equals(o.Code, code, StringComparison.OrdinalIgnoreCase)))
        {
            return baseOptions;
        }

        var merged = baseOptions.ToList();
        merged.Add(new CountryLookupItem
        {
            Oid = row.CountryOid ?? Guid.Empty,
            Code = code,
            NameTm = code,
        });
        return merged;
    }

    public static Relationship? ResolveRelationship(IObjectSpace? objectSpace, Guid? relationshipOid, string? relationshipNameTm)
    {
        if (objectSpace == null)
        {
            return null;
        }

        if (relationshipOid is Guid oid && oid != Guid.Empty)
        {
            return objectSpace.GetObjectByKey<Relationship>(oid);
        }

        if (string.IsNullOrWhiteSpace(relationshipNameTm))
        {
            return null;
        }

        var name = relationshipNameTm.Trim();
        return objectSpace.GetObjects<Relationship>()
            .FirstOrDefault(r =>
                string.Equals(r.NameTm?.Trim(), name, StringComparison.OrdinalIgnoreCase)
                || string.Equals(r.Name?.Trim(), name, StringComparison.OrdinalIgnoreCase));
    }

    public static Country? ResolveCountry(IObjectSpace? objectSpace, Guid? countryOid, string? countryCode)
    {
        if (objectSpace == null)
        {
            return null;
        }

        if (countryOid is Guid oid && oid != Guid.Empty)
        {
            return objectSpace.GetObjectByKey<Country>(oid);
        }

        if (string.IsNullOrWhiteSpace(countryCode))
        {
            return null;
        }

        var code = countryCode.Trim();
        return objectSpace.GetObjects<Country>()
            .FirstOrDefault(c => string.Equals(c.Code?.Trim(), code, StringComparison.OrdinalIgnoreCase));
    }

    public static void ApplyRelationshipSelection(VisaFamilyMemberLineDto row, Relationship? relationship)
    {
        if (row == null)
        {
            return;
        }

        if (relationship == null)
        {
            row.RelationshipOid = null;
            return;
        }

        row.RelationshipOid = relationship.ID;
        row.RelationshipNameTm = (relationship.NameTm ?? relationship.Name ?? string.Empty).Trim();
    }

    public static void ApplyCountrySelection(VisaFamilyMemberLineDto row, Country? country)
    {
        if (row == null)
        {
            return;
        }

        if (country == null)
        {
            row.CountryOid = null;
            return;
        }

        row.CountryOid = country.ID;
        row.CountryCode = (country.Code ?? string.Empty).Trim();
    }

    /// <summary>
    /// Builds manual storage text from linked <see cref="Person.FamilyMembers"/> (migration / import helper).
    /// </summary>
    public static string? FormatLinesFromFamilyMembers(Person? employee)
    {
        if (employee?.FamilyMembers == null)
        {
            return null;
        }

        var rows = new List<VisaFamilyMemberLineDto>();
        foreach (var fm in employee.FamilyMembers
                     .Where(f => f != null)
                     .OrderBy(f => f.LastName)
                     .ThenBy(f => f.FirstName))
        {
            var rel = (fm.Relationship?.NameTm ?? fm.Relationship?.Name ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(rel) || fm.DateOfBirth == default)
            {
                continue;
            }

            rows.Add(new VisaFamilyMemberLineDto
            {
                FullName = fm.FullName?.Trim() ?? string.Empty,
                BirthDate = fm.DateOfBirth,
                RelationshipNameTm = rel,
                RelationshipOid = fm.Relationship?.ID,
                CountryCode = fm.Nationality?.Code?.Trim(),
                CountryOid = fm.Nationality?.ID,
            });
        }

        return Format(rows);
    }

    /// <summary>True when manual text has no usable lines (empty, whitespace, or <see cref="NoneValue"/>).</summary>
    public static bool IsManualVisaFamilyEmpty(string? text) =>
        string.IsNullOrWhiteSpace(text) || IsNoneValue(text);

    /// <summary>First manual line whose relationship is spouse (catalog or name pattern).</summary>
    public static VisaFamilyMemberLineDto? FindSpouseLine(string? manualText, IObjectSpace? objectSpace)
    {
        foreach (var row in Parse(manualText))
        {
            if (IsSpouseRelationshipNameTm(row.RelationshipNameTm, objectSpace, row.RelationshipOid))
            {
                return row;
            }
        }

        return null;
    }

    public static bool IsSpouseRelationshipNameTm(
        string? relationshipNameTm,
        IObjectSpace? objectSpace,
        Guid? relationshipOid = null)
    {
        if (objectSpace != null && relationshipOid is Guid oid && oid != Guid.Empty)
        {
            var rel = objectSpace.GetObjectByKey<Relationship>(oid);
            if (IsSpouseRelationship(rel))
            {
                return true;
            }
        }

        if (string.IsNullOrWhiteSpace(relationshipNameTm))
        {
            return false;
        }

        var name = relationshipNameTm.Trim();
        if (name.Equals("aýaly", StringComparison.OrdinalIgnoreCase)
            || name.Equals("adamsy", StringComparison.OrdinalIgnoreCase)
            || name.Equals("eri", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        var upper = name.ToUpperInvariant();
        return upper is "SPOUSE" or "WIFE" or "HUSBAND";
    }

    public static bool IsSpouseRelationship(Relationship? relationship)
    {
        if (relationship == null)
        {
            return false;
        }

        if (!string.IsNullOrWhiteSpace(relationship.Code))
        {
            var code = relationship.Code.Trim().ToUpperInvariant();
            if (code is "SPOUSE" or "WIFE" or "HUSBAND")
            {
                return true;
            }
        }

        if (!string.IsNullOrWhiteSpace(relationship.Name))
        {
            var name = relationship.Name.ToUpperInvariant();
            if (name.Contains("SPOUSE", StringComparison.Ordinal)
                || name.Contains("WIFE", StringComparison.Ordinal)
                || name.Contains("HUSBAND", StringComparison.Ordinal))
            {
                return true;
            }
        }

        if (!string.IsNullOrWhiteSpace(relationship.NameTm))
        {
            var nameTm = relationship.NameTm.Trim();
            if (nameTm.Equals("aýaly", StringComparison.OrdinalIgnoreCase)
                || nameTm.Equals("adamsy", StringComparison.OrdinalIgnoreCase)
                || nameTm.Equals("eri", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Splits a single full-name field into first/last (first token / remainder).</summary>
    public static void SplitFullNameForPdf(string? fullName, out string? firstName, out string? lastName)
    {
        firstName = null;
        lastName = null;
        var trimmed = fullName?.Trim();
        if (string.IsNullOrEmpty(trimmed))
        {
            return;
        }

        var spaceIndex = trimmed.IndexOf(' ');
        if (spaceIndex < 0)
        {
            firstName = trimmed;
            return;
        }

        firstName = trimmed[..spaceIndex].Trim();
        lastName = trimmed[(spaceIndex + 1)..].Trim();
        if (string.IsNullOrEmpty(lastName))
        {
            lastName = null;
        }
    }

    private static VisaFamilyMemberLineDto ParseLine(string line)
    {
        var parts = line.Split(';');
        var dto = new VisaFamilyMemberLineDto();

        if (parts.Length == 0)
        {
            dto.FullName = line.Trim();
            dto.IsLegacyIncomplete = true;
            return dto;
        }

        dto.FullName = SanitizeFamilyMemberFullName(parts[0]);

        if (parts.Length == 1)
        {
            dto.IsLegacyIncomplete = string.IsNullOrWhiteSpace(dto.FullName);
            return dto;
        }

        var datePart = parts[1].Trim();
        if (TryParseDate(datePart, out var birthDate))
        {
            dto.BirthDate = birthDate;
        }

        if (parts.Length >= 3)
        {
            dto.RelationshipNameTm = parts[2].Trim();
        }

        if (parts.Length >= 4)
        {
            dto.CountryCode = parts[3].Trim();
        }

        dto.IsLegacyIncomplete =
            string.IsNullOrWhiteSpace(dto.FullName)
            || !dto.BirthDate.HasValue
            || string.IsNullOrWhiteSpace(dto.RelationshipNameTm)
            || string.IsNullOrWhiteSpace(dto.CountryCode);

        return dto;
    }

    private static string FormatStorageLine(VisaFamilyMemberLineDto row)
    {
        if (row == null)
        {
            return string.Empty;
        }

        var name = row.FullName?.Trim() ?? string.Empty;
        if (string.IsNullOrEmpty(name) || !row.BirthDate.HasValue)
        {
            return string.Empty;
        }

        var rel = row.RelationshipNameTm?.Trim() ?? string.Empty;
        var code = row.CountryCode?.Trim() ?? string.Empty;
        return $"{name}; {row.BirthDate.Value.ToString(DateFormat, CultureInfo.InvariantCulture)}; {rel}; {code}";
    }

    private static List<string> BuildVisaPdfMaritalFamilySegments(IReadOnlyList<VisaFamilyMemberLineDto> rows)
    {
        if (rows == null || rows.Count == 0)
        {
            return new List<string>();
        }

        var segments = new List<string>(rows.Count);
        for (var i = 0; i < rows.Count; i++)
        {
            var segment = FormatVisaPdfMaritalFamilySegment(rows[i], includeCountry: true);
            if (!string.IsNullOrWhiteSpace(segment))
            {
                segments.Add(segment);
            }
        }

        return segments;
    }

    private static string? FormatVisaPdfMaritalFamilySegment(VisaFamilyMemberLineDto row, bool includeCountry)
    {
        if (row == null
            || string.IsNullOrWhiteSpace(row.FullName)
            || !row.BirthDate.HasValue
            || string.IsNullOrWhiteSpace(row.RelationshipNameTm))
        {
            return null;
        }

        var rel = row.RelationshipNameTm.Trim().ToUpperInvariant();
        var name = row.FullName.Trim();
        var date = row.BirthDate.Value.ToString(DateFormat, CultureInfo.InvariantCulture);
        if (!includeCountry)
        {
            return $"{rel} {name} {date}";
        }

        var code = row.CountryCode?.Trim() ?? string.Empty;
        return string.IsNullOrEmpty(code) ? $"{rel} {name} {date}" : $"{rel} {name} {date} {code}.";
    }

    private static string FormatVisaPdfLine(VisaFamilyMemberLineDto row)
    {
        if (row == null)
        {
            return string.Empty;
        }

        var name = row.FullName?.Trim() ?? string.Empty;
        if (string.IsNullOrEmpty(name) || !row.BirthDate.HasValue)
        {
            return string.Empty;
        }

        var rel = row.RelationshipNameTm?.Trim() ?? string.Empty;
        return $"{name}; {row.BirthDate.Value.ToString(DateFormat, CultureInfo.InvariantCulture)}; {rel}";
    }

    private static string? FormatSahsyKagyzSegment(VisaFamilyMemberLineDto row)
    {
        if (row == null
            || string.IsNullOrWhiteSpace(row.FullName)
            || !row.BirthDate.HasValue
            || string.IsNullOrWhiteSpace(row.RelationshipNameTm)
            || string.IsNullOrWhiteSpace(row.CountryCode))
        {
            return null;
        }

        var relLower = row.RelationshipNameTm.Trim().ToLowerInvariant();
        var code = row.CountryCode.Trim();
        return $"{relLower}-{row.FullName.Trim()} {row.BirthDate.Value.ToString(DateFormat, CultureInfo.InvariantCulture)}ý. {code}.";
    }

    private static string FormatLineForSummary(VisaFamilyMemberLineDto row)
    {
        var basePart = string.IsNullOrWhiteSpace(row.RelationshipNameTm)
            ? $"{row.FullName?.Trim()}; {row.BirthDate?.ToString(DateFormat, CultureInfo.InvariantCulture) ?? "??"}"
            : $"{row.FullName?.Trim()}; {row.BirthDate?.ToString(DateFormat, CultureInfo.InvariantCulture) ?? "??"}; {row.RelationshipNameTm.Trim()}";

        return string.IsNullOrWhiteSpace(row.CountryCode)
            ? basePart
            : basePart + "; " + row.CountryCode.Trim();
    }

    private static bool TryParseDate(string value, out DateTime date)
    {
        if (DateTime.TryParseExact(
                value,
                DateFormat,
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out date))
        {
            return true;
        }

        return DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.None, out date);
    }
}
