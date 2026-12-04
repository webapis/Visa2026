using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Visa2026.Module.Services.ApplicationWorkspace;

/// <summary>
/// Scoped bridge from Blazor workspace UI to XAF link/unlink popup actions.
/// </summary>
public sealed class ApplicationWorkspacePersonUiActions : IApplicationWorkspacePersonUiActions
{
    private Action? _linkPerson;
    private Action? _unlinkPerson;

    public event Action? WorkspaceChanged;

    public event Func<Task>? WorkspaceRefreshAsync;

    public bool IsAvailable => _linkPerson != null && _unlinkPerson != null;

    internal void Register(Action linkPerson, Action unlinkPerson)
    {
        _linkPerson = linkPerson;
        _unlinkPerson = unlinkPerson;
    }

    internal void Clear()
    {
        _linkPerson = null;
        _unlinkPerson = null;
    }

    public void LinkPerson() => _linkPerson?.Invoke();

    public void UnlinkPerson() => _unlinkPerson?.Invoke();

    public void NotifyWorkspaceChanged() => _ = NotifyWorkspaceChangedAsync();

    public Task NotifyWorkspaceChangedAsync()
    {
        WorkspaceChanged?.Invoke();
        var refresh = WorkspaceRefreshAsync;
        if (refresh == null)
            return Task.CompletedTask;

        var tasks = new List<Task>();
        foreach (var handler in refresh.GetInvocationList())
        {
            if (handler is Func<Task> refreshAsync)
                tasks.Add(refreshAsync());
        }

        return tasks.Count == 0 ? Task.CompletedTask : Task.WhenAll(tasks);
    }
}
