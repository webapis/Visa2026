using System;
using Visa2026.Module.Services.PreviewSlot;

namespace Visa2026.Blazor.Server.Services;

/// <summary>
/// Saved work permit: the case shows the permit and its items.
/// The preview lists people still waiting. Add on that list opens the item form.
/// </summary>
public sealed class WorkPermitEditBridge
{
    public event Action<Guid>? AddPersonRequested;

    public event Action? Changed;

    public static bool IsSavedWorkPermit(IssueIssuedHeaderSlotRequest? request) =>
        request is { Kind: IssueIssuedHeaderKind.WorkPermit, ExistingHeaderId: Guid id }
        && id != Guid.Empty;

    public void RequestAdd(Guid personId)
    {
        if (personId == Guid.Empty)
            return;

        AddPersonRequested?.Invoke(personId);
    }

    public void NotifyChanged() => Changed?.Invoke();
}
