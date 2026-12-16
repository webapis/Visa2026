using System;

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
}

public sealed class ApplicationProfileInstanceDeletedNotifier : IApplicationProfileInstanceDeletedNotifier
{
    public event Action<Guid>? Deleted;

    public event Action<Guid, bool>? SpecialFollowUpChanged;

    public event Action<Guid>? ProgressChanged;

    public void NotifyDeleted(Guid instanceId) => Deleted?.Invoke(instanceId);

    public void NotifySpecialFollowUpChanged(Guid instanceId, bool enabled) =>
        SpecialFollowUpChanged?.Invoke(instanceId, enabled);

    public void NotifyProgressChanged(Guid instanceId) => ProgressChanged?.Invoke(instanceId);
}