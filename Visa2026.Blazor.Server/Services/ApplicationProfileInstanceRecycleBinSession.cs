using System;
using System.Collections.Generic;
using Visa2026.Module.Services.ApplicationWorkspace;

namespace Visa2026.Blazor.Server.Services;

/// <summary>
/// Bridges the open application-profile-instance list to the recycle bin button in the page shell.
/// </summary>
public sealed class ApplicationProfileInstanceRecycleBinSession
{
    private Func<IReadOnlyList<ApplicationProfileInstanceRecycleBin.Row>>? _load;
    private Action<Guid>? _restore;
    private Action<Guid>? _purge;
    private Action? _refreshList;

    public bool Active { get; private set; }

    public bool Open { get; private set; }

    public string? Error { get; private set; }

    public Guid? ConfirmPurgeId { get; private set; }

    public IReadOnlyList<ApplicationProfileInstanceRecycleBin.Row> Rows { get; private set; } =
        Array.Empty<ApplicationProfileInstanceRecycleBin.Row>();

    public event Action? Changed;

    public void Attach(
        Func<IReadOnlyList<ApplicationProfileInstanceRecycleBin.Row>> load,
        Action<Guid> restore,
        Action<Guid> purge,
        Action refreshList)
    {
        _load = load;
        _restore = restore;
        _purge = purge;
        _refreshList = refreshList;
        Active = true;
        Open = false;
        Error = null;
        ConfirmPurgeId = null;
        Rows = Array.Empty<ApplicationProfileInstanceRecycleBin.Row>();
        Notify();
    }

    public void Detach()
    {
        _load = null;
        _restore = null;
        _purge = null;
        _refreshList = null;
        Active = false;
        Open = false;
        Error = null;
        ConfirmPurgeId = null;
        Rows = Array.Empty<ApplicationProfileInstanceRecycleBin.Row>();
        Notify();
    }

    public int Count => Rows.Count;

    public void Toggle()
    {
        Open = !Open;
        Error = null;
        ConfirmPurgeId = null;
        if (Open)
            Reload();
        else
            Notify();
    }

    public void Close()
    {
        Open = false;
        Error = null;
        ConfirmPurgeId = null;
        Notify();
    }

    public void Reload()
    {
        try
        {
            Rows = _load?.Invoke() ?? Array.Empty<ApplicationProfileInstanceRecycleBin.Row>();
            Error = null;
        }
        catch (Exception ex)
        {
            Error = ex.Message;
        }

        Notify();
    }

    public void Restore(Guid id)
    {
        try
        {
            _restore?.Invoke(id);
            _refreshList?.Invoke();
            Error = null;
            ConfirmPurgeId = null;
            Rows = _load?.Invoke() ?? Array.Empty<ApplicationProfileInstanceRecycleBin.Row>();
        }
        catch (Exception ex)
        {
            Error = ex.Message;
        }

        Notify();
    }

    public void AskPurge(Guid id)
    {
        ConfirmPurgeId = id;
        Error = null;
        Notify();
    }

    public void CancelPurge()
    {
        ConfirmPurgeId = null;
        Notify();
    }

    public void Purge(Guid id)
    {
        try
        {
            _purge?.Invoke(id);
            _refreshList?.Invoke();
            Error = null;
            ConfirmPurgeId = null;
            Rows = _load?.Invoke() ?? Array.Empty<ApplicationProfileInstanceRecycleBin.Row>();
        }
        catch (Exception ex)
        {
            Error = ex.Message;
        }

        Notify();
    }

    private void Notify() => Changed?.Invoke();
}
