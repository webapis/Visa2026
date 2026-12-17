using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;

#nullable enable

namespace Visa2026.Module.Services.ApplicationWorkspace;

public interface IApplicationProfileInstanceDeletedNotifier
{
    event Action<Guid>? Deleted;

    event Action<Guid, bool>? SpecialFollowUpChanged;

    /// <summary>
    /// Fired when Case Workspace advances, reverts, or corrects progress in a separate ObjectSpace.
    /// Open instance ListViews reload so row background colors match the new latest step.
    /// </summary>
    event Action<Guid>? ProgressChanged;

    void NotifyDeleted(Guid instanceId);

    void NotifySpecialFollowUpChanged(Guid instanceId, bool enabled);

    void NotifyProgressChanged(Guid instanceId);

    /// <summary>
    /// Instance ids whose progress changed while a ListView may not have redrawn yet.
    /// ListViews drain this when they refresh display or regain focus.
    /// </summary>
    IReadOnlyList<Guid> DrainPendingProgressChanges();

    void ClearPendingProgress(Guid instanceId);
}

/// <summary>
/// App-wide singleton so Case Workspace and instance ListViews share one event bus.
/// Scoped registration left ProgressChanged subscribers on a different instance than NotifyProgressChanged.
/// </summary>
public sealed class ApplicationProfileInstanceDeletedNotifier : IApplicationProfileInstanceDeletedNotifier
{
    private readonly ConcurrentDictionary<Guid, byte> _pendingProgress = new();

    public event Action<Guid>? Deleted;

    public event Action<Guid, bool>? SpecialFollowUpChanged;

    public event Action<Guid>? ProgressChanged;

    public void NotifyDeleted(Guid instanceId) => Deleted?.Invoke(instanceId);

    public void NotifySpecialFollowUpChanged(Guid instanceId, bool enabled) =>
        SpecialFollowUpChanged?.Invoke(instanceId, enabled);

    public void NotifyProgressChanged(Guid instanceId)
    {
        if (instanceId != Guid.Empty)
            _pendingProgress[instanceId] = 0;

        ProgressChanged?.Invoke(instanceId);
    }

    public IReadOnlyList<Guid> DrainPendingProgressChanges()
    {
        var ids = _pendingProgress.Keys.ToList();
        foreach (var id in ids)
            _pendingProgress.TryRemove(id, out _);
        return ids;
    }

    public void ClearPendingProgress(Guid instanceId)
    {
        if (instanceId != Guid.Empty)
            _pendingProgress.TryRemove(instanceId, out _);
    }
}