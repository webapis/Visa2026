using System;
using System.Collections.Generic;
using System.Linq;
using DevExpress.ExpressApp;
using DevExpress.ExpressApp.EFCore;
using DevExpress.Persistent.BaseImpl.EF;
using Microsoft.EntityFrameworkCore;
using Visa2026.Module.BusinessObjects;
using Visa2026.Module.Services;
using Visa2026.Module.Services.MigrationImport;

namespace Visa2026.Module.Services.ApplicationPersonRoster;

/// <summary>
/// Auto-resolves person-related links onto <see cref="ApplicationProfileInstancePersonResolvedLink"/>
/// per plan §10.1: RequirePerson* gate, sticky LinkedObjectId, toggle-off keeps existing.
/// </summary>
public static class ApplicationProfileInstancePersonResolver
{
    public static IReadOnlyList<(ApplicationProfileInstancePersonLinkKind Kind, object? Entity)> RefreshResolvedLinks(
        IObjectSpace objectSpace,
        ApplicationProfileInstance application,
        Person person)
    {
        if (objectSpace == null || application == null || person == null)
            return [];

        var trackedPerson = person.ID != Guid.Empty
            ? objectSpace.GetObject(person) ?? person
            : person;
        var trackedApplication = application.ID != Guid.Empty
            ? objectSpace.GetObject(application) ?? application
            : application;

        if (trackedPerson == null)
            return [];

        if (ApplicationProfileInstancePersonRosterLockHelper.AreResolvedLinksLocked(trackedApplication))
            return [];

        EnsureApplicationProfileLoaded(objectSpace, trackedApplication);

        var existing = LoadLinks(objectSpace, trackedApplication, trackedPerson.ID);
        existing = DropUsedInvitationLinksOnCancel(objectSpace, trackedApplication, existing);
        ApplicationProfileInstanceChildMembership.SyncFromResolvedLinks(objectSpace, trackedApplication, existing);
        // Import pins PersonInApplication snapshots (Passport/Visa/WorkPermitItem). Do not attach
        // today's PersonCurrentItems / latest-N onto historical application types.
        if (MigrationImportContext.IsDataImport)
            return [];
        var candidates = ResolveEntities(objectSpace, trackedPerson, trackedApplication);
        foreach (var (kind, linkedObjectId) in CollectMissingAutoLinks(trackedApplication, existing, candidates))
        {
            var link = objectSpace.CreateObject<ApplicationProfileInstancePersonResolvedLink>();
            link.ApplicationProfileInstance = trackedApplication;
            link.Person = trackedPerson;
            link.LinkKind = kind;
            link.LinkSlotIndex = 1;
            link.LinkedObjectId = linkedObjectId;
            trackedApplication.PersonResolvedLinks?.Add(link);
            ApplicationProfileInstanceChildMembership.Add(objectSpace, trackedApplication, kind, linkedObjectId);
        }

        return candidates;
    }

    /// <summary>
    /// Instance <see cref="ApplicationProfileInstance.ApplicationProfile"/> uses a backing field,
    /// so a fresh ObjectSpace GetObjectByKey often leaves Last-N at the default of 1.
    /// Loads the profile from the shadow FK — does not ReloadObject the instance
    /// (that would drop an in-memory People add on first Link).
    /// </summary>
    public static bool EnsureApplicationProfileLoaded(
        IObjectSpace? objectSpace,
        ApplicationProfileInstance? application)
    {
        if (application?.ApplicationProfile != null)
            return true;
        if (objectSpace == null || application == null)
            return false;

        var profileId = TryGetApplicationProfileId(objectSpace, application);
        if (profileId is not Guid id || id == Guid.Empty)
            return false;

        application.ApplicationProfile = objectSpace.GetObjectByKey<ApplicationProfile>(id);
        return application.ApplicationProfile != null;
    }

    public static Guid? TryGetApplicationProfileId(
        IObjectSpace? objectSpace,
        ApplicationProfileInstance? application)
    {
        if (application?.ApplicationProfile != null)
            return application.ApplicationProfile.ID;
        if (objectSpace is not EFCoreObjectSpace { DbContext: { } db } || application == null)
            return null;

        var entry = db.Entry(application);
        if (entry.State == EntityState.Detached)
            return null;

        var property = entry.Properties.FirstOrDefault(p =>
            string.Equals(p.Metadata.Name, "ApplicationProfileID", StringComparison.OrdinalIgnoreCase));
        return property?.CurrentValue is Guid id && id != Guid.Empty ? id : null;
    }

    public static IList<ApplicationProfileInstancePersonResolvedLink> LoadLinks(
        IObjectSpace objectSpace,
        Guid applicationId,
        Guid personId)
    {
        if (objectSpace == null || applicationId == Guid.Empty || personId == Guid.Empty)
            return [];

        var application = objectSpace.GetObjectByKey<ApplicationProfileInstance>(applicationId);
        return LoadLinks(objectSpace, application, personId);
    }

    public static IList<ApplicationProfileInstancePersonResolvedLink> LoadLinks(
        IObjectSpace objectSpace,
        ApplicationProfileInstance? application,
        Guid personId)
    {
        if (objectSpace == null || personId == Guid.Empty)
            return [];

        var applicationId = application?.ID ?? Guid.Empty;
        var fromQuery = applicationId == Guid.Empty
            ? []
            : objectSpace.GetObjectsQuery<ApplicationProfileInstancePersonResolvedLink>()
                .Where(l => l.ApplicationProfileInstanceId == applicationId && l.PersonId == personId)
                .ToList();

        return MergeTrackedLinks(fromQuery, application, personId);
    }

    /// <summary>
    /// Relink creates links in-memory before Commit. The query does not see those rows yet,
    /// so a second Ensure would pin the same visa twice.
    /// </summary>
    public static IList<ApplicationProfileInstancePersonResolvedLink> MergeTrackedLinks(
        IEnumerable<ApplicationProfileInstancePersonResolvedLink>? fromQuery,
        ApplicationProfileInstance? application,
        Guid personId)
    {
        var links = (fromQuery ?? []).Where(l => l != null).ToList();
        if (application?.PersonResolvedLinks == null || personId == Guid.Empty)
            return links;

        foreach (var link in application.PersonResolvedLinks)
        {
            if (link == null || !BelongsToPerson(link, personId))
                continue;
            if (links.Any(l => SameResolvedLink(l, link)))
                continue;
            links.Add(link);
        }

        return links;
    }

    public static int RemoveDuplicateResolvedLinks(
        IObjectSpace objectSpace,
        ApplicationProfileInstance application,
        Person person)
    {
        if (objectSpace == null || application == null || person == null || person.ID == Guid.Empty)
            return 0;

        var links = LoadLinks(objectSpace, application, person.ID);
        var seen = new HashSet<(ApplicationProfileInstancePersonLinkKind Kind, Guid LinkedObjectId)>();
        var removed = 0;
        foreach (var link in links)
        {
            if (link.LinkKind is not { } kind
                || link.LinkedObjectId is not Guid linkedId
                || linkedId == Guid.Empty)
                continue;

            if (seen.Add((kind, linkedId)))
                continue;

            application.PersonResolvedLinks?.Remove(link);
            objectSpace.Delete(link);
            removed++;
        }

        return removed;
    }

    /// <summary>
    /// Cancel-invitation Relink drops pins that already have an issued visa.
    /// Officers still keep expired unused pins they added by hand.
    /// </summary>
    public static bool ShouldDropUsedInvitationLinkOnCancelRelink(ApplicationProfileInstance? application) =>
        ApplicationProfileInstancePersonValidItems.EnforceOfficerLinkValidity
        && ApplicationProfileConfigurationResolver.ShowInvitationItemIsCancelled(application);

    private static IList<ApplicationProfileInstancePersonResolvedLink> DropUsedInvitationLinksOnCancel(
        IObjectSpace objectSpace,
        ApplicationProfileInstance application,
        IList<ApplicationProfileInstancePersonResolvedLink> links)
    {
        if (objectSpace == null || application == null || links == null || links.Count == 0)
            return links ?? [];
        if (!ShouldDropUsedInvitationLinkOnCancelRelink(application))
            return links;

        var usedIds = IssuedDocumentLifecycle.LoadUsedInvitationItemIds(objectSpace);
        if (usedIds.Count == 0)
            return links;

        var remaining = new List<ApplicationProfileInstancePersonResolvedLink>();
        foreach (var link in links)
        {
            if (link == null)
                continue;
            if (link.LinkKind != ApplicationProfileInstancePersonLinkKind.InvitationItem
                || link.LinkedObjectId is not Guid id
                || id == Guid.Empty
                || !usedIds.Contains(id))
            {
                remaining.Add(link);
                continue;
            }

            application.PersonResolvedLinks?.Remove(link);
            ApplicationProfileInstanceChildMembership.Remove(
                application,
                ApplicationProfileInstancePersonLinkKind.InvitationItem,
                id,
                objectSpace);
            objectSpace.Delete(link);
        }

        return remaining;
    }

    private static bool BelongsToPerson(ApplicationProfileInstancePersonResolvedLink link, Guid personId) =>
        link.PersonId == personId || link.Person?.ID == personId;

    private static bool SameResolvedLink(
        ApplicationProfileInstancePersonResolvedLink left,
        ApplicationProfileInstancePersonResolvedLink right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left.ID != Guid.Empty && left.ID == right.ID)
            return true;
        return left.LinkKind == right.LinkKind
            && left.LinkedObjectId is Guid leftId
            && right.LinkedObjectId == leftId
            && leftId != Guid.Empty;
    }

    /// <summary>
    /// Whether the instance profile (or Type fallback) allows new auto-links of this kind.
    /// Existing sticky links are kept even when this returns false (§10.1 #12).
    /// </summary>
    public static bool IsAutoLinkEnabled(ApplicationProfileInstance? application, ApplicationProfileInstancePersonLinkKind kind) =>
        kind switch
        {
            ApplicationProfileInstancePersonLinkKind.Passport =>
                ApplicationProfileConfigurationResolver.ShowPreviousPassport(application),
            ApplicationProfileInstancePersonLinkKind.Visa =>
                ApplicationProfileConfigurationResolver.ShowCurrentVisa(application),
            ApplicationProfileInstancePersonLinkKind.Education =>
                ApplicationProfileConfigurationResolver.ShowCurrentEducation(application),
            ApplicationProfileInstancePersonLinkKind.AddressOfResidence =>
                ApplicationProfileConfigurationResolver.ShowCurrentAddressOfResidence(application),
            ApplicationProfileInstancePersonLinkKind.Position =>
                ApplicationProfileConfigurationResolver.ShowCurrentPosition(application),
            ApplicationProfileInstancePersonLinkKind.WorkDuty =>
                ApplicationProfileConfigurationResolver.ShowCurrentWorkDuty(application),
            ApplicationProfileInstancePersonLinkKind.Salary =>
                ApplicationProfileConfigurationResolver.ShowCurrentSalary(application),
            ApplicationProfileInstancePersonLinkKind.MedicalRecord =>
                ApplicationProfileConfigurationResolver.ShowCurrentMedicalRecord(application),
            ApplicationProfileInstancePersonLinkKind.InvitationItem =>
                ApplicationProfileConfigurationResolver.ShowCurrentInvitationItem(application),
            ApplicationProfileInstancePersonLinkKind.WorkPermitItem =>
                ApplicationProfileConfigurationResolver.ShowCurrentWorkPermitItem(application),
            ApplicationProfileInstancePersonLinkKind.BorderZoneItem =>
                ApplicationProfileConfigurationResolver.RequirePersonBorderZoneItem(application),
            ApplicationProfileInstancePersonLinkKind.RejectionItem =>
                ApplicationProfileConfigurationResolver.RequirePersonRejectionItem(application),
            ApplicationProfileInstancePersonLinkKind.TravelHistory =>
                ApplicationProfileConfigurationResolver.RequirePersonTravelHistory(application),
            _ => false,
        };

    /// <summary>
    /// Returns kinds that should be created: required by profile, under Last-N for that kind,
    /// not already sticky-linked to that object, and a valid candidate exists.
    /// Never replaces an existing LinkedObjectId.
    /// </summary>
    public static IReadOnlyList<(ApplicationProfileInstancePersonLinkKind Kind, Guid LinkedObjectId)> CollectMissingAutoLinks(
        ApplicationProfileInstance? application,
        IEnumerable<ApplicationProfileInstancePersonResolvedLink> existingLinks,
        IEnumerable<(ApplicationProfileInstancePersonLinkKind Kind, object? Entity)> candidates)
    {
        var existingIdsByKind = new Dictionary<ApplicationProfileInstancePersonLinkKind, HashSet<Guid>>();
        foreach (var link in existingLinks ?? [])
        {
            if (link?.LinkKind is not { } kind)
                continue;
            if (!existingIdsByKind.TryGetValue(kind, out var ids))
            {
                ids = [];
                existingIdsByKind[kind] = ids;
            }

            if (link.LinkedObjectId is Guid existingId && existingId != Guid.Empty)
                ids.Add(existingId);
        }

        if (MigrationImportContext.IsDataImport)
            return [];

        var missing = new List<(ApplicationProfileInstancePersonLinkKind Kind, Guid LinkedObjectId)>();
        var addedByKind = new Dictionary<ApplicationProfileInstancePersonLinkKind, int>();
        foreach (var (kind, entity) in candidates ?? [])
        {
            if (!IsAutoLinkEnabled(application, kind))
                continue;
            if (entity is not BaseObject bo || bo.ID == Guid.Empty)
                continue;
            if (ApplicationProfileInstancePersonValidItems.EnforceOfficerLinkValidity
                && !ApplicationProfileInstancePersonValidItems.CanAutoLink(application, kind, entity))
                continue;

            if (!existingIdsByKind.TryGetValue(kind, out var existingIds))
            {
                existingIds = [];
                existingIdsByKind[kind] = existingIds;
            }

            if (existingIds.Contains(bo.ID))
                continue;

            var lastCount = ApplicationProfilePersonLastCount.For(application, kind);
            if (lastCount <= 0)
                continue;

            var already = existingIds.Count + addedByKind.GetValueOrDefault(kind);
            if (already >= lastCount)
                continue;

            missing.Add((kind, bo.ID));
            addedByKind[kind] = addedByKind.GetValueOrDefault(kind) + 1;
            existingIds.Add(bo.ID);
        }

        return missing;
    }

    public enum EnsureResolvedLinkDecision
    {
        None,
        Create,
        FillEmpty,
    }

    /// <summary>
    /// After an officer creates a person-owned BO from People &amp; links, pin that
    /// object onto the sticky ResolvedLink. Does not replace a non-empty LinkedObjectId.
    /// </summary>
    public static EnsureResolvedLinkDecision DecideEnsureResolvedLink(
        IEnumerable<ApplicationProfileInstancePersonResolvedLink>? existingLinks,
        ApplicationProfileInstancePersonLinkKind kind,
        Guid linkedObjectId,
        out ApplicationProfileInstancePersonResolvedLink? emptyRow) =>
        DecideEnsureResolvedLink(existingLinks, kind, linkedObjectId, lastCount: 1, out emptyRow);

    public static EnsureResolvedLinkDecision DecideEnsureResolvedLink(
        IEnumerable<ApplicationProfileInstancePersonResolvedLink>? existingLinks,
        ApplicationProfileInstancePersonLinkKind kind,
        Guid linkedObjectId,
        int lastCount,
        out ApplicationProfileInstancePersonResolvedLink? emptyRow)
    {
        emptyRow = null;
        if (linkedObjectId == Guid.Empty)
            return EnsureResolvedLinkDecision.None;

        lastCount = ApplicationProfilePersonLastCount.NormalizeSelectable(lastCount);
        var nonEmpty = 0;
        foreach (var link in existingLinks ?? [])
        {
            if (link?.LinkKind != kind)
                continue;
            if (link.LinkedObjectId == linkedObjectId)
                return EnsureResolvedLinkDecision.None;
            if (link.LinkedObjectId is Guid existingId && existingId != Guid.Empty)
            {
                nonEmpty++;
                continue;
            }

            emptyRow = link;
            return EnsureResolvedLinkDecision.FillEmpty;
        }

        if (nonEmpty >= lastCount)
            return EnsureResolvedLinkDecision.None;

        return EnsureResolvedLinkDecision.Create;
    }

    /// <summary>
    /// Pin exactly <paramref name="desiredLinkedObjectIds"/> for a Last-N or cancel multi-select kind
    /// (Join / Relink review). Removes extras of that kind when links are unlocked.
    /// Last-N kinds never exceed profile Last-N; cancel Inv/WP/Visa are unlimited.
    /// </summary>
    public static void SyncResolvedLinksForKind(
        IObjectSpace objectSpace,
        ApplicationProfileInstance application,
        Person person,
        ApplicationProfileInstancePersonLinkKind kind,
        IReadOnlyList<Guid> desiredLinkedObjectIds)
    {
        if (objectSpace == null || application == null || person == null)
            return;

        var trackedPerson = person.ID != Guid.Empty
            ? objectSpace.GetObject(person) ?? person
            : person;
        var trackedApplication = application.ID != Guid.Empty
            ? objectSpace.GetObject(application) ?? application
            : application;
        if (trackedPerson == null || trackedApplication == null)
            return;

        var lastCount = ApplicationProfilePersonLastCount.For(trackedApplication, kind);
        if (lastCount <= 0)
            return;

        IEnumerable<Guid> desiredQuery = (desiredLinkedObjectIds ?? Array.Empty<Guid>())
            .Where(id => id != Guid.Empty)
            .Distinct();
        if (!ApplicationProfilePersonLastCount.IsUnlimited(lastCount))
            desiredQuery = desiredQuery.Take(lastCount);
        var desired = desiredQuery.ToList();

        var existing = LoadLinks(objectSpace, trackedApplication, trackedPerson.ID)
            .Where(link => link?.LinkKind == kind)
            .ToList();

        if (!ApplicationProfileInstancePersonRosterLockHelper.AreResolvedLinksLocked(trackedApplication))
        {
            foreach (var link in existing)
            {
                if (link.LinkedObjectId is not Guid linkedId || linkedId == Guid.Empty)
                    continue;
                if (desired.Contains(linkedId))
                    continue;

                trackedApplication.PersonResolvedLinks?.Remove(link);
                ApplicationProfileInstanceChildMembership.Remove(trackedApplication, kind, linkedId, objectSpace);
                objectSpace.Delete(link);
            }
        }

        // Slot index = chip / Join order (1-based) so merge Cancel* blocks stay stable.
        for (var i = 0; i < desired.Count; i++)
        {
            var id = desired[i];
            var slot = i + 1;
            var match = existing.FirstOrDefault(link => link.LinkedObjectId == id);
            if (match != null)
            {
                match.LinkSlotIndex = slot;
                continue;
            }

            EnsureResolvedLink(objectSpace, trackedApplication, trackedPerson, kind, id, slot);
        }
    }
    public static void EnsureResolvedLink(
        IObjectSpace objectSpace,
        ApplicationProfileInstance application,
        Person person,
        ApplicationProfileInstancePersonLinkKind kind,
        Guid linkedObjectId,
        int linkSlotIndex = 1)
    {
        if (objectSpace == null || application == null || person == null || linkedObjectId == Guid.Empty)
            return;

        var trackedPerson = person.ID != Guid.Empty
            ? objectSpace.GetObject(person) ?? person
            : person;
        var trackedApplication = application.ID != Guid.Empty
            ? objectSpace.GetObject(application) ?? application
            : application;
        if (trackedPerson == null || trackedApplication == null)
            return;
        if (ApplicationProfileInstancePersonRosterLockHelper.AreResolvedLinksLocked(trackedApplication))
            return;
        if (kind == ApplicationProfileInstancePersonLinkKind.InvitationItem
            && ApplicationProfileInstancePersonValidItems.EnforceOfficerLinkValidity
            && IssuedDocumentLifecycle.IsInvitationItemUsedById(objectSpace, linkedObjectId))
            return;

        if (kind == ApplicationProfileInstancePersonLinkKind.AddressOfResidence)
        {
            EnsureAddressResolvedLink(
                objectSpace, trackedApplication, trackedPerson, linkedObjectId, linkSlotIndex);
            return;
        }

        var existing = LoadLinks(objectSpace, trackedApplication, trackedPerson.ID);
        var lastCount = ApplicationProfilePersonLastCount.For(trackedApplication, kind);
        if (lastCount <= 0)
            return;

        var decision = DecideEnsureResolvedLink(existing, kind, linkedObjectId, lastCount, out var emptyRow);
        if (decision == EnsureResolvedLinkDecision.None)
            return;

        if (decision == EnsureResolvedLinkDecision.FillEmpty && emptyRow != null)
        {
            emptyRow.LinkedObjectId = linkedObjectId;
            emptyRow.LinkSlotIndex = Math.Max(1, linkSlotIndex);
            ApplicationProfileInstanceChildMembership.Add(objectSpace, trackedApplication, kind, linkedObjectId);
            return;
        }

        var link = objectSpace.CreateObject<ApplicationProfileInstancePersonResolvedLink>();
        link.ApplicationProfileInstance = trackedApplication;
        link.Person = trackedPerson;
        link.LinkKind = kind;
        link.LinkSlotIndex = Math.Max(1, linkSlotIndex);
        link.LinkedObjectId = linkedObjectId;
        trackedApplication.PersonResolvedLinks?.Add(link);
        ApplicationProfileInstanceChildMembership.Add(objectSpace, trackedApplication, kind, linkedObjectId);
    }

    /// <summary>
    /// Pins an address into a stable slot (1 required, 2 optional). Does not auto-fill slot 2.
    /// Keeps a slot-2 row when the profile later drops to max 1 (UI hides it).
    /// </summary>
    public static void EnsureAddressResolvedLink(
        IObjectSpace objectSpace,
        ApplicationProfileInstance application,
        Person person,
        Guid linkedObjectId,
        int linkSlotIndex)
    {
        if (objectSpace == null || application == null || person == null || linkedObjectId == Guid.Empty)
            return;

        var maxSlots = ApplicationProfilePersonAddressMaxCount.For(application);
        var slot = Math.Max(1, linkSlotIndex);
        // Allow writing slot 2 even when max is later reduced to 1 only via existing rows;
        // new slot-2 pins require max >= 2.
        if (slot > 1 && maxSlots < slot)
            return;
        if (slot > ApplicationProfilePersonAddressMaxCount.Max)
            return;

        var existing = LoadLinks(objectSpace, application, person.ID)
            .Where(link => link?.LinkKind == ApplicationProfileInstancePersonLinkKind.AddressOfResidence)
            .ToList();

        if (existing.Any(link => link.LinkedObjectId == linkedObjectId
                && link.LinkSlotIndex != slot))
        {
            // Same address cannot occupy two slots.
            return;
        }

        var atSlot = existing.FirstOrDefault(link => link.LinkSlotIndex == slot)
            ?? (slot == 1
                ? existing.FirstOrDefault(link => link.LinkSlotIndex <= 1)
                : null);

        if (atSlot != null)
        {
            if (atSlot.LinkedObjectId == linkedObjectId)
            {
                atSlot.LinkSlotIndex = slot;
                return;
            }

            if (!objectSpace.IsNewObject(atSlot))
                objectSpace.ReloadObject(atSlot);

            if (atSlot.LinkedObjectId is Guid previous && previous != Guid.Empty)
                ApplicationProfileInstanceChildMembership.Remove(
                    application,
                    ApplicationProfileInstancePersonLinkKind.AddressOfResidence,
                    previous,
                    objectSpace);

            atSlot.LinkSlotIndex = slot;
            atSlot.LinkedObjectId = linkedObjectId;
            ApplicationProfileInstanceChildMembership.Add(
                objectSpace,
                application,
                ApplicationProfileInstancePersonLinkKind.AddressOfResidence,
                linkedObjectId);
            return;
        }

        var link = objectSpace.CreateObject<ApplicationProfileInstancePersonResolvedLink>();
        link.ApplicationProfileInstance = application;
        link.Person = person;
        link.LinkKind = ApplicationProfileInstancePersonLinkKind.AddressOfResidence;
        link.LinkSlotIndex = slot;
        link.LinkedObjectId = linkedObjectId;
        application.PersonResolvedLinks?.Add(link);
        ApplicationProfileInstanceChildMembership.Add(
            objectSpace,
            application,
            ApplicationProfileInstancePersonLinkKind.AddressOfResidence,
            linkedObjectId);
    }

    public static IReadOnlyList<(ApplicationProfileInstancePersonLinkKind Kind, object? Entity)> ResolveEntities(
        IObjectSpace objectSpace,
        Person person,
        ApplicationProfileInstance? application = null)
    {
        var rows = new List<(ApplicationProfileInstancePersonLinkKind Kind, object? Entity)>();
        AddRange(rows, ApplicationProfileInstancePersonLinkKind.Passport,
            ApplicationProfileInstancePersonValidItems.ResolvePassports(
                objectSpace,
                person,
                ApplicationProfilePersonLastCount.For(application, ApplicationProfileInstancePersonLinkKind.Passport)));
        AddRange(rows, ApplicationProfileInstancePersonLinkKind.Visa,
            ApplicationProfileInstancePersonValidItems.ResolveVisas(
                objectSpace,
                person,
                ApplicationProfilePersonLastCount.For(application, ApplicationProfileInstancePersonLinkKind.Visa),
                includeExpired: ApplicationProfileInstancePersonValidItems.LinksLastIssuedVisaIncludingExpired(application)));
        rows.Add((ApplicationProfileInstancePersonLinkKind.Education, ApplicationProfileInstancePersonValidItems.ResolveEducation(person)));
        rows.Add((ApplicationProfileInstancePersonLinkKind.AddressOfResidence, ApplicationProfileInstancePersonValidItems.ResolveAddress(person)));
        if (person.IsEmployee)
        {
            rows.Add((ApplicationProfileInstancePersonLinkKind.Position, ApplicationProfileInstancePersonValidItems.ResolvePosition(person)));
            rows.Add((ApplicationProfileInstancePersonLinkKind.WorkDuty, ApplicationProfileInstancePersonValidItems.ResolveWorkDuty(person)));
        }
        rows.Add((ApplicationProfileInstancePersonLinkKind.Salary, ApplicationProfileInstancePersonValidItems.ResolveSalary(person)));
        rows.Add((ApplicationProfileInstancePersonLinkKind.MedicalRecord, ApplicationProfileInstancePersonValidItems.ResolveMedical(person)));
        AddRange(rows, ApplicationProfileInstancePersonLinkKind.InvitationItem,
            ApplicationProfileInstancePersonValidItems.ResolveInvitationItems(
                objectSpace,
                person,
                ApplicationProfilePersonLastCount.For(application, ApplicationProfileInstancePersonLinkKind.InvitationItem)));
        AddRange(rows, ApplicationProfileInstancePersonLinkKind.WorkPermitItem,
            ApplicationProfileInstancePersonValidItems.ResolveWorkPermitItems(
                objectSpace,
                person,
                ApplicationProfilePersonLastCount.For(application, ApplicationProfileInstancePersonLinkKind.WorkPermitItem)));
        AddRange(rows, ApplicationProfileInstancePersonLinkKind.BorderZoneItem,
            ApplicationProfileInstancePersonValidItems.ResolveBorderZoneItems(
                objectSpace,
                person,
                ApplicationProfilePersonLastCount.For(application, ApplicationProfileInstancePersonLinkKind.BorderZoneItem)));
        rows.Add((ApplicationProfileInstancePersonLinkKind.RejectionItem, ApplicationProfileInstancePersonValidItems.ResolveRejectionItem(person)));
        rows.Add((ApplicationProfileInstancePersonLinkKind.TravelHistory, ApplicationProfileInstancePersonValidItems.ResolveTravelHistory(person)));
        return rows;
    }

    private static void AddRange<T>(
        List<(ApplicationProfileInstancePersonLinkKind Kind, object? Entity)> rows,
        ApplicationProfileInstancePersonLinkKind kind,
        IEnumerable<T> entities)
    {
        foreach (var entity in entities ?? [])
        {
            if (entity != null)
                rows.Add((kind, entity));
        }
    }
}
