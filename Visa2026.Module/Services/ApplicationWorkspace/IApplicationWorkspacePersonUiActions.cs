using System;
using System.Threading.Tasks;

namespace Visa2026.Module.Services.ApplicationWorkspace;

/// <summary>
/// Bridges in-component workspace toolbar buttons to XAF link/unlink popup actions.
/// </summary>
public interface IApplicationWorkspacePersonUiActions
{
    event Action? WorkspaceChanged;

    /// <summary>Refresh the open case and complete when the new snapshot is loaded.</summary>
    event Func<Task>? WorkspaceRefreshAsync;

    bool IsAvailable { get; }

    void LinkPerson();

    void UnlinkPerson();

    void NotifyWorkspaceChanged();

    Task NotifyWorkspaceChangedAsync();
}
