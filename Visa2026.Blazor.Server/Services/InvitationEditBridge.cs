using System;
using Visa2026.Module.Services.PreviewSlot;

namespace Visa2026.Blazor.Server.Services;

/// <summary>
/// Saved invitation: the case shows the invitation and its items.
/// The preview lists people still waiting. That list adds the checked people directly.
/// </summary>
public sealed class InvitationEditBridge
{
    public event Action<Guid>? AddPersonRequested;

    public event Action? Changed;

    public static bool IsSavedInvitation(IssueIssuedHeaderSlotRequest? request) =>
        request is { Kind: IssueIssuedHeaderKind.Invitation, ExistingHeaderId: Guid id }
        && id != Guid.Empty;

    public void RequestAdd(Guid personId)
    {
        if (personId == Guid.Empty)
            return;

        AddPersonRequested?.Invoke(personId);
    }

    public void NotifyChanged() => Changed?.Invoke();
}