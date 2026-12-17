using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using DevExpress.ExpressApp;
using Visa2026.Module.BusinessObjects;
using Visa2026.Module.Localization;

namespace Visa2026.Module.Services.EmployeeSearch;

/// <summary>
/// Shared result-column catalog. Keys are property names. The first seven match the original result and start included.
/// </summary>
public static class EmployeeSearchColumns
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };

    private static readonly EmployeeSearchColumn[] Catalog =
    [
        new("FullName", "Column.Name", true),
        new("Age", "Column.Age", true),
        new("Nationality", "Citizenship", true),
        new("WhyMatched", "Column.Why", true),
        new("Position", "Position", true),
        new("Visa", "Column.Visa", true),
        new("ProjectContract", "Column.Contract", true),
        new("FirstName", "FirstName", false),
        new("MiddleName", "MiddleName", false),
        new("LastName", "LastName", false),
        new("PersonalNumber", "PersonalNumber", false),
        new("DateOfBirth", "DateOfBirth", false),
        new("Gender", "Gender", false),
        new("MaritalStatus", "MaritalStatus", false),
        new("CountryOfBirth", "CountryOfBirth", false),
        new("BirthPlace", "PlaceOfBirth", false),
        new("Email", "Email", false),
        new("HireDate", "HireDate", false),
        new("IsArchived", "Archived", false),
        new("Subcontractor", "Subcontractor", false),
        new("ForeignAddress", "ForeignAddress", false),
        new("ForeignAddressCountry", "ForeignCountry", false),
        new("PreviousWorkplacesInTurkmenistan", "PreviousWork", false),
        new("Department", "Department", false),
        new("ActualPosition", "ActualPosition", false),
        new("VisaNumber", "VisaNumber", false),
        new("VisaType", "VisaType", false),
        new("VisaCategory", "VisaCategory", false),
        new("VisaStartDate", "VisaStart", false),
        new("VisaExpirationDate", "VisaEnd", false),
        new("PassportNumber", "PassportNumber", false),
        new("PassportType", "PassportType", false),
        new("PassportIssuedCountry", "IssuedCountry", false),
        new("PassportExpirationDate", "PassportExpiration", false),
    ];

    private static readonly (int Id, string CaptionKey)[] GroupOrder =
    [
        (1, "Tab.Name"),
        (4, "Tab.Position"),
        (5, "Tab.Project"),
        (8, "Tab.Visas"),
        (9, "Tab.Passport"),
    ];

    private static readonly Dictionary<string, int> ColumnGroups = new(StringComparer.OrdinalIgnoreCase)
    {
        ["FullName"] = 1, ["Age"] = 1, ["Nationality"] = 1, ["WhyMatched"] = 1,
        ["FirstName"] = 1, ["MiddleName"] = 1, ["LastName"] = 1, ["DateOfBirth"] = 1,
        ["Gender"] = 1, ["MaritalStatus"] = 1, ["CountryOfBirth"] = 1, ["BirthPlace"] = 1,
        ["Email"] = 1, ["IsArchived"] = 1, ["ForeignAddress"] = 1, ["ForeignAddressCountry"] = 1,
        ["Position"] = 4, ["Department"] = 4, ["ActualPosition"] = 4, ["HireDate"] = 4,
        ["PreviousWorkplacesInTurkmenistan"] = 4,
        ["ProjectContract"] = 5, ["Subcontractor"] = 5,
        ["Visa"] = 8, ["VisaNumber"] = 8, ["VisaType"] = 8, ["VisaCategory"] = 8,
        ["VisaStartDate"] = 8, ["VisaExpirationDate"] = 8,
        ["PersonalNumber"] = 9, ["PassportNumber"] = 9, ["PassportType"] = 9,
        ["PassportIssuedCountry"] = 9, ["PassportExpirationDate"] = 9,
    };

    public static IReadOnlyList<EmployeeSearchColumnState> Defaults() =>
        Catalog.Select(Describe).ToList();

    public static EmployeeSearchColumnLayout DefaultLayout()
    {
        var layout = new EmployeeSearchColumnLayout();
        foreach (var group in GroupOrder)
        {
            var columns = Catalog
                .Where(column => GroupOf(column.Key) == group.Id)
                .Select(Describe)
                .ToList();
            if (columns.Count == 0)
                continue;

            layout.Groups.Add(new EmployeeSearchColumnGroupState
            {
                Id = group.Id,
                CaptionKey = group.CaptionKey,
                Included = true,
                Columns = columns,
            });
        }

        return layout;
    }

    public static EmployeeSearchColumnLayout Resolve(IObjectSpace objectSpace)
    {
        var settings = EmployeeSearchColumnSettings.TryGetInstance(objectSpace);
        return Read(settings?.ColumnsJson);
    }

    public static EmployeeSearchColumnLayout Read(string json)
    {
        var layout = DefaultLayout();
        if (string.IsNullOrWhiteSpace(json))
            return layout;

        try
        {
            var trimmed = json.TrimStart();
            if (trimmed.StartsWith('['))
                return ApplyFlat(layout, JsonSerializer.Deserialize<List<StoredColumn>>(json, JsonOptions));

            return ApplyStored(layout, JsonSerializer.Deserialize<StoredLayout>(json, JsonOptions));
        }
        catch (JsonException)
        {
            return DefaultLayout();
        }
    }

    public static IReadOnlyList<EmployeeSearchColumnState> Visible(IEnumerable<EmployeeSearchColumnGroupState> groups)
    {
        if (groups == null || !groups.Any())
            return Visible(DefaultLayout().Groups);

        return groups
            .Where(group => group.Included)
            .SelectMany(group => group.Columns.Where(column => column.Included))
            .ToList();
    }

    public static void EnsureOneShown(IList<EmployeeSearchColumnGroupState> groups)
    {
        if (groups == null || Visible(groups).Count > 0)
            return;

        var group = groups.FirstOrDefault(item => item.Columns.Count > 0);
        if (group == null)
            return;

        group.Included = true;
        group.Columns[0].Included = true;
    }

    public static bool MoveGroup(IList<EmployeeSearchColumnGroupState> groups, int from, int to)
    {
        if (groups == null || from < 0 || to < 0 || from >= groups.Count || to >= groups.Count || from == to)
            return false;

        var item = groups[from];
        groups.RemoveAt(from);
        if (from < to)
            to--;
        groups.Insert(to, item);
        return true;
    }

    public static bool MoveColumn(EmployeeSearchColumnGroupState group, int from, int to)
    {
        if (group?.Columns == null || from < 0 || to < 0 || from >= group.Columns.Count || to >= group.Columns.Count || from == to)
            return false;

        var item = group.Columns[from];
        group.Columns.RemoveAt(from);
        if (from < to)
            to--;
        group.Columns.Insert(to, item);
        return true;
    }

    public static void Save(IObjectSpace objectSpace, IList<EmployeeSearchColumnGroupState> groups)
    {
        EnsureOneShown(groups);
        var settings = EmployeeSearchColumnSettings.GetOrCreateInstance(objectSpace);
        settings.ColumnsJson = JsonSerializer.Serialize(
            new StoredLayout
            {
                Groups = (groups ?? Array.Empty<EmployeeSearchColumnGroupState>()).Select(group => new StoredGroup
                {
                    Id = group.Id,
                    On = group.Included,
                    Columns = group.Columns.Select(column => new StoredColumn
                    {
                        K = column.Key ?? string.Empty,
                        On = column.Included,
                    }).ToList(),
                }).ToList(),
            },
            JsonOptions);
        objectSpace.CommitChanges();
    }

    private static EmployeeSearchColumnState Describe(EmployeeSearchColumn column) =>
        new()
        {
            Key = column.Key,
            Included = column.IncludedByDefault,
            Caption = EmployeeSearchText.Get(column.CaptionKey),
        };

    private static int GroupOf(string key) => ColumnGroups.TryGetValue(key, out var group) ? group : 1;

    private static EmployeeSearchColumnLayout ApplyFlat(EmployeeSearchColumnLayout layout, List<StoredColumn> stored)
    {
        return ApplyOrder(layout, stored ?? [], groupIncluded: null);
    }

    private static EmployeeSearchColumnLayout ApplyStored(EmployeeSearchColumnLayout layout, StoredLayout stored)
    {
        if (stored?.Groups == null || stored.Groups.Count == 0)
            return layout;

        var included = stored.Groups.ToDictionary(group => group.Id, group => group.On);
        var flat = new List<StoredColumn>();
        foreach (var group in stored.Groups)
        {
            if (group.Columns == null)
                continue;
            flat.AddRange(group.Columns);
        }

        return ApplyOrder(layout, flat, included);
    }

    private static EmployeeSearchColumnLayout ApplyOrder(
        EmployeeSearchColumnLayout layout,
        IReadOnlyList<StoredColumn> stored,
        IReadOnlyDictionary<int, bool> groupIncluded)
    {
        var pool = layout.Groups
            .SelectMany(group => group.Columns)
            .ToDictionary(column => column.Key, StringComparer.OrdinalIgnoreCase);
        var grouped = layout.Groups.ToDictionary(group => group.Id);
        foreach (var group in layout.Groups)
            group.Columns = new List<EmployeeSearchColumnState>();

        var seenGroups = new List<int>();
        var seenColumns = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var entry in stored)
        {
            if (entry == null || string.IsNullOrWhiteSpace(entry.K) || !pool.TryGetValue(entry.K, out var column))
                continue;
            if (!seenColumns.Add(column.Key))
                continue;

            column.Included = entry.On;
            var groupId = GroupOf(column.Key);
            if (!seenGroups.Contains(groupId))
                seenGroups.Add(groupId);
            grouped[groupId].Columns.Add(column);
        }

        foreach (var column in Catalog)
        {
            if (!pool.TryGetValue(column.Key, out var state) || seenColumns.Contains(state.Key))
                continue;

            grouped[GroupOf(column.Key)].Columns.Add(state);
        }

        var ordered = new List<EmployeeSearchColumnGroupState>();
        foreach (var id in seenGroups)
            ordered.Add(grouped[id]);
        foreach (var group in layout.Groups)
        {
            if (!seenGroups.Contains(group.Id))
                ordered.Add(group);
        }

        if (groupIncluded != null)
        {
            foreach (var group in ordered)
            {
                if (groupIncluded.TryGetValue(group.Id, out var on))
                    group.Included = on;
            }
        }

        layout.Groups = ordered;
        EnsureOneShown(layout.Groups);
        return layout;
    }

    private sealed record EmployeeSearchColumn(string Key, string CaptionKey, bool IncludedByDefault);

    private sealed class StoredLayout
    {
        public List<StoredGroup> Groups { get; set; } = new();
    }

    private sealed class StoredGroup
    {
        public int Id { get; set; }
        public bool On { get; set; } = true;
        public List<StoredColumn> Columns { get; set; } = new();
    }

    private sealed class StoredColumn
    {
        public string K { get; set; } = string.Empty;
        public bool On { get; set; }
    }
}

public sealed class EmployeeSearchColumnLayout
{
    public List<EmployeeSearchColumnGroupState> Groups { get; set; } = new();
}

public sealed class EmployeeSearchColumnGroupState
{
    public int Id { get; set; }
    public string CaptionKey { get; set; } = string.Empty;
    public bool Included { get; set; } = true;
    public List<EmployeeSearchColumnState> Columns { get; set; } = new();
}

public sealed class EmployeeSearchColumnState
{
    public string Key { get; set; } = string.Empty;
    public bool Included { get; set; }
    public string Caption { get; set; } = string.Empty;
}