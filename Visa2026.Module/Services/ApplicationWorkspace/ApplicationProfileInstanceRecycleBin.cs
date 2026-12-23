using System;
using System.Collections.Generic;
using System.Linq;
using DevExpress.ExpressApp;
using DevExpress.ExpressApp.EFCore;
using DevExpress.Persistent.BaseImpl.EF;
using Microsoft.EntityFrameworkCore;
using Visa2026.Module.BusinessObjects;

namespace Visa2026.Module.Services.ApplicationWorkspace;

/// <summary>
/// Soft-deleted application profile instances. Officers can restore a case for seven days.
/// Permanent removal is a separate action and stays disabled until those seven days have passed.
/// </summary>
public static class ApplicationProfileInstanceRecycleBin
{
    public const int RetentionDays = 7;

    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<IObjectSpace, HashSet<Guid>> Sending = new();

    public sealed record Row(
        Guid Id,
        string Number,
        string? ProfileName,
        DateTime? DeletedOnUtc,
        IReadOnlyList<string> People);

    public enum ListSort
    {
        DeletedNewest = 0,
        DeletedOldest = 1,
        NumberAscending = 2,
        NumberDescending = 3,
        ProfileAscending = 4,
    }

    public static bool CanPurge(DateTime? deletedOnUtc, DateTime utcNow) =>
        deletedOnUtc.HasValue && utcNow >= deletedOnUtc.Value.AddDays(RetentionDays);

    public static int DaysUntilPurge(DateTime? deletedOnUtc, DateTime utcNow)
    {
        if (!deletedOnUtc.HasValue)
            return RetentionDays;
        if (CanPurge(deletedOnUtc, utcNow))
            return 0;

        var days = (int)Math.Ceiling((deletedOnUtc.Value.AddDays(RetentionDays) - utcNow).TotalDays);
        return days < 1 ? 1 : days;
    }

    public static bool IsSendingToBin(IObjectSpace? objectSpace, Guid instanceId)
    {
        if (objectSpace == null || instanceId == Guid.Empty)
            return false;

        return Sending.TryGetValue(objectSpace, out var ids) && ids.Contains(instanceId);
    }

    /// <summary>
    /// True while this case is in the delete that sends it to the bin.
    /// A later edit in the same object space is not exempt.
    /// </summary>
    public static bool IsRecycling(IObjectSpace? objectSpace, ApplicationProfileInstance? instance) =>
        instance != null
        && objectSpace != null
        && IsSendingToBin(objectSpace, instance.ID)
        && (objectSpace.IsObjectToDelete(instance) || instance.GCRecord != 0);

    public static bool TryBegin(IObjectSpace objectSpace, ApplicationProfileInstance instance)
    {
        if (objectSpace == null || instance == null || instance.ID == Guid.Empty)
            return false;

        var ids = Sending.GetOrCreateValue(objectSpace);
        if (!ids.Add(instance.ID))
            return false;

        if (instance.RecycleBinDeletedOnUtc == null)
            instance.RecycleBinDeletedOnUtc = DateTime.UtcNow;
        return true;
    }

    /// <summary>
    /// Hides the case graph and marks the case. Does not commit.
    /// Call before <see cref="IObjectSpace.Delete(object)"/> on the instance.
    /// </summary>
    public static void Prepare(IObjectSpace objectSpace, ApplicationProfileInstance instance)
    {
        if (!TryBegin(objectSpace, instance))
            return;

        HideOwnedChildren(objectSpace, instance.ID);
        if (instance.GCRecord == 0)
            instance.GCRecord = 1;
    }

    public static IReadOnlyList<Row> List(IObjectSpace objectSpace)
    {
        if (objectSpace is not EFCoreObjectSpace { DbContext: Visa2026EFCoreDbContext db })
            return Array.Empty<Row>();

        var instances = db.ApplicationProfileInstances
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(instance => instance.GCRecord != 0)
            .OrderBy(instance => instance.RecycleBinDeletedOnUtc == null)
            .ThenByDescending(instance => instance.RecycleBinDeletedOnUtc)
            .ThenByDescending(instance => instance.FullApplicationNumber)
            .Select(instance => new
            {
                instance.ID,
                instance.FullApplicationNumber,
                instance.ApplicationNumber,
                ProfileName = instance.ApplicationProfile != null ? instance.ApplicationProfile.Name : null,
                instance.RecycleBinDeletedOnUtc,
            })
            .ToList();

        var ids = instances.Select(instance => instance.ID).ToList();
        var people = ids.Count == 0
            ? new Dictionary<Guid, List<string>>()
            : PeopleOnCases(db, ids);

        return instances
            .Select(instance => new Row(
                instance.ID,
                FirstNonEmpty(instance.FullApplicationNumber, instance.ApplicationNumber, instance.ID.ToString()),
                instance.ProfileName,
                instance.RecycleBinDeletedOnUtc,
                people.TryGetValue(instance.ID, out var names) ? names : Array.Empty<string>()))
            .ToList();
    }

    public static bool Matches(Row row, string? query)
    {
        if (row == null || string.IsNullOrWhiteSpace(query))
            return true;

        var needle = query.Trim();
        if (Contains(row.Number, needle) || Contains(row.ProfileName, needle))
            return true;

        foreach (var name in row.People)
        {
            if (Contains(name, needle))
                return true;
        }

        return false;
    }

    public static IReadOnlyList<Row> FilterAndSort(
        IReadOnlyList<Row> rows,
        string? query,
        ListSort sort)
    {
        if (rows == null || rows.Count == 0)
            return Array.Empty<Row>();

        IEnumerable<Row> filtered = rows.Where(row => Matches(row, query));
        IOrderedEnumerable<Row> ordered = sort switch
        {
            ListSort.DeletedOldest => filtered
                .OrderBy(row => row.DeletedOnUtc == null)
                .ThenBy(row => row.DeletedOnUtc)
                .ThenBy(row => row.Number, StringComparer.OrdinalIgnoreCase),
            ListSort.NumberAscending => filtered
                .OrderBy(row => row.Number, StringComparer.OrdinalIgnoreCase)
                .ThenByDescending(row => row.DeletedOnUtc),
            ListSort.NumberDescending => filtered
                .OrderByDescending(row => row.Number, StringComparer.OrdinalIgnoreCase)
                .ThenByDescending(row => row.DeletedOnUtc),
            ListSort.ProfileAscending => filtered
                .OrderBy(row => row.ProfileName ?? string.Empty, StringComparer.OrdinalIgnoreCase)
                .ThenBy(row => row.DeletedOnUtc == null)
                .ThenByDescending(row => row.DeletedOnUtc)
                .ThenBy(row => row.Number, StringComparer.OrdinalIgnoreCase),
            _ => filtered
                .OrderBy(row => row.DeletedOnUtc == null)
                .ThenByDescending(row => row.DeletedOnUtc)
                .ThenByDescending(row => row.Number, StringComparer.OrdinalIgnoreCase),
        };

        return ordered.ToList();
    }

    private static bool Contains(string? value, string needle) =>
        !string.IsNullOrEmpty(value)
        && value.Contains(needle, StringComparison.OrdinalIgnoreCase);

    private static Dictionary<Guid, List<string>> PeopleOnCases(Visa2026EFCoreDbContext db, IReadOnlyList<Guid> ids)
    {
        return db.ApplicationProfileInstances
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(instance => ids.Contains(instance.ID))
            .SelectMany(instance => instance.People
                .Where(person => person.GCRecord == 0)
                .Select(person => new
                {
                    InstanceId = instance.ID,
                    person.LastName,
                    person.FirstName,
                    person.MiddleName,
                }))
            .AsEnumerable()
            .GroupBy(person => person.InstanceId)
            .ToDictionary(
                group => group.Key,
                group => group
                    .OrderBy(person => person.LastName)
                    .ThenBy(person => person.FirstName)
                    .ThenBy(person => person.MiddleName)
                    .Select(person => ApplicationListLinkedPeople.FormatName(
                        person.FirstName,
                        person.MiddleName,
                        person.LastName))
                    .Where(name => name != "—")
                    .Distinct()
                    .ToList());
    }

    public static void Restore(IObjectSpace objectSpace, Guid instanceId)
    {
        if (objectSpace is not EFCoreObjectSpace { DbContext: { } db })
            throw new InvalidOperationException("Recycle bin restore needs the EF Core object space.");

        ApplicationProfileInstanceRecycleBinGraph.Restore(db, instanceId);
        objectSpace.Refresh();
        var instance = objectSpace.GetObjectByKey<ApplicationProfileInstance>(instanceId);
        if (instance == null)
            return;

        ApplicationLatestProgressSyncHelper.Sync(instance, objectSpace);
        if (objectSpace.IsModified)
            objectSpace.CommitChanges();
    }

    public static void Purge(IObjectSpace objectSpace, Guid instanceId, DateTime utcNow)
    {
        if (objectSpace is not EFCoreObjectSpace { DbContext: { } db })
            throw new InvalidOperationException("Recycle bin removal needs the EF Core object space.");

        var deletedOn = db.Set<ApplicationProfileInstance>()
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(instance => instance.ID == instanceId)
            .Select(instance => instance.RecycleBinDeletedOnUtc)
            .FirstOrDefault();
        if (!CanPurge(deletedOn, utcNow))
            throw new UserFriendlyException("This case can be removed from the recycle bin after 7 days.");

        ApplicationProfileInstanceRecycleBinGraph.Purge(db, instanceId);
        objectSpace.Refresh();
    }

    private static void HideOwnedChildren(IObjectSpace objectSpace, Guid instanceId)
    {
        Hide(objectSpace.GetObjectsQuery<ApplicationProfileInstanceProgressFile>()
            .Where(file => file.Progress != null
                && file.Progress.ApplicationProfileInstance != null
                && file.Progress.ApplicationProfileInstance.ID == instanceId));
        Hide(objectSpace.GetObjectsQuery<ApplicationProfileInstanceProgress>()
            .Where(progress => progress.ApplicationProfileInstance != null
                && progress.ApplicationProfileInstance.ID == instanceId));
        Hide(objectSpace.GetObjectsQuery<ApplicationProfileInstanceExclusionPerson>()
            .Where(person => person.Exclusion != null
                && person.Exclusion.ApplicationProfileInstanceId == instanceId));
        Hide(objectSpace.GetObjectsQuery<ApplicationProfileInstanceExclusion>()
            .Where(exclusion => exclusion.ApplicationProfileInstanceId == instanceId));
        Hide(objectSpace.GetObjectsQuery<ApplicationProfileInstancePersonResolvedLink>()
            .Where(link => link.ApplicationProfileInstanceId == instanceId));
        Hide(objectSpace.GetObjectsQuery<ApplicationProfileInstancePersonRequestedLocation>()
            .Where(location => location.ApplicationProfileInstanceId == instanceId));
        Hide(objectSpace.GetObjectsQuery<ApplicationProfileInstancePersonAddress2Note>()
            .Where(note => note.ApplicationProfileInstanceId == instanceId));
        Hide(objectSpace.GetObjectsQuery<ApplicationProfileInstanceApprovalLegSnapshot>()
            .Where(snapshot => snapshot.ApplicationProfileInstanceId == instanceId));
        Hide(objectSpace.GetObjectsQuery<InvitationAddress>()
            .Where(address => address.ApplicationProfileInstanceId == instanceId));
        Hide(objectSpace.GetObjectsQuery<InvitationItem>()
            .Where(item => item.Invitation != null
                && item.Invitation.ApplicationProfileInstance != null
                && item.Invitation.ApplicationProfileInstance.ID == instanceId));
        Hide(objectSpace.GetObjectsQuery<Invitation>()
            .Where(invitation => invitation.ApplicationProfileInstance != null
                && invitation.ApplicationProfileInstance.ID == instanceId));
        Hide(objectSpace.GetObjectsQuery<WorkPermitItem>()
            .Where(item => item.WorkPermit != null
                && item.WorkPermit.ApplicationProfileInstance != null
                && item.WorkPermit.ApplicationProfileInstance.ID == instanceId));
        Hide(objectSpace.GetObjectsQuery<WorkPermit>()
            .Where(permit => permit.ApplicationProfileInstance != null
                && permit.ApplicationProfileInstance.ID == instanceId));
        Hide(objectSpace.GetObjectsQuery<BorderZoneItem>()
            .Where(item => item.BorderZone != null
                && item.BorderZone.ApplicationProfileInstance != null
                && item.BorderZone.ApplicationProfileInstance.ID == instanceId));
        Hide(objectSpace.GetObjectsQuery<BorderZone>()
            .Where(zone => zone.ApplicationProfileInstance != null
                && zone.ApplicationProfileInstance.ID == instanceId));
        Hide(objectSpace.GetObjectsQuery<RejectionItem>()
            .Where(item => item.Rejection != null
                && item.Rejection.ApplicationProfileInstance != null
                && item.Rejection.ApplicationProfileInstance.ID == instanceId));
        Hide(objectSpace.GetObjectsQuery<Rejection>()
            .Where(rejection => rejection.ApplicationProfileInstance != null
                && rejection.ApplicationProfileInstance.ID == instanceId));
        Hide(objectSpace.GetObjectsQuery<Visa>()
            .Where(visa => visa.IssuingApplicationProfileInstance != null
                && visa.IssuingApplicationProfileInstance.ID == instanceId));
        Hide(objectSpace.GetObjectsQuery<WorkPermitLocationGrant>()
            .Where(grant => grant.ApplicationProfileInstance != null
                && grant.ApplicationProfileInstance.ID == instanceId));
    }

    private static void Hide<T>(IQueryable<T> rows) where T : BaseObject
    {
        foreach (var row in rows.ToList())
        {
            if (row.GCRecord == 0)
                row.GCRecord = 1;
        }
    }

    private static string FirstNonEmpty(params string?[] values)
    {
        foreach (var value in values)
        {
            if (!string.IsNullOrWhiteSpace(value))
                return value.Trim();
        }

        return string.Empty;
    }
}
