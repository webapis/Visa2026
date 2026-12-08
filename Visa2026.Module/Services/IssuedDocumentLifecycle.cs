using System;
using System.Collections.Generic;
using System.Linq;
using DevExpress.ExpressApp;
using Visa2026.Module.BusinessObjects;

namespace Visa2026.Module.Services;

/// <summary>
/// Cancelled / changed / used for issued documents. Not stored flags:
/// cancelled when the document is linked on a completed
/// (<c>PROCESS_ISSUED</c>) Cancellation instance;
/// changed when it is linked on a Change instance that has reached
/// CO belgisi alyndy (<c>PROCESS_STARTED</c>) or <c>PROCESS_ISSUED</c>
/// (change profiles hide Issued and stay on the CO step);
/// invitation used when a visa points at the invitation line.
/// </summary>
public static class IssuedDocumentLifecycle
{
    public const int ActionFamilyCancellation = (int)ApplicationProfileActionFamily.Cancellation;
    public const int ActionFamilyChange = (int)ApplicationProfileActionFamily.Change;

    public static bool IsCancelled(InvitationItem? item) =>
        HasCompletedFamily(item?.ApplicationProfileInstances, ApplicationProfileActionFamily.Cancellation);

    public static bool IsChanged(InvitationItem? item) =>
        !IsCancelled(item)
        && HasCompletedFamily(item?.ApplicationProfileInstances, ApplicationProfileActionFamily.Change);

    public static bool IsUsed(InvitationItem? item) =>
        IsUsed(item, objectSpace: null);

    /// <summary>
    /// Used when a visa points at this line. Checks <see cref="InvitationItem.IssuedVisa"/>
    /// and, when that inverse is not loaded, <see cref="Visa.IssuingInvitationItem"/>.
    /// </summary>
    public static bool IsUsed(InvitationItem? item, IObjectSpace? objectSpace)
    {
        if (item == null)
            return false;
        if (item.IssuedVisa != null)
            return true;

        var id = item.ID;
        if (id == Guid.Empty)
            return false;

        return IsInvitationItemUsedById(objectSpace ?? ObjectSpaceHelper.Get(item), id);
    }

    public static bool IsInvitationItemUsedById(IObjectSpace? objectSpace, Guid invitationItemId)
    {
        if (objectSpace == null || invitationItemId == Guid.Empty)
            return false;

        return objectSpace.GetObjectsQuery<Visa>()
            .Any(v => v.IssuingInvitationItem != null && v.IssuingInvitationItem.ID == invitationItemId);
    }

    /// <summary>
    /// Invitation item IDs that already have an issued visa
    /// (<see cref="Visa.IssuingInvitationItem"/>). Used when the inverse
    /// <see cref="InvitationItem.IssuedVisa"/> is not loaded.
    /// Pass <paramref name="invitationItemIds"/> to avoid scanning every visa.
    /// </summary>
    public static HashSet<Guid> LoadUsedInvitationItemIds(IObjectSpace? objectSpace) =>
        LoadUsedInvitationItemIds(objectSpace, invitationItemIds: null);

    public static HashSet<Guid> LoadUsedInvitationItemIds(
        IObjectSpace? objectSpace,
        IReadOnlyCollection<Guid>? invitationItemIds)
    {
        if (objectSpace == null)
            return [];
        if (invitationItemIds != null && invitationItemIds.Count == 0)
            return [];

        var query = objectSpace.GetObjectsQuery<Visa>()
            .Where(v => v.IssuingInvitationItem != null);
        if (invitationItemIds != null)
            query = query.Where(v => invitationItemIds.Contains(v.IssuingInvitationItem.ID));

        return query
            .Select(v => v.IssuingInvitationItem.ID)
            .ToHashSet();
    }

    /// <summary>
    /// Invitation item IDs linked to a completed Cancellation instance
    /// (<c>PROCESS_ISSUED</c>) or a Change instance that has reached CO
    /// (<c>PROCESS_STARTED</c> or <c>PROCESS_ISSUED</c>). Used when
    /// <see cref="InvitationItem.ApplicationProfileInstances"/> is not loaded
    /// (e.g. Person ListView Active invitations).
    /// </summary>
    public static HashSet<Guid> LoadClosedInvitationItemIds(IObjectSpace? objectSpace) =>
        LoadClosedInvitationItemIds(objectSpace, invitationItemIds: null);

    public static HashSet<Guid> LoadClosedInvitationItemIds(
        IObjectSpace? objectSpace,
        IReadOnlyCollection<Guid>? invitationItemIds)
    {
        if (objectSpace == null)
            return [];
        if (invitationItemIds != null && invitationItemIds.Count == 0)
            return [];

        var cancelFamily = ApplicationProfileActionFamily.Cancellation;
        var changeFamily = ApplicationProfileActionFamily.Change;
        var started = ApplicationProfileInstanceProgressStateCodes.ProcessStarted;
        var issued = ApplicationProfileInstanceProgressStateCodes.ProcessIssued;
        var query = objectSpace.GetObjectsQuery<InvitationItem>()
            .Where(i => i.ApplicationProfileInstances.Any(a =>
                a.ApplicationProfile != null
                && ((a.ApplicationProfile.ActionFamily == cancelFamily
                        && a.LatestPrimaryStateCode == issued)
                    || (a.ApplicationProfile.ActionFamily == changeFamily
                        && (a.LatestPrimaryStateCode == started
                            || a.LatestPrimaryStateCode == issued)))));
        if (invitationItemIds != null)
            query = query.Where(i => invitationItemIds.Contains(i.ID));

        return query.Select(i => i.ID).ToHashSet();
    }

    /// <summary>
    /// Invitation item IDs linked to a completed Cancellation instance (<c>PROCESS_ISSUED</c>).
    /// </summary>
    public static HashSet<Guid> LoadCancelledInvitationItemIds(
        IObjectSpace? objectSpace,
        IReadOnlyCollection<Guid>? invitationItemIds) =>
        LoadInvitationItemIdsForFamily(
            objectSpace,
            invitationItemIds,
            ApplicationProfileActionFamily.Cancellation);

    /// <summary>
    /// Invitation item IDs linked to a Change instance at CO belgisi alyndy
    /// (<c>PROCESS_STARTED</c>) or <c>PROCESS_ISSUED</c>.
    /// Does not exclude cancelled — callers should prefer cancelled when both apply.
    /// </summary>
    public static HashSet<Guid> LoadChangedInvitationItemIds(
        IObjectSpace? objectSpace,
        IReadOnlyCollection<Guid>? invitationItemIds) =>
        LoadInvitationItemIdsForFamily(
            objectSpace,
            invitationItemIds,
            ApplicationProfileActionFamily.Change);

    private static HashSet<Guid> LoadInvitationItemIdsForFamily(
        IObjectSpace? objectSpace,
        IReadOnlyCollection<Guid>? invitationItemIds,
        ApplicationProfileActionFamily family)
    {
        if (objectSpace == null)
            return [];
        if (invitationItemIds != null && invitationItemIds.Count == 0)
            return [];

        var started = ApplicationProfileInstanceProgressStateCodes.ProcessStarted;
        var issued = ApplicationProfileInstanceProgressStateCodes.ProcessIssued;
        var query = objectSpace.GetObjectsQuery<InvitationItem>();
        if (family == ApplicationProfileActionFamily.Change)
        {
            query = query.Where(i => i.ApplicationProfileInstances.Any(a =>
                a.ApplicationProfile != null
                && a.ApplicationProfile.ActionFamily == family
                && (a.LatestPrimaryStateCode == started || a.LatestPrimaryStateCode == issued)));
        }
        else
        {
            query = query.Where(i => i.ApplicationProfileInstances.Any(a =>
                a.ApplicationProfile != null
                && a.ApplicationProfile.ActionFamily == family
                && a.LatestPrimaryStateCode == issued));
        }

        if (invitationItemIds != null)
            query = query.Where(i => invitationItemIds.Contains(i.ID));

        return query.Select(i => i.ID).ToHashSet();
    }

    /// <summary>
    /// Visa IDs linked to a completed Cancellation or Change instance.
    /// Same purpose as <see cref="LoadClosedInvitationItemIds"/> for Person ListView active visas.
    /// </summary>
    public static HashSet<Guid> LoadClosedVisaIds(
        IObjectSpace? objectSpace,
        IReadOnlyCollection<Guid>? visaIds)
    {
        if (objectSpace == null)
            return [];
        if (visaIds != null && visaIds.Count == 0)
            return [];

        var cancelFamily = ApplicationProfileActionFamily.Cancellation;
        var changeFamily = ApplicationProfileActionFamily.Change;
        var started = ApplicationProfileInstanceProgressStateCodes.ProcessStarted;
        var issued = ApplicationProfileInstanceProgressStateCodes.ProcessIssued;
        var query = objectSpace.GetObjectsQuery<Visa>()
            .Where(v => v.ApplicationProfileInstances.Any(a =>
                a.ApplicationProfile != null
                && ((a.ApplicationProfile.ActionFamily == cancelFamily
                        && a.LatestPrimaryStateCode == issued)
                    || (a.ApplicationProfile.ActionFamily == changeFamily
                        && (a.LatestPrimaryStateCode == started
                            || a.LatestPrimaryStateCode == issued)))));
        if (visaIds != null)
            query = query.Where(v => visaIds.Contains(v.ID));

        return query.Select(v => v.ID).ToHashSet();
    }

    
    /// <summary>
    /// Work-permit item IDs linked to a completed Cancellation instance (<c>PROCESS_ISSUED</c>).
    /// </summary>
    public static HashSet<Guid> LoadCancelledWorkPermitItemIds(
        IObjectSpace? objectSpace,
        IReadOnlyCollection<Guid>? workPermitItemIds) =>
        LoadWorkPermitItemIdsForFamily(
            objectSpace,
            workPermitItemIds,
            ApplicationProfileActionFamily.Cancellation);

    /// <summary>
    /// Work-permit item IDs linked to a Change instance at CO belgisi alyndy
    /// (<c>PROCESS_STARTED</c>) or <c>PROCESS_ISSUED</c>.
    /// </summary>
    public static HashSet<Guid> LoadChangedWorkPermitItemIds(
        IObjectSpace? objectSpace,
        IReadOnlyCollection<Guid>? workPermitItemIds) =>
        LoadWorkPermitItemIdsForFamily(
            objectSpace,
            workPermitItemIds,
            ApplicationProfileActionFamily.Change);

    private static HashSet<Guid> LoadWorkPermitItemIdsForFamily(
        IObjectSpace? objectSpace,
        IReadOnlyCollection<Guid>? workPermitItemIds,
        ApplicationProfileActionFamily family)
    {
        if (objectSpace == null)
            return [];
        if (workPermitItemIds != null && workPermitItemIds.Count == 0)
            return [];

        var started = ApplicationProfileInstanceProgressStateCodes.ProcessStarted;
        var issued = ApplicationProfileInstanceProgressStateCodes.ProcessIssued;
        var query = objectSpace.GetObjectsQuery<WorkPermitItem>();
        if (family == ApplicationProfileActionFamily.Change)
        {
            query = query.Where(w => w.ApplicationProfileInstances.Any(a =>
                a.ApplicationProfile != null
                && a.ApplicationProfile.ActionFamily == family
                && (a.LatestPrimaryStateCode == started || a.LatestPrimaryStateCode == issued)));
        }
        else
        {
            query = query.Where(w => w.ApplicationProfileInstances.Any(a =>
                a.ApplicationProfile != null
                && a.ApplicationProfile.ActionFamily == family
                && a.LatestPrimaryStateCode == issued));
        }

        if (workPermitItemIds != null)
            query = query.Where(w => workPermitItemIds.Contains(w.ID));

        return query.Select(w => w.ID).ToHashSet();
    }

    /// <summary>
    /// Work-permit item IDs linked to a completed Cancellation or Change instance.
    /// </summary>
    public static HashSet<Guid> LoadClosedWorkPermitItemIds(
        IObjectSpace? objectSpace,
        IReadOnlyCollection<Guid>? workPermitItemIds)
    {
        if (objectSpace == null)
            return [];
        if (workPermitItemIds != null && workPermitItemIds.Count == 0)
            return [];

        var cancelFamily = ApplicationProfileActionFamily.Cancellation;
        var changeFamily = ApplicationProfileActionFamily.Change;
        var started = ApplicationProfileInstanceProgressStateCodes.ProcessStarted;
        var issued = ApplicationProfileInstanceProgressStateCodes.ProcessIssued;
        var query = objectSpace.GetObjectsQuery<WorkPermitItem>()
            .Where(w => w.ApplicationProfileInstances.Any(a =>
                a.ApplicationProfile != null
                && ((a.ApplicationProfile.ActionFamily == cancelFamily
                        && a.LatestPrimaryStateCode == issued)
                    || (a.ApplicationProfile.ActionFamily == changeFamily
                        && (a.LatestPrimaryStateCode == started
                            || a.LatestPrimaryStateCode == issued)))));
        if (workPermitItemIds != null)
            query = query.Where(w => workPermitItemIds.Contains(w.ID));

        return query.Select(w => w.ID).ToHashSet();
    }

    /// <summary>
    /// True when the invitation line is cancelled, changed, or already used for a visa.
    /// </summary>
    public static bool IsClosedOrUsed(InvitationItem? item) =>
        IsCancelled(item) || IsChanged(item) || IsUsed(item);

    public static bool IsCancelled(Visa? visa) =>
        HasCompletedFamily(visa?.ApplicationProfileInstances, ApplicationProfileActionFamily.Cancellation);

    public static bool IsChanged(Visa? visa) =>
        !IsCancelled(visa)
        && HasCompletedFamily(visa?.ApplicationProfileInstances, ApplicationProfileActionFamily.Change);

    public static bool IsCancelled(WorkPermitItem? item) =>
        HasCompletedFamily(item?.ApplicationProfileInstances, ApplicationProfileActionFamily.Cancellation);

    public static bool IsChanged(WorkPermitItem? item) =>
        !IsCancelled(item)
        && HasCompletedFamily(item?.ApplicationProfileInstances, ApplicationProfileActionFamily.Change);

    public static bool IsCancelled(BorderZoneItem? item) =>
        HasCompletedFamily(item?.ApplicationProfileInstances, ApplicationProfileActionFamily.Cancellation);

    public static bool IsChanged(BorderZoneItem? item) =>
        !IsCancelled(item)
        && HasCompletedFamily(item?.ApplicationProfileInstances, ApplicationProfileActionFamily.Change);

    public static bool IsCancelled(BorderZone? zone) =>
        zone?.BorderZoneItems != null && zone.BorderZoneItems.Any(IsCancelled);

    public static bool HasCompletedFamily(
        IEnumerable<ApplicationProfileInstance>? instances,
        ApplicationProfileActionFamily family)
    {
        if (instances == null)
            return false;

        foreach (var instance in instances)
        {
            if (instance?.ApplicationProfile?.ActionFamily != family)
                continue;
            if (family == ApplicationProfileActionFamily.Change)
            {
                if (IsChangeInEffect(instance))
                    return true;
            }
            else if (IsProcessIssued(instance))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Change profiles hide Issued and stay on CO belgisi alyndy
    /// (<c>PROCESS_STARTED</c>). A linked document is changed at that step,
    /// and also when an older row is stored as <c>PROCESS_ISSUED</c>.
    /// </summary>
    public static bool IsChangeInEffect(ApplicationProfileInstance? instance) =>
        instance != null && IsChangeInEffect(PrimaryStateCode(instance));

    public static bool IsChangeInEffect(string? stateCode)
    {
        var code = stateCode?.Trim();
        return string.Equals(code, ApplicationProfileInstanceProgressStateCodes.ProcessStarted, StringComparison.OrdinalIgnoreCase)
            || string.Equals(code, ApplicationProfileInstanceProgressStateCodes.ProcessIssued, StringComparison.OrdinalIgnoreCase);
    }

    public static bool IsProcessIssued(ApplicationProfileInstance? instance)
    {
        if (instance == null)
            return false;

        return string.Equals(
            PrimaryStateCode(instance)?.Trim(),
            ApplicationProfileInstanceProgressStateCodes.ProcessIssued,
            StringComparison.OrdinalIgnoreCase);
    }

    private static string? PrimaryStateCode(ApplicationProfileInstance instance)
    {
        var code = instance.LatestPrimaryStateCode;
        if (string.IsNullOrWhiteSpace(code))
            code = instance.LatestProgress?.State?.Code;
        return code;
    }

    /// <summary>
    /// EF-translatable: skip-nav Cancellation instance at PROCESS_ISSUED.
    /// Do not use <see cref="IsCancelled(Visa)"/> inside <c>IQueryable</c> — it is [NotMapped].
    /// </summary>
    public static IQueryable<Visa> WhereVisaNotCancelled(IQueryable<Visa> query)
    {
        var family = ApplicationProfileActionFamily.Cancellation;
        var issued = ApplicationProfileInstanceProgressStateCodes.ProcessIssued;
        return query.Where(v => !v.ApplicationProfileInstances.Any(a =>
            a.ApplicationProfile != null
            && a.ApplicationProfile.ActionFamily == family
            && a.LatestPrimaryStateCode == issued));
    }

    public static IQueryable<Visa> WhereVisaNotChanged(IQueryable<Visa> query)
    {
        var family = ApplicationProfileActionFamily.Change;
        var started = ApplicationProfileInstanceProgressStateCodes.ProcessStarted;
        var issued = ApplicationProfileInstanceProgressStateCodes.ProcessIssued;
        return query.Where(v => !v.ApplicationProfileInstances.Any(a =>
            a.ApplicationProfile != null
            && a.ApplicationProfile.ActionFamily == family
            && (a.LatestPrimaryStateCode == started || a.LatestPrimaryStateCode == issued)));
    }

    public static IQueryable<InvitationItem> WhereInvitationItemNotCancelled(IQueryable<InvitationItem> query)
    {
        var family = ApplicationProfileActionFamily.Cancellation;
        var issued = ApplicationProfileInstanceProgressStateCodes.ProcessIssued;
        return query.Where(i => !i.ApplicationProfileInstances.Any(a =>
            a.ApplicationProfile != null
            && a.ApplicationProfile.ActionFamily == family
            && a.LatestPrimaryStateCode == issued));
    }

    public static IQueryable<InvitationItem> WhereInvitationItemNotChanged(IQueryable<InvitationItem> query)
    {
        var family = ApplicationProfileActionFamily.Change;
        var started = ApplicationProfileInstanceProgressStateCodes.ProcessStarted;
        var issued = ApplicationProfileInstanceProgressStateCodes.ProcessIssued;
        return query.Where(i => !i.ApplicationProfileInstances.Any(a =>
            a.ApplicationProfile != null
            && a.ApplicationProfile.ActionFamily == family
            && (a.LatestPrimaryStateCode == started || a.LatestPrimaryStateCode == issued)));
    }

    public static IQueryable<InvitationItem> WhereInvitationItemNotUsed(IQueryable<InvitationItem> query) =>
        query.Where(i => i.IssuedVisa == null);

    public static IQueryable<InvitationItem> WhereInvitationItemUsed(IQueryable<InvitationItem> query) =>
        query.Where(i => i.IssuedVisa != null);

    public static IQueryable<WorkPermitItem> WhereWorkPermitItemNotCancelled(IQueryable<WorkPermitItem> query)
    {
        var family = ApplicationProfileActionFamily.Cancellation;
        var issued = ApplicationProfileInstanceProgressStateCodes.ProcessIssued;
        return query.Where(w => !w.ApplicationProfileInstances.Any(a =>
            a.ApplicationProfile != null
            && a.ApplicationProfile.ActionFamily == family
            && a.LatestPrimaryStateCode == issued));
    }

    public static IQueryable<WorkPermitItem> WhereWorkPermitItemNotChanged(IQueryable<WorkPermitItem> query)
    {
        var family = ApplicationProfileActionFamily.Change;
        var started = ApplicationProfileInstanceProgressStateCodes.ProcessStarted;
        var issued = ApplicationProfileInstanceProgressStateCodes.ProcessIssued;
        return query.Where(w => !w.ApplicationProfileInstances.Any(a =>
            a.ApplicationProfile != null
            && a.ApplicationProfile.ActionFamily == family
            && (a.LatestPrimaryStateCode == started || a.LatestPrimaryStateCode == issued)));
    }
}
