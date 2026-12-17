using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading;
using Visa2026.Module.BusinessObjects.EmployeeSearch;

namespace Visa2026.Module.Services.EmployeeSearch;

/// <summary>
/// Holds the latest rows for one results tab. Keyed by the host instance so two officers do not share a list.
/// </summary>
public static class EmployeeSearchResultSlot
{
    private static readonly ConditionalWeakTable<EmployeeSearchHost, Entry> Hosts = new();
    private static int _generation;

    public static Entry Set(
        EmployeeSearchHost host,
        EmployeeSearchResult result,
        IReadOnlyList<EmployeeSearchChip> chips)
    {
        var entry = new Entry
        {
            Result = result ?? new EmployeeSearchResult(),
            Chips = chips ?? System.Array.Empty<EmployeeSearchChip>(),
            Generation = Interlocked.Increment(ref _generation),
        };

        if (Hosts.TryGetValue(host, out _))
            Hosts.Remove(host);

        Hosts.Add(host, entry);
        return entry;
    }

    public static Entry TryGet(EmployeeSearchHost host) =>
        host != null && Hosts.TryGetValue(host, out var entry) ? entry : null;

    public sealed class Entry
    {
        public EmployeeSearchResult Result { get; set; }
        public IReadOnlyList<EmployeeSearchChip> Chips { get; set; }
        public int Generation { get; set; }
    }
}
