using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;

#nullable enable

namespace Visa2026.Module.Services.ApplicationWorkspace;

/// <summary>
/// Process-wide hub so Case Workspace progress commits always reach open instance ListViews.
/// Does not depend on DI scope (scoped vs singleton mismatches cannot drop the event).
/// Handlers run on the publisher's thread, for every officer's open list. A handler that touches
/// a view or its ObjectSpace must go through <see cref="OwnerCircuitDispatcher"/>.
/// </summary>
public static class ApplicationProfileInstanceListDisplayHub
{
    private static readonly ConcurrentDictionary<Guid, byte> PendingProgress = new();

    public static event Action<Guid>? ProgressChanged;

    public static void NotifyProgressChanged(Guid instanceId)
    {
        if (instanceId != Guid.Empty)
            PendingProgress[instanceId] = 0;

        ProgressChanged?.Invoke(instanceId);
    }

    public static IReadOnlyList<Guid> DrainPendingProgressChanges()
    {
        var ids = PendingProgress.Keys.ToList();
        foreach (var id in ids)
            PendingProgress.TryRemove(id, out _);
        return ids;
    }

    public static void ClearPendingProgress(Guid instanceId)
    {
        if (instanceId != Guid.Empty)
            PendingProgress.TryRemove(instanceId, out _);
    }
}

public interface IApplicationProfileInstanceDeletedNotifier
{
    event Action<Guid>? Deleted;

    event Action<Guid, bool>? SpecialFollowUpChanged;

    event Action<Guid>? ProgressChanged;

    void NotifyDeleted(Guid instanceId);

    void NotifySpecialFollowUpChanged(Guid instanceId, bool enabled);

    void NotifyProgressChanged(Guid instanceId);

    IReadOnlyList<Guid> DrainPendingProgressChanges();

    void ClearPendingProgress(Guid instanceId);
}

public sealed class ApplicationProfileInstanceDeletedNotifier : IApplicationProfileInstanceDeletedNotifier
{
    public event Action<Guid>? Deleted;

    public event Action<Guid, bool>? SpecialFollowUpChanged;

    public event Action<Guid>? ProgressChanged;

    public void NotifyDeleted(Guid instanceId) => Deleted?.Invoke(instanceId);

    public void NotifySpecialFollowUpChanged(Guid instanceId, bool enabled) =>
        SpecialFollowUpChanged?.Invoke(instanceId, enabled);

    public void NotifyProgressChanged(Guid instanceId)
    {
        ApplicationProfileInstanceListDisplayHub.NotifyProgressChanged(instanceId);
        ProgressChanged?.Invoke(instanceId);
    }

    public IReadOnlyList<Guid> DrainPendingProgressChanges() =>
        ApplicationProfileInstanceListDisplayHub.DrainPendingProgressChanges();

    public void ClearPendingProgress(Guid instanceId) =>
        ApplicationProfileInstanceListDisplayHub.ClearPendingProgress(instanceId);
}