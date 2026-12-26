using System;
using System.Collections.Generic;
using System.Linq;
using DevExpress.ExpressApp;
using Visa2026.Module.BusinessObjects;
using Visa2026.Module.Services;

namespace Visa2026.Module.Services.ApplicationPersonRoster;

/// <summary>
/// Builds a detached <see cref="ApplicationRosterMergeLine"/> projection from an (instance, person) pair
/// (resolved links only) for PDF mapping and <see cref="ApplicationSupportingDocumentsPacker"/> parity.
/// Not persisted — do not call <see cref="IObjectSpace.CommitChanges"/> for the projection.
/// </summary>
public static class ApplicationProfileInstancePersonPdfPackageLineHydrator
{
    public static ApplicationRosterMergeLine Hydrate(
        IObjectSpace objectSpace,
        ApplicationProfileInstance application,
        Person person)
    {
        ArgumentNullException.ThrowIfNull(objectSpace);
        if (application == null)
            throw new ArgumentNullException(nameof(application));
        if (person == null)
            throw new ArgumentNullException(nameof(person));

        var trackedApplication = objectSpace.GetObject(application) ?? application;
        var trackedPerson = objectSpace.GetObject(person) ?? person;
        _ = trackedPerson?.Photo;
        _ = trackedPerson?.PhotoPrint;

        var item = new ApplicationRosterMergeLine
        {
            SuppressPersonCurrentFieldSync = true,
            ApplicationProfileInstance = trackedApplication,
            Person = trackedPerson,
            ApplicationItemName = trackedPerson?.FullName ?? string.Empty,
        };
        if (trackedPerson != null && trackedPerson.ID != Guid.Empty)
            item.ID = trackedPerson.ID;

        var links = ApplicationProfileInstancePersonResolver.LoadLinks(
            objectSpace,
            trackedApplication.ID,
            trackedPerson?.ID ?? Guid.Empty);

        var idsByKind = new Dictionary<ApplicationProfileInstancePersonLinkKind, List<Guid>>();
        var addressBySlot = new Dictionary<int, Guid>();
        // LinkSlotIndex = chip / Join order for Cancel* merge blocks.
        foreach (var link in links
            .OrderBy(l => l.LinkSlotIndex <= 0 ? int.MaxValue : l.LinkSlotIndex)
            .ThenBy(l => l.ID))
        {
            if (link?.LinkKind is not { } kind || link.LinkedObjectId is not Guid linkedId || linkedId == Guid.Empty)
                continue;
            if (kind == ApplicationProfileInstancePersonLinkKind.AddressOfResidence)
            {
                var slot = link.LinkSlotIndex > 0 ? link.LinkSlotIndex : 1;
                // Slot 2 catalog links are obsolete (Address2Text notes).
                if (slot >= 2)
                    continue;
                addressBySlot[slot] = linkedId;
            }

            if (!idsByKind.TryGetValue(kind, out var ids))
            {
                ids = [];
                idsByKind[kind] = ids;
            }

            ids.Add(linkedId);
        }

        AssignPassports(objectSpace, item, idsByKind);
        AssignVisas(objectSpace, item, idsByKind);
        AssignInvitations(objectSpace, item, idsByKind);
        AssignWorkPermits(objectSpace, item, idsByKind);
        item.CurrentEducation = First<Education>(objectSpace, idsByKind, ApplicationProfileInstancePersonLinkKind.Education)
            ?? PersonCurrentItems.GetCurrentEducation(trackedPerson);
        AssignAddresses(objectSpace, item, addressBySlot, idsByKind);
        item.CurrentPositionHistory = FamilyMemberSponsorPositionCaption.UsesSponsorPosition(trackedPerson)
            ? PersonCurrentItems.GetCurrentPositionHistory(trackedPerson.SponsoringEmployee)
            : First<EmployeePositionHistory>(objectSpace, idsByKind, ApplicationProfileInstancePersonLinkKind.Position);
        item.CurrentWorkDuty = First<WorkDuty>(objectSpace, idsByKind, ApplicationProfileInstancePersonLinkKind.WorkDuty);
        item.CurrentSalary = First<EmployeeSalary>(objectSpace, idsByKind, ApplicationProfileInstancePersonLinkKind.Salary);
        item.CurrentMedicalRecord = First<MedicalRecord>(objectSpace, idsByKind, ApplicationProfileInstancePersonLinkKind.MedicalRecord);
        item.CurrentTravelHistory = LoadMany<TravelHistory>(objectSpace, idsByKind, ApplicationProfileInstancePersonLinkKind.TravelHistory)
            .OrderByDescending(t => t.TravelDate)
            .ThenByDescending(t => t.ID)
            .FirstOrDefault();

        if (trackedApplication.ID != Guid.Empty && trackedPerson is { ID: var personId } && personId != Guid.Empty)
        {
            ApplicationProfileInstancePersonResolver.EnsureApplicationProfileLoaded(objectSpace, trackedApplication);
            ApplyRequestedBorderZone(
                item,
                ResolveRequested(ApplicationProfileInstancePersonRequestedLocationKind.BorderZone));
            ApplyRequestedWorkPermitLocation(
                item,
                ResolveRequested(ApplicationProfileInstancePersonRequestedLocationKind.WorkPermit));

            string? ResolveRequested(ApplicationProfileInstancePersonRequestedLocationKind kind) =>
                CasePersonRequestedLocation.ResolveForDocuments(
                    trackedApplication,
                    trackedPerson,
                    kind,
                    CasePersonRequestedLocation.GetLocations(objectSpace, trackedApplication.ID, personId, kind));
        }

        return item;
    }

    /// <summary>
    /// Requested border zone for the person, already resolved by
    /// <see cref="CasePersonRequestedLocation.ResolveForDocuments"/>.
    /// </summary>
    public static void ApplyRequestedBorderZone(ApplicationRosterMergeLine item, string? requestedLocations)
    {
        ArgumentNullException.ThrowIfNull(item);
        var trimmed = requestedLocations?.Trim();
        if (string.IsNullOrWhiteSpace(trimmed) || trimmed == "—")
            return;
        item.BorderZoneLocation = trimmed;
        item.RequestedBorderZoneLocation = trimmed;
    }

    /// <summary>
    /// People-grid Requested work permit location is the case↔person requested location,
    /// not the issued <see cref="WorkPermitItem.WorkPermittedLocations"/>.
    /// </summary>
    public static void ApplyRequestedWorkPermitLocation(ApplicationRosterMergeLine item, string? requestedLocations)
    {
        ArgumentNullException.ThrowIfNull(item);
        var trimmed = requestedLocations?.Trim();
        if (string.IsNullOrWhiteSpace(trimmed) || trimmed == "—")
            return;
        item.RequestedWorkPermitLocation = trimmed;
    }

    private static void AssignAddresses(
        IObjectSpace objectSpace,
        ApplicationRosterMergeLine item,
        Dictionary<int, Guid> addressBySlot,
        Dictionary<ApplicationProfileInstancePersonLinkKind, List<Guid>> idsByKind)
    {
        _ = idsByKind;
        var application = item.ApplicationProfileInstance;
        var person = item.Person;

        if (addressBySlot.TryGetValue(1, out var slot1Id))
            item.CurrentAddressOfResidence = objectSpace.GetObjectByKey<AddressOfResidence>(slot1Id);
        else
            item.CurrentAddressOfResidence = ApplicationProfileInstanceAddressResolver.ResolveAddressSlot(
                application, person, ApplicationProfileInstanceAddressResolver.Slot1, objectSpace);

#pragma warning disable CS0618
        item.SecondAddressOfResidence = null;
#pragma warning restore CS0618
        if (application != null && person != null)
        {
            item.Address1Text = PersonLinkReview.ResolveAddress1Text(objectSpace, application, person);
            item.Address2Text = CasePersonAddress2Note.GetText(objectSpace, application.ID, person.ID);
        }
    }

    private static void AssignPassports(
        IObjectSpace objectSpace,
        ApplicationRosterMergeLine item,
        Dictionary<ApplicationProfileInstancePersonLinkKind, List<Guid>> idsByKind)
    {
        var passports = LoadMany<Passport>(objectSpace, idsByKind, ApplicationProfileInstancePersonLinkKind.Passport)
            .OrderByDescending(p => p.IssueDate ?? DateTime.MinValue)
            .ThenByDescending(p => p.ID)
            .ToList();
        item.CurrentPassport = passports.ElementAtOrDefault(0);
        item.PreviousPassport = passports.ElementAtOrDefault(1);
    }

    private static void AssignVisas(
        IObjectSpace objectSpace,
        ApplicationRosterMergeLine item,
        Dictionary<ApplicationProfileInstancePersonLinkKind, List<Guid>> idsByKind)
    {
        // Sticky / chip order (LinkSlotIndex), not date re-sort — CancelVisa_* joins all.
        var visas = LoadMany<Visa>(objectSpace, idsByKind, ApplicationProfileInstancePersonLinkKind.Visa).ToList();
        item.LinkedVisas = visas;
        item.CurrentVisa = visas.ElementAtOrDefault(0);
        item.NextVisa = visas.ElementAtOrDefault(1);
    }

    private static void AssignInvitations(
        IObjectSpace objectSpace,
        ApplicationRosterMergeLine item,
        Dictionary<ApplicationProfileInstancePersonLinkKind, List<Guid>> idsByKind)
    {
        var invitations = LoadMany<InvitationItem>(objectSpace, idsByKind, ApplicationProfileInstancePersonLinkKind.InvitationItem)
            .ToList();
        item.LinkedInvitationItems = invitations;
        item.CurrentInvitationItem = invitations.ElementAtOrDefault(0);
        item.PreviousInvitationItem = invitations.ElementAtOrDefault(1);
    }

    private static void AssignWorkPermits(
        IObjectSpace objectSpace,
        ApplicationRosterMergeLine item,
        Dictionary<ApplicationProfileInstancePersonLinkKind, List<Guid>> idsByKind)
    {
        var permits = LoadMany<WorkPermitItem>(objectSpace, idsByKind, ApplicationProfileInstancePersonLinkKind.WorkPermitItem)
            .ToList();
        item.LinkedWorkPermitItems = permits;
        item.CurrentWorkPermitItem = permits.ElementAtOrDefault(0);
        item.PreviousWorkPermitItem = permits.ElementAtOrDefault(1);
    }

    private static T? First<T>(
        IObjectSpace objectSpace,
        Dictionary<ApplicationProfileInstancePersonLinkKind, List<Guid>> idsByKind,
        ApplicationProfileInstancePersonLinkKind kind)
        where T : class =>
        LoadMany<T>(objectSpace, idsByKind, kind).FirstOrDefault();

    private static IEnumerable<T> LoadMany<T>(
        IObjectSpace objectSpace,
        Dictionary<ApplicationProfileInstancePersonLinkKind, List<Guid>> idsByKind,
        ApplicationProfileInstancePersonLinkKind kind)
        where T : class
    {
        if (!idsByKind.TryGetValue(kind, out var ids))
            yield break;

        foreach (var id in ids)
        {
            var entity = objectSpace.GetObjectByKey<T>(id);
            if (entity != null)
                yield return entity;
        }
    }
}