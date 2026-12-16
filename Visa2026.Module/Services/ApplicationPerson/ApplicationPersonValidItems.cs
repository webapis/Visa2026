using System;
using System.Collections.Generic;
using System.Linq;
using DevExpress.ExpressApp;
using DevExpress.Persistent.BaseImpl.EF;
using Visa2026.Module.BusinessObjects;
using Visa2026.Module.Services;
using Visa2026.Module.Services.MigrationImport;

namespace Visa2026.Module.Services.ApplicationPersonRoster;

/// <summary>
/// Valid/active resolve rules for ApplicationProfileInstance Person M2M (plan §10.2).
/// Officer link/create: Visa, WorkPermitItem, InvitationItem, BorderZoneItem, and MedicalRecord
/// must be valid/not-expired. Passport expiration is not checked (previous expired booklet is OK).
/// VISA2014 roster import skips latest-N / PersonCurrentItems ("today") and pins
/// PersonInApplication snapshot FKs instead. Officer Relink still uses current items.
/// </summary>
public static class ApplicationProfileInstancePersonValidItems
{
    /// <summary>
    /// Officer UI and start-application enforce §10.2 validity.
    /// VISA2014 / DataImporter scopes skip the gate (past related data).
    /// </summary>
    public static bool EnforceOfficerLinkValidity => !MigrationImportContext.IsDataImport;

    public static bool CanLinkEntity(object? entity, DateTime? asOf = null) => entity switch
    {
        Passport passport => CanLinkPassport(passport, asOf),
        Visa visa => CanLinkVisa(visa, asOf),
        MedicalRecord medical => CanLinkMedicalRecord(medical, asOf),
        InvitationItem invitationItem => CanLinkInvitationItem(invitationItem, asOf),
        WorkPermitItem workPermitItem => CanLinkWorkPermitItem(workPermitItem, asOf),
        BorderZoneItem borderZoneItem => CanLinkBorderZoneItem(borderZoneItem, asOf),
        _ => true,
    };

    public static bool CanLinkPassport(Passport? passport, DateTime? asOf = null)
    {
        _ = asOf;
        return passport != null;
    }

    public static bool CanLinkVisa(
        Visa? visa,
        DateTime? asOf = null,
        bool includeExpired = false,
        bool includeNotYetStarted = true)
    {
        if (visa == null || visa.IsCancelled || visa.IsChanged)
            return false;

        // Future StartDate remains linkable while not expired (includeNotYetStarted kept for callers).
        _ = includeNotYetStarted;
        if (visa.StartDate == default)
            return false;

        return includeExpired || !IsExpiredAsOf(visa.ExpirationDate, asOf);
    }

    /// <summary>
    /// Çakylyk Almak pins the person's latest issued visa for application-form section 30,
    /// including a visa whose validity has already ended.
    /// </summary>
    public static bool LinksLastIssuedVisaIncludingExpired(ApplicationProfileInstance? application) =>
        ApplicationProfileInvitationAddressPolicy.IsCaklykAlmak(
            profileCatalogKey: null,
            application?.ApplicationProfile?.Code)
        || ApplicationProfileInvitationAddressPolicy.IsCaklykAlmakType(application?.ApplicationType);

    public static bool CanAutoLink(
        ApplicationProfileInstance? application,
        ApplicationProfileInstancePersonLinkKind kind,
        object? entity)
    {
        if (kind == ApplicationProfileInstancePersonLinkKind.Visa && entity is Visa visa)
        {
            if (LinksLastIssuedVisaIncludingExpired(application))
                return CanLinkVisa(visa, includeExpired: true);
        }

        if (kind == ApplicationProfileInstancePersonLinkKind.InvitationItem
            && entity is InvitationItem invitationItem
            && AllowsChangedInvitationAsLinkSource(application))
        {
            return CanLinkInvitationItem(invitationItem, allowChangedAsSource: true);
        }

        return CanLinkEntity(entity);
    }

    public static bool CanLinkMedicalRecord(MedicalRecord? record, DateTime? asOf = null) =>
        record != null && !IsExpiredAsOf(record.ExpirationDate, asOf);

    /// <summary>
    /// Çakylygy üýtgetmek keeps a source invitation selectable after the change case
    /// reaches PROCESS_STARTED (otherwise <see cref="IssuedDocumentLifecycle.IsChanged"/>
    /// hides it under Active only).
    /// </summary>
    public static bool AllowsChangedInvitationAsLinkSource(ApplicationProfileInstance? application)
    {
        if (application?.ApplicationProfile is { } profile && profile.ChangeInvitations)
            return true;

        return ApplicationProfileInvitationAddressPolicy.IsChangeInvitation(
                   profileCatalogKey: null,
                   application?.ApplicationProfile?.Code)
               || ApplicationProfileInvitationAddressPolicy.IsChangeInvitationType(application?.ApplicationType);
    }

    public static bool CanLinkInvitationItem(
        InvitationItem? item,
        DateTime? asOf = null,
        bool allowChangedAsSource = false)
    {
        if (item == null || item.Invitation == null)
            return false;
        if (IssuedDocumentLifecycle.IsCancelled(item))
            return false;
        if (IssuedDocumentLifecycle.IsUsed(item))
            return false;
        if (!allowChangedAsSource && IssuedDocumentLifecycle.IsChanged(item))
            return false;

        return !IsExpiredAsOf(item.Invitation.ExpirationDate, asOf);
    }

    public static bool CanLinkWorkPermitItem(WorkPermitItem? item, DateTime? asOf = null)
    {
        if (item == null || item.IsCancelled || item.IsChanged)
            return false;

        return !IsExpiredAsOf(item.ExpirationDate, asOf);
    }

    public static bool CanLinkBorderZoneItem(BorderZoneItem? item, DateTime? asOf = null)
    {
        if (item == null || item.IsCancelled || item.IsChanged || item.BorderZone == null)
            return false;

        return !IsExpiredAsOf(item.BorderZone.ExpirationDate, asOf);
    }

    public static Passport? ResolvePassport(Person? person, DateTime? asOf = null) =>
        ResolvePassports(person, 1, asOf).FirstOrDefault();

    public static IReadOnlyList<Passport> ResolvePassports(Person? person, int lastCount, DateTime? asOf = null) =>
        ResolvePassports(objectSpace: null, person, lastCount, asOf);

    public static IReadOnlyList<Passport> ResolvePassports(
        IObjectSpace? objectSpace,
        Person? person,
        int lastCount,
        DateTime? asOf = null)
    {
        lastCount = ApplicationProfilePersonLastCount.NormalizeSelectable(lastCount);
        if (person == null)
            return [];

        if (!EnforceOfficerLinkValidity && lastCount == 1)
        {
            var current = PersonCurrentItems.GetCurrentPassport(person);
            return current == null ? [] : [current];
        }

        var query = UnionDistinctById(
                QueryPassportsForPerson(objectSpace, person.ID),
                person.Passports)
            .Where(p => CanLinkPassport(p, asOf))
            .OrderByDescending(p => p.IssueDate ?? DateTime.MinValue)
            .ThenByDescending(p => p.ID);
        return ApplicationProfilePersonLastCount.IsUnlimited(lastCount)
            ? query.ToList()
            : query.Take(lastCount).ToList();
    }

    public static Visa? ResolveVisa(Person? person, DateTime? asOf = null) =>
        ResolveVisas(person, 1, asOf).FirstOrDefault();

    public static IReadOnlyList<Visa> ResolveVisas(
        Person? person,
        int lastCount,
        DateTime? asOf = null,
        bool includeExpired = false,
        bool includeNotYetStarted = true) =>
        ResolveVisas(objectSpace: null, person, lastCount, asOf, includeExpired, includeNotYetStarted);

    public static IReadOnlyList<Visa> ResolveVisas(
        IObjectSpace? objectSpace,
        Person? person,
        int lastCount,
        DateTime? asOf = null,
        bool includeExpired = false,
        bool includeNotYetStarted = true)
    {
        lastCount = ApplicationProfilePersonLastCount.NormalizeSelectable(lastCount);
        if (person == null)
            return [];

        if (!EnforceOfficerLinkValidity && lastCount == 1 && !includeExpired)
        {
            var current = PersonCurrentItems.GetCurrentVisa(person, asOf ?? DateTime.Today);
            return current == null ? [] : [current];
        }

        IEnumerable<Visa> query = UnionDistinctById(
            QueryVisasForPerson(objectSpace, person.ID),
            person.Passports?.Where(p => p != null).SelectMany(p => p.Visas ?? Array.Empty<Visa>()));
        if (EnforceOfficerLinkValidity || includeExpired)
            query = query.Where(v => CanLinkVisa(v, asOf, includeExpired, includeNotYetStarted));
        else
            _ = includeNotYetStarted;

        query = query
            .OrderByDescending(v => v.StartDate)
            .ThenByDescending(v => v.IssueDate)
            .ThenByDescending(v => v.ID);
        return ApplicationProfilePersonLastCount.IsUnlimited(lastCount)
            ? query.ToList()
            : query.Take(lastCount).ToList();
    }

    public static Education? ResolveEducation(Person? person) =>
        PersonCurrentItems.GetCurrentEducation(person);

    public static AddressOfResidence? ResolveAddress(Person? person) =>
        PersonCurrentItems.GetCurrentAddressOfResidence(person);

    public static EmployeePositionHistory? ResolvePosition(Person? person) =>
        PersonCurrentItems.GetCurrentPositionHistory(person);

    public static WorkDuty? ResolveWorkDuty(Person? person) =>
        PersonCurrentItems.GetCurrentWorkDuty(person);

    public static EmployeeSalary? ResolveSalary(Person? person) =>
        PersonCurrentItems.GetCurrentSalary(person);

    public static MedicalRecord? ResolveMedical(Person? person, DateTime? asOf = null) =>
        EnforceOfficerLinkValidity
            ? person?.MedicalRecords?
                .Where(m => CanLinkMedicalRecord(m, asOf))
                .OrderByDescending(m => m.IssueDate)
                .ThenByDescending(m => m.ID)
                .FirstOrDefault()
            : PersonCurrentItems.GetCurrentMedicalRecord(person);

    public static InvitationItem? ResolveInvitationItem(Person? person, DateTime? asOf = null) =>
        ResolveInvitationItems(person, 1, asOf).FirstOrDefault();

    public static IReadOnlyList<InvitationItem> ResolveInvitationItems(Person? person, int lastCount, DateTime? asOf = null) =>
        ResolveInvitationItems(objectSpace: null, person, lastCount, asOf);

    public static IReadOnlyList<InvitationItem> ResolveInvitationItems(
        IObjectSpace? objectSpace,
        Person? person,
        int lastCount,
        DateTime? asOf = null,
        bool allowChangedAsSource = false)
    {
        lastCount = ApplicationProfilePersonLastCount.NormalizeSelectable(lastCount);
        if (person == null)
            return [];

        if (!EnforceOfficerLinkValidity && lastCount == 1)
        {
            var current = PersonCurrentItems.GetCurrentInvitationItem(person);
            return current == null ? [] : [current];
        }

        IEnumerable<InvitationItem> query = UnionDistinctById(
            QueryInvitationItemsForPerson(objectSpace, person.ID),
            person.InvitationItems);
        if (EnforceOfficerLinkValidity)
        {
            var usedIds = IssuedDocumentLifecycle.LoadUsedInvitationItemIds(objectSpace);
            if (usedIds.Count > 0)
                query = query.Where(i => !usedIds.Contains(i.ID));
            query = query.Where(i => CanLinkInvitationItem(i, asOf, allowChangedAsSource));
        }

        query = query
            .OrderByDescending(i => i.Invitation?.IssuedDate ?? default)
            .ThenByDescending(i => i.ID);
        return ApplicationProfilePersonLastCount.IsUnlimited(lastCount)
            ? query.ToList()
            : query.Take(lastCount).ToList();
    }

    public static WorkPermitItem? ResolveWorkPermitItem(Person? person, DateTime? asOf = null) =>
        ResolveWorkPermitItems(person, 1, asOf).FirstOrDefault();

    public static IReadOnlyList<WorkPermitItem> ResolveWorkPermitItems(Person? person, int lastCount, DateTime? asOf = null) =>
        ResolveWorkPermitItems(objectSpace: null, person, lastCount, asOf);

    public static IReadOnlyList<WorkPermitItem> ResolveWorkPermitItems(
        IObjectSpace? objectSpace,
        Person? person,
        int lastCount,
        DateTime? asOf = null)
    {
        lastCount = ApplicationProfilePersonLastCount.NormalizeSelectable(lastCount);
        if (person == null)
            return [];

        if (!EnforceOfficerLinkValidity && lastCount == 1)
        {
            var current = PersonCurrentItems.GetCurrentWorkPermitItem(person);
            return current == null ? [] : [current];
        }

        IEnumerable<WorkPermitItem> query = UnionDistinctById(
            QueryWorkPermitItemsForPerson(objectSpace, person.ID),
            person.WorkPermitItems);
        if (EnforceOfficerLinkValidity)
            query = query.Where(w => CanLinkWorkPermitItem(w, asOf));

        query = query
            .OrderByDescending(w => w.StartDate)
            .ThenByDescending(w => w.ID);
        return ApplicationProfilePersonLastCount.IsUnlimited(lastCount)
            ? query.ToList()
            : query.Take(lastCount).ToList();
    }

    public static RejectionItem? ResolveRejectionItem(Person? person) =>
        PersonCurrentItems.GetCurrentRejectionItem(person);

    public static BorderZoneItem? ResolveBorderZoneItem(IObjectSpace objectSpace, Person? person, DateTime? asOf = null) =>
        ResolveBorderZoneItems(objectSpace, person, 1, asOf).FirstOrDefault();

    public static IReadOnlyList<BorderZoneItem> ResolveBorderZoneItems(
        IObjectSpace objectSpace,
        Person? person,
        int lastCount,
        DateTime? asOf = null)
    {
        lastCount = ApplicationProfilePersonLastCount.NormalizeSelectable(lastCount);
        if (objectSpace == null || person == null || person.ID == Guid.Empty)
            return [];

        var rows = objectSpace.GetObjectsQuery<BorderZoneItem>()
            .Where(b => b.Person != null && b.Person.ID == person.ID)
            .OrderByDescending(b => b.ID)
            .ToList();

        if (!EnforceOfficerLinkValidity)
        {
            var active = rows.Where(b => !b.IsCancelled);
            return ApplicationProfilePersonLastCount.IsUnlimited(lastCount)
                ? active.ToList()
                : active.Take(lastCount).ToList();
        }

        var linkable = rows.Where(b => CanLinkBorderZoneItem(b, asOf));
        return ApplicationProfilePersonLastCount.IsUnlimited(lastCount)
            ? linkable.ToList()
            : linkable.Take(lastCount).ToList();
    }

    public static TravelHistory? ResolveTravelHistory(Person? person)
    {
        if (person?.TravelHistories == null)
            return null;

        return person.TravelHistories
            .Where(t => t != null)
            .OrderByDescending(t => t.TravelDate.Date)
            .ThenByDescending(t => t.ID)
            .FirstOrDefault();
    }

    /// <summary>
    /// Relink / Link often has only the current visa on <see cref="Person.Passports"/>.
    /// People &amp; links expected counts query the Visa table; auto-link must do the same.
    /// </summary>
    public static IReadOnlyList<T> UnionDistinctById<T>(
        IEnumerable<T>? primary,
        IEnumerable<T>? secondary)
        where T : BaseObject
    {
        var rows = new List<T>();
        var seen = new HashSet<Guid>();
        foreach (var item in (primary ?? []).Concat(secondary ?? []))
        {
            if (item == null)
                continue;
            if (item.ID != Guid.Empty && !seen.Add(item.ID))
                continue;
            rows.Add(item);
        }

        return rows;
    }

    private static IReadOnlyList<Passport> QueryPassportsForPerson(IObjectSpace? objectSpace, Guid personId)
    {
        if (objectSpace == null || personId == Guid.Empty)
            return [];

        return objectSpace.GetObjectsQuery<Passport>()
            .Where(p => p.Person != null && p.Person.ID == personId)
            .ToList();
    }

    private static IReadOnlyList<Visa> QueryVisasForPerson(IObjectSpace? objectSpace, Guid personId)
    {
        if (objectSpace == null || personId == Guid.Empty)
            return [];

        var passportIds = objectSpace.GetObjectsQuery<Passport>()
            .Where(p => p.Person != null && p.Person.ID == personId)
            .Select(p => p.ID)
            .ToList();
        if (passportIds.Count == 0)
            return [];

        return objectSpace.GetObjectsQuery<Visa>()
            .Where(v => v.Passport != null && passportIds.Contains(v.Passport.ID))
            .ToList();
    }

    private static IReadOnlyList<InvitationItem> QueryInvitationItemsForPerson(IObjectSpace? objectSpace, Guid personId)
    {
        if (objectSpace == null || personId == Guid.Empty)
            return [];

        IQueryable<InvitationItem> query = objectSpace.GetObjectsQuery<InvitationItem>()
            .Where(i => i.Person != null && i.Person.ID == personId);
        if (EnforceOfficerLinkValidity)
            query = IssuedDocumentLifecycle.WhereInvitationItemNotUsed(query);
        return query.ToList();
    }

    private static IReadOnlyList<WorkPermitItem> QueryWorkPermitItemsForPerson(IObjectSpace? objectSpace, Guid personId)
    {
        if (objectSpace == null || personId == Guid.Empty)
            return [];

        return objectSpace.GetObjectsQuery<WorkPermitItem>()
            .Where(w => w.Person != null && w.Person.ID == personId)
            .ToList();
    }

    private static DateTime AsOfDate(DateTime? asOf) => (asOf ?? DateTime.Today).Date;

    private static bool IsExpiredAsOf(DateTime? expirationDate, DateTime? asOf) =>
        expirationDate.HasValue && expirationDate.Value.Date < AsOfDate(asOf);
}