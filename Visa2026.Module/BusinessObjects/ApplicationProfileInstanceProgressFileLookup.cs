using System;
using System.Collections.Generic;
using System.Threading;

namespace Visa2026.Module.BusinessObjects;

/// <summary>
/// Names and sizes for progress files, loaded without the file bytes.
/// While this is pushed, <see cref="ApplicationProfileInstanceProgressFiles.List"/> does not open <c>FileData.Content</c>.
/// </summary>
public static class ApplicationProfileInstanceProgressFileLookup
{
    private static readonly AsyncLocal<Dictionary<(Guid ProgressId, int Slot), IReadOnlyList<ApplicationProfileInstanceProgressStoredFile>>?> Current = new();

    public static IDisposable Push(
        Dictionary<(Guid ProgressId, int Slot), IReadOnlyList<ApplicationProfileInstanceProgressStoredFile>> files)
    {
        var previous = Current.Value;
        Current.Value = files ?? new Dictionary<(Guid, int), IReadOnlyList<ApplicationProfileInstanceProgressStoredFile>>();
        return new Pop(previous);
    }

    public static bool TryResolve(
        Guid progressId,
        int slot,
        out IReadOnlyList<ApplicationProfileInstanceProgressStoredFile> files)
    {
        var map = Current.Value;
        if (map == null)
        {
            files = Array.Empty<ApplicationProfileInstanceProgressStoredFile>();
            return false;
        }

        if (!map.TryGetValue((progressId, slot), out files!))
            files = Array.Empty<ApplicationProfileInstanceProgressStoredFile>();
        return true;
    }

    private sealed class Pop : IDisposable
    {
        private readonly Dictionary<(Guid ProgressId, int Slot), IReadOnlyList<ApplicationProfileInstanceProgressStoredFile>>? _previous;
        private bool _disposed;

        public Pop(Dictionary<(Guid ProgressId, int Slot), IReadOnlyList<ApplicationProfileInstanceProgressStoredFile>>? previous) =>
            _previous = previous;

        public void Dispose()
        {
            if (_disposed)
                return;
            _disposed = true;
            Current.Value = _previous;
        }
    }
}
