using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Visa2026.Blazor.Server.Services;

/// <summary>
/// The issued-record ribbon lives above the added list on the case.
/// The open compose panel publishes its save actions and the visas Keep has staged.
/// </summary>
public sealed class IssuedComposeRibbonBridge
{
    private IssuedComposeRibbonSnapshot? _snapshot;

    public event Action? Changed;

    public bool IsActive => _snapshot != null;

    public bool IsFor(string? catalogKey) =>
        _snapshot != null
        && !string.IsNullOrEmpty(catalogKey)
        && string.Equals(_snapshot.CatalogKey, catalogKey, StringComparison.OrdinalIgnoreCase);

    public string Title => _snapshot?.Title ?? string.Empty;

    public bool IsDirty => _snapshot?.IsDirty == true;

    public bool CanSave => _snapshot?.CanSave == true;

    public bool CanCreate => _snapshot?.CanCreate == true;

    public bool CanDelete => _snapshot?.CanDelete == true;

    public bool IsBusy => _snapshot?.IsBusy == true;

    public string? Error => _snapshot?.Error;

    public IReadOnlyList<IssuedComposePendingRow> PendingRows =>
        _snapshot?.PendingRows ?? Array.Empty<IssuedComposePendingRow>();

    public Func<Task>? HostRequestClose { get; set; }

    public void Publish(IssuedComposeRibbonSnapshot snapshot)
    {
        _snapshot = snapshot ?? throw new ArgumentNullException(nameof(snapshot));
        Changed?.Invoke();
    }

    public void Clear(Guid owner)
    {
        if (_snapshot == null || _snapshot.Owner != owner)
            return;

        _snapshot = null;
        Changed?.Invoke();
    }

    public Task<bool> SaveAsync() =>
        _snapshot?.TrySave?.Invoke() ?? Task.FromResult(false);

    public Task NewAsync() =>
        _snapshot?.New?.Invoke() ?? Task.CompletedTask;

    public Task DeleteAsync() =>
        _snapshot?.Delete?.Invoke() ?? Task.CompletedTask;

    public Task CloseAsync() =>
        _snapshot?.Close?.Invoke() ?? Task.CompletedTask;

    public Task OpenPendingAsync(Guid personId) =>
        _snapshot?.OpenPending?.Invoke(personId) ?? Task.CompletedTask;

    public Task DismissPendingAsync(Guid personId) =>
        _snapshot?.DismissPending?.Invoke(personId) ?? Task.CompletedTask;

    public Task RequestHostCloseAsync() =>
        HostRequestClose != null ? HostRequestClose() : CloseAsync();
}

public sealed class IssuedComposePendingRow
{
    public Guid PersonId { get; init; }

    public bool CanDismiss { get; init; }

    public IReadOnlyList<string> Cells { get; init; } = Array.Empty<string>();
}

public sealed class IssuedComposeRibbonSnapshot
{
    public Guid Owner { get; init; }

    public string CatalogKey { get; init; } = string.Empty;

    public string Title { get; init; } = string.Empty;

    public bool IsDirty { get; init; }

    public bool CanSave { get; init; }

    public bool CanCreate { get; init; }

    public bool CanDelete { get; init; }

    public bool IsBusy { get; init; }

    public string? Error { get; init; }

    public IReadOnlyList<IssuedComposePendingRow> PendingRows { get; init; } =
        Array.Empty<IssuedComposePendingRow>();

    public Func<Task<bool>>? TrySave { get; init; }

    public Func<Task>? New { get; init; }

    public Func<Task>? Delete { get; init; }

    public Func<Task>? Close { get; init; }

    public Func<Guid, Task>? OpenPending { get; init; }

    public Func<Guid, Task>? DismissPending { get; init; }
}