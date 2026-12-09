using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DevExpress.ExpressApp;
using DevExpress.Persistent.BaseImpl.EF;
using Visa2026.Module.BusinessObjects;
using Visa2026.Module.Services;
using Visa2026.Module.Services.ApplicationPersonRoster;
using Visa2026.Module.Services.ApplicationWorkspace;

namespace Visa2026.Module.Services.PreviewSlot;

/// <summary>
/// Builds and persists issued headers (Invitation / WorkPermit / Rejection / BorderZone)
/// from the case workspace preview-slot compose UI.
/// </summary>
public static partial class IssueIssuedHeaderComposeService
{
    public static bool TryResolveKind(string catalogKey, out IssueIssuedHeaderKind kind)
    {
        kind = default;
        if (string.Equals(catalogKey, ApplicationWorkspaceIssuedRecordsCatalog.Invitation, StringComparison.OrdinalIgnoreCase))
        {
            kind = IssueIssuedHeaderKind.Invitation;
            return true;
        }

        if (string.Equals(catalogKey, ApplicationWorkspaceIssuedRecordsCatalog.WorkPermit, StringComparison.OrdinalIgnoreCase))
        {
            kind = IssueIssuedHeaderKind.WorkPermit;
            return true;
        }

        if (string.Equals(catalogKey, ApplicationWorkspaceIssuedRecordsCatalog.Rejection, StringComparison.OrdinalIgnoreCase))
        {
            kind = IssueIssuedHeaderKind.Rejection;
            return true;
        }

        if (string.Equals(catalogKey, ApplicationWorkspaceIssuedRecordsCatalog.BorderZone, StringComparison.OrdinalIgnoreCase))
        {
            kind = IssueIssuedHeaderKind.BorderZone;
            return true;
        }

        if (string.Equals(catalogKey, ApplicationWorkspaceIssuedRecordsCatalog.WorkPermitLocationGrant, StringComparison.OrdinalIgnoreCase))
        {
            kind = IssueIssuedHeaderKind.WorkPermitLocationGrant;
            return true;
        }

        return false;
    }

    public static string CatalogKeyFor(IssueIssuedHeaderKind kind) => kind switch
    {
        IssueIssuedHeaderKind.Invitation => ApplicationWorkspaceIssuedRecordsCatalog.Invitation,
        IssueIssuedHeaderKind.WorkPermit => ApplicationWorkspaceIssuedRecordsCatalog.WorkPermit,
        IssueIssuedHeaderKind.Rejection => ApplicationWorkspaceIssuedRecordsCatalog.Rejection,
        IssueIssuedHeaderKind.BorderZone => ApplicationWorkspaceIssuedRecordsCatalog.BorderZone,
        IssueIssuedHeaderKind.WorkPermitLocationGrant => ApplicationWorkspaceIssuedRecordsCatalog.WorkPermitLocationGrant,
        _ => string.Empty,
    };

    public static IssueIssuedHeaderCreateResult Delete(
        IObjectSpace objectSpace,
        Guid applicationProfileInstanceId,
        IssueIssuedHeaderKind kind,
        Guid headerId)
    {
        if (objectSpace == null || applicationProfileInstanceId == Guid.Empty || headerId == Guid.Empty)
        {
            return new IssueIssuedHeaderCreateResult
            {
                Succeeded = false,
                ErrorMessage = "Delete is not available.",
            };
        }

        try
        {
            return kind switch
            {
                IssueIssuedHeaderKind.Invitation => DeleteInvitation(objectSpace, applicationProfileInstanceId, headerId),
                IssueIssuedHeaderKind.WorkPermit => DeleteWorkPermit(objectSpace, applicationProfileInstanceId, headerId),
                IssueIssuedHeaderKind.Rejection => DeleteRejection(objectSpace, applicationProfileInstanceId, headerId),
                IssueIssuedHeaderKind.BorderZone => DeleteBorderZone(objectSpace, applicationProfileInstanceId, headerId),
                IssueIssuedHeaderKind.WorkPermitLocationGrant => DeleteWorkPermitLocationGrant(objectSpace, applicationProfileInstanceId, headerId),
                _ => new IssueIssuedHeaderCreateResult { Succeeded = false, ErrorMessage = "Unknown header kind." },
            };
        }
        catch (Exception ex)
        {
            return new IssueIssuedHeaderCreateResult { Succeeded = false, ErrorMessage = ex.Message };
        }
    }

    private static IssueIssuedHeaderCreateResult DeleteInvitation(
        IObjectSpace objectSpace,
        Guid applicationProfileInstanceId,
        Guid headerId)
    {
        var invitation = objectSpace.GetObjectByKey<Invitation>(headerId);
        if (invitation == null)
            return new IssueIssuedHeaderCreateResult { Succeeded = false, ErrorMessage = "Invitation was not found." };

        if (invitation.ApplicationProfileInstance == null
            || invitation.ApplicationProfileInstance.ID != applicationProfileInstanceId)
        {
            return new IssueIssuedHeaderCreateResult
            {
                Succeeded = false,
                ErrorMessage = "This invitation does not belong to this application.",
            };
        }

        var items = objectSpace.GetObjectsQuery<InvitationItem>()
            .Where(i => i.Invitation != null && i.Invitation.ID == invitation.ID)
            .ToList();
        if (items.Any(i => IssuedDocumentLifecycle.IsUsed(i) || i.IssuedVisa != null))
        {
            return new IssueIssuedHeaderCreateResult
            {
                Succeeded = false,
                ErrorMessage = "Cannot delete this invitation — a visa was already issued from it.",
            };
        }

        foreach (var doc in (invitation.Documents ?? Array.Empty<InvitationDocument>()).ToList())
            objectSpace.Delete(doc);
        foreach (var image in (invitation.Images ?? Array.Empty<InvitationImage>()).ToList())
            objectSpace.Delete(image);
        foreach (var item in items)
            objectSpace.Delete(item);

        var caption = invitation.InvitationNumber?.Trim() ?? string.Empty;
        objectSpace.Delete(invitation);
        objectSpace.CommitChanges();

        return new IssueIssuedHeaderCreateResult
        {
            Succeeded = true,
            HeaderId = Guid.Empty,
            HeaderCaption = caption,
        };
    }

    private static IssueIssuedHeaderCreateResult DeleteWorkPermit(
        IObjectSpace objectSpace,
        Guid applicationProfileInstanceId,
        Guid headerId)
    {
        var workPermit = objectSpace.GetObjectByKey<WorkPermit>(headerId);
        if (workPermit == null)
            return new IssueIssuedHeaderCreateResult { Succeeded = false, ErrorMessage = "Work permit was not found." };
        if (workPermit.ApplicationProfileInstance == null
            || workPermit.ApplicationProfileInstance.ID != applicationProfileInstanceId)
        {
            return new IssueIssuedHeaderCreateResult
            {
                Succeeded = false,
                ErrorMessage = "This work permit does not belong to this application.",
            };
        }

        foreach (var item in (workPermit.WorkPermitItems ?? Array.Empty<WorkPermitItem>()).ToList())
            objectSpace.Delete(item);
        var caption = workPermit.WorkPermitNumber?.Trim() ?? string.Empty;
        objectSpace.Delete(workPermit);
        objectSpace.CommitChanges();
        return new IssueIssuedHeaderCreateResult { Succeeded = true, HeaderCaption = caption };
    }

    private static IssueIssuedHeaderCreateResult DeleteRejection(
        IObjectSpace objectSpace,
        Guid applicationProfileInstanceId,
        Guid headerId)
    {
        var rejection = objectSpace.GetObjectByKey<Rejection>(headerId);
        if (rejection == null)
            return new IssueIssuedHeaderCreateResult { Succeeded = false, ErrorMessage = "Rejection was not found." };
        if (rejection.ApplicationProfileInstance == null
            || rejection.ApplicationProfileInstance.ID != applicationProfileInstanceId)
        {
            return new IssueIssuedHeaderCreateResult
            {
                Succeeded = false,
                ErrorMessage = "This rejection does not belong to this application.",
            };
        }

        foreach (var item in (rejection.RejectionItems ?? Array.Empty<RejectionItem>()).ToList())
            objectSpace.Delete(item);
        var caption = rejection.RejectedDocNumber?.Trim() ?? string.Empty;
        objectSpace.Delete(rejection);
        objectSpace.CommitChanges();
        return new IssueIssuedHeaderCreateResult { Succeeded = true, HeaderCaption = caption };
    }

    private static IssueIssuedHeaderCreateResult DeleteBorderZone(
        IObjectSpace objectSpace,
        Guid applicationProfileInstanceId,
        Guid headerId)
    {
        var borderZone = objectSpace.GetObjectByKey<BorderZone>(headerId);
        if (borderZone == null)
            return new IssueIssuedHeaderCreateResult { Succeeded = false, ErrorMessage = "Border zone was not found." };
        if (borderZone.ApplicationProfileInstance == null
            || borderZone.ApplicationProfileInstance.ID != applicationProfileInstanceId)
        {
            return new IssueIssuedHeaderCreateResult
            {
                Succeeded = false,
                ErrorMessage = "This border zone does not belong to this application.",
            };
        }

        foreach (var item in (borderZone.BorderZoneItems ?? Array.Empty<BorderZoneItem>()).ToList())
            objectSpace.Delete(item);
        var caption = borderZone.BorderZoneNumber?.Trim() ?? string.Empty;
        objectSpace.Delete(borderZone);
        objectSpace.CommitChanges();
        return new IssueIssuedHeaderCreateResult { Succeeded = true, HeaderCaption = caption };
    }

    private static IssueIssuedHeaderCreateResult DeleteWorkPermitLocationGrant(
        IObjectSpace objectSpace,
        Guid applicationProfileInstanceId,
        Guid headerId)
    {
        var grant = objectSpace.GetObjectByKey<WorkPermitLocationGrant>(headerId);
        if (grant == null)
            return new IssueIssuedHeaderCreateResult { Succeeded = false, ErrorMessage = "Location permission was not found." };
        if (grant.ApplicationProfileInstance == null
            || grant.ApplicationProfileInstance.ID != applicationProfileInstanceId)
        {
            return new IssueIssuedHeaderCreateResult
            {
                Succeeded = false,
                ErrorMessage = "This location permission does not belong to this application.",
            };
        }

        foreach (var item in (grant.Items ?? Array.Empty<WorkPermitLocationGrantItem>()).ToList())
            objectSpace.Delete(item);
        var caption = grant.GrantNumber?.Trim() ?? string.Empty;
        objectSpace.Delete(grant);
        objectSpace.CommitChanges();
        return new IssueIssuedHeaderCreateResult { Succeeded = true, HeaderCaption = caption };
    }
    public static string? ValidateDocumentBytes(IObjectSpace objectSpace, string fileName, byte[] content)
    {
        if (content == null || content.Length == 0)
            return "The file is empty.";

        var maxMb = SystemSettings.TryGetInstance(objectSpace)?.MaxDocumentSizeInMB
            ?? SystemSettings.DefaultMaxDocumentSizeInMB;
        var maxBytes = Math.Max(1, maxMb) * 1024L * 1024L;
        if (content.LongLength > maxBytes)
            return $"The file exceeds the maximum allowed size of {maxMb} MB.";

        var probe = objectSpace.CreateObject<FileData>();
        probe.FileName = string.IsNullOrWhiteSpace(fileName) ? "invitation-copy.pdf" : Path.GetFileName(fileName.Trim());
        probe.Content = content;
        probe.Size = content.Length;
        try
        {
            if (!DocumentFileUploadConstraints.TryValidate(probe, out var validationError))
                return validationError ?? "The file is not valid.";
            return null;
        }
        finally
        {
            objectSpace.Delete(probe);
        }
    }

    public static IssueIssuedHeaderCreateResult AddDocument(
        IObjectSpace objectSpace,
        Guid applicationProfileInstanceId,
        IssueIssuedHeaderKind kind,
        Guid headerId,
        string fileName,
        byte[] content)
    {
        if (objectSpace == null || applicationProfileInstanceId == Guid.Empty || headerId == Guid.Empty)
        {
            return new IssueIssuedHeaderCreateResult
            {
                Succeeded = false,
                ErrorMessage = "Upload is not available.",
            };
        }

        var validationError = ValidateDocumentBytes(objectSpace, fileName, content);
        if (!string.IsNullOrEmpty(validationError))
        {
            return new IssueIssuedHeaderCreateResult
            {
                Succeeded = false,
                ErrorMessage = validationError,
            };
        }

        try
        {
            if (!HeaderBelongsToInstance(objectSpace, kind, headerId, applicationProfileInstanceId))
            {
                return new IssueIssuedHeaderCreateResult
                {
                    Succeeded = false,
                    ErrorMessage = "This record does not belong to this application.",
                };
            }

            var file = objectSpace.CreateObject<FileData>();
            file.FileName = string.IsNullOrWhiteSpace(fileName) ? "invitation-copy.pdf" : Path.GetFileName(fileName.Trim());
            file.Content = content;
            file.Size = content.Length;

            switch (kind)
            {
                case IssueIssuedHeaderKind.Invitation:
                {
                    var invitation = objectSpace.GetObjectByKey<Invitation>(headerId);
                    var doc = objectSpace.CreateObject<InvitationDocument>();
                    doc.Invitation = invitation;
                    doc.File = file;
                    invitation!.Documents ??= new System.Collections.ObjectModel.ObservableCollection<InvitationDocument>();
                    invitation.Documents.Add(doc);
                    break;
                }
                case IssueIssuedHeaderKind.WorkPermit:
                {
                    var workPermit = objectSpace.GetObjectByKey<WorkPermit>(headerId);
                    var doc = objectSpace.CreateObject<WorkPermitDocument>();
                    doc.WorkPermit = workPermit;
                    doc.File = file;
                    workPermit!.Documents ??= new System.Collections.ObjectModel.ObservableCollection<WorkPermitDocument>();
                    workPermit.Documents.Add(doc);
                    break;
                }
                case IssueIssuedHeaderKind.Rejection:
                {
                    var rejection = objectSpace.GetObjectByKey<Rejection>(headerId);
                    var doc = objectSpace.CreateObject<RejectionDocument>();
                    doc.Rejection = rejection;
                    doc.File = file;
                    rejection!.Documents ??= new System.Collections.ObjectModel.ObservableCollection<RejectionDocument>();
                    rejection.Documents.Add(doc);
                    break;
                }
                case IssueIssuedHeaderKind.BorderZone:
                {
                    var borderZone = objectSpace.GetObjectByKey<BorderZone>(headerId);
                    var doc = objectSpace.CreateObject<BorderZoneDocument>();
                    doc.BorderZone = borderZone;
                    doc.File = file;
                    borderZone!.Documents ??= new System.Collections.ObjectModel.ObservableCollection<BorderZoneDocument>();
                    borderZone.Documents.Add(doc);
                    break;
                }
                case IssueIssuedHeaderKind.WorkPermitLocationGrant:
                {
                    var grantDocHost = objectSpace.GetObjectByKey<WorkPermitLocationGrant>(headerId);
                    var grantDoc = objectSpace.CreateObject<WorkPermitLocationGrantDocument>();
                    grantDoc.Grant = grantDocHost;
                    grantDoc.File = file;
                    grantDocHost!.Documents ??= new System.Collections.ObjectModel.ObservableCollection<WorkPermitLocationGrantDocument>();
                    grantDocHost.Documents.Add(grantDoc);
                    break;
                }
                default:
                    objectSpace.Delete(file);
                    return new IssueIssuedHeaderCreateResult
                    {
                        Succeeded = false,
                        ErrorMessage = "Unknown header kind.",
                    };
            }

            objectSpace.CommitChanges();
            return new IssueIssuedHeaderCreateResult { Succeeded = true, HeaderId = headerId };
        }
        catch (Exception ex)
        {
            return new IssueIssuedHeaderCreateResult { Succeeded = false, ErrorMessage = ex.Message };
        }
    }

    public static IssueIssuedHeaderCreateResult RemoveDocument(
        IObjectSpace objectSpace,
        Guid applicationProfileInstanceId,
        IssueIssuedHeaderKind kind,
        Guid headerId,
        Guid documentId)
    {
        if (objectSpace == null || headerId == Guid.Empty || documentId == Guid.Empty)
        {
            return new IssueIssuedHeaderCreateResult
            {
                Succeeded = false,
                ErrorMessage = "Remove is not available.",
            };
        }

        try
        {
            if (!HeaderBelongsToInstance(objectSpace, kind, headerId, applicationProfileInstanceId))
            {
                return new IssueIssuedHeaderCreateResult
                {
                    Succeeded = false,
                    ErrorMessage = "This record does not belong to this application.",
                };
            }

            switch (kind)
            {
                case IssueIssuedHeaderKind.Invitation:
                {
                    var doc = objectSpace.GetObjectByKey<InvitationDocument>(documentId);
                    if (doc?.Invitation == null || doc.Invitation.ID != headerId)
                        return new IssueIssuedHeaderCreateResult { Succeeded = false, ErrorMessage = "File was not found." };
                    if (doc.File != null)
                        objectSpace.Delete(doc.File);
                    objectSpace.Delete(doc);
                    break;
                }
                case IssueIssuedHeaderKind.WorkPermit:
                {
                    var doc = objectSpace.GetObjectByKey<WorkPermitDocument>(documentId);
                    if (doc?.WorkPermit == null || doc.WorkPermit.ID != headerId)
                        return new IssueIssuedHeaderCreateResult { Succeeded = false, ErrorMessage = "File was not found." };
                    if (doc.File != null)
                        objectSpace.Delete(doc.File);
                    objectSpace.Delete(doc);
                    break;
                }
                case IssueIssuedHeaderKind.Rejection:
                {
                    var doc = objectSpace.GetObjectByKey<RejectionDocument>(documentId);
                    if (doc?.Rejection == null || doc.Rejection.ID != headerId)
                        return new IssueIssuedHeaderCreateResult { Succeeded = false, ErrorMessage = "File was not found." };
                    if (doc.File != null)
                        objectSpace.Delete(doc.File);
                    objectSpace.Delete(doc);
                    break;
                }
                case IssueIssuedHeaderKind.BorderZone:
                {
                    var doc = objectSpace.GetObjectByKey<BorderZoneDocument>(documentId);
                    if (doc?.BorderZone == null || doc.BorderZone.ID != headerId)
                        return new IssueIssuedHeaderCreateResult { Succeeded = false, ErrorMessage = "File was not found." };
                    if (doc.File != null)
                        objectSpace.Delete(doc.File);
                    objectSpace.Delete(doc);
                    break;
                }
                case IssueIssuedHeaderKind.WorkPermitLocationGrant:
                {
                    var doc = objectSpace.GetObjectByKey<WorkPermitLocationGrantDocument>(documentId);
                    if (doc?.Grant == null || doc.Grant.ID != headerId)
                        return new IssueIssuedHeaderCreateResult { Succeeded = false, ErrorMessage = "Document was not found." };
                    objectSpace.Delete(doc);
                    break;
                }
                default:
                    return new IssueIssuedHeaderCreateResult { Succeeded = false, ErrorMessage = "Unknown header kind." };
            }

            objectSpace.CommitChanges();
            return new IssueIssuedHeaderCreateResult { Succeeded = true, HeaderId = headerId };
        }
        catch (Exception ex)
        {
            return new IssueIssuedHeaderCreateResult { Succeeded = false, ErrorMessage = ex.Message };
        }
    }

    private static bool HeaderBelongsToInstance(
        IObjectSpace objectSpace,
        IssueIssuedHeaderKind kind,
        Guid headerId,
        Guid applicationProfileInstanceId)
    {
        return kind switch
        {
            IssueIssuedHeaderKind.Invitation => objectSpace.GetObjectByKey<Invitation>(headerId)
                is Invitation inv && inv.ApplicationProfileInstance?.ID == applicationProfileInstanceId,
            IssueIssuedHeaderKind.WorkPermit => objectSpace.GetObjectByKey<WorkPermit>(headerId)
                is WorkPermit wp && wp.ApplicationProfileInstance?.ID == applicationProfileInstanceId,
            IssueIssuedHeaderKind.Rejection => objectSpace.GetObjectByKey<Rejection>(headerId)
                is Rejection rj && rj.ApplicationProfileInstance?.ID == applicationProfileInstanceId,
            IssueIssuedHeaderKind.BorderZone => objectSpace.GetObjectByKey<BorderZone>(headerId)
                is BorderZone bz && bz.ApplicationProfileInstance?.ID == applicationProfileInstanceId,
            IssueIssuedHeaderKind.WorkPermitLocationGrant => objectSpace.GetObjectByKey<WorkPermitLocationGrant>(headerId)
                is WorkPermitLocationGrant g && g.ApplicationProfileInstance?.ID == applicationProfileInstanceId,
            _ => false,
        };
    }

    private static void BindDocuments(
        IObjectSpace objectSpace,
        IssueIssuedHeaderComposeDraft draft,
        IssueIssuedHeaderKind kind,
        Guid headerId)
    {
        draft.Documents.Clear();
        foreach (var row in QueryDocumentRows(objectSpace, kind, headerId))
            draft.Documents.Add(row);
    }

    public static IReadOnlyList<IssueIssuedHeaderDocumentRow> ListDocuments(
        IObjectSpace objectSpace,
        IssueIssuedHeaderKind kind,
        Guid headerId) =>
        QueryDocumentRows(objectSpace, kind, headerId);

    private static IReadOnlyList<IssueIssuedHeaderDocumentRow> QueryDocumentRows(
        IObjectSpace objectSpace,
        IssueIssuedHeaderKind kind,
        Guid headerId)
    {
        if (objectSpace == null || headerId == Guid.Empty)
            return Array.Empty<IssueIssuedHeaderDocumentRow>();

        return kind switch
        {
            IssueIssuedHeaderKind.Invitation => objectSpace.GetObjectsQuery<InvitationDocument>()
                .Where(d => d.Invitation != null && d.Invitation.ID == headerId)
                .ToList()
                .Select(ToDocumentRow)
                .Where(r => r != null)
                .Select(r => r!)
                .ToList(),
            IssueIssuedHeaderKind.WorkPermit => objectSpace.GetObjectsQuery<WorkPermitDocument>()
                .Where(d => d.WorkPermit != null && d.WorkPermit.ID == headerId)
                .ToList()
                .Select(ToDocumentRow)
                .Where(r => r != null)
                .Select(r => r!)
                .ToList(),
            IssueIssuedHeaderKind.Rejection => objectSpace.GetObjectsQuery<RejectionDocument>()
                .Where(d => d.Rejection != null && d.Rejection.ID == headerId)
                .ToList()
                .Select(ToDocumentRow)
                .Where(r => r != null)
                .Select(r => r!)
                .ToList(),
            IssueIssuedHeaderKind.BorderZone => objectSpace.GetObjectsQuery<BorderZoneDocument>()
                .Where(d => d.BorderZone != null && d.BorderZone.ID == headerId)
                .ToList()
                .Select(ToDocumentRow)
                .Where(r => r != null)
                .Select(r => r!)
                .ToList(),
            IssueIssuedHeaderKind.WorkPermitLocationGrant => objectSpace.GetObjectsQuery<WorkPermitLocationGrantDocument>()
                .Where(d => d.Grant != null && d.Grant.ID == headerId)
                .ToList()
                .Select(ToDocumentRow)
                .Where(r => r != null)
                .Select(r => r!)
                .ToList(),
            _ => Array.Empty<IssueIssuedHeaderDocumentRow>(),
        };
    }

    private static IssueIssuedHeaderDocumentRow? ToDocumentRow(DocumentBase? doc)
    {
        if (doc == null)
            return null;
        var name = doc.File?.FileName?.Trim();
        if (string.IsNullOrWhiteSpace(name) && (doc.File == null || doc.File.Size <= 0))
            return null;
        return new IssueIssuedHeaderDocumentRow
        {
            DocumentId = doc.ID,
            FileName = string.IsNullOrWhiteSpace(name) ? "Attachment" : name,
            SizeBytes = doc.File?.Size ?? 0,
        };
    }

    public static IssueIssuedHeaderComposeDraft? LoadDraft(IObjectSpace objectSpace, Guid applicationId, IssueIssuedHeaderKind kind, Guid? excludeInvitationIdFromOccupancy = null, Guid? sourceVisaId = null)
    {
        if (objectSpace == null || applicationId == Guid.Empty)
            return null;

        var instance = objectSpace.GetObjectByKey<ApplicationProfileInstance>(applicationId);
        if (instance == null)
            return null;

        var catalogKey = CatalogKeyFor(kind);
        if (!ApplicationWorkspaceIssuedRecordsCatalog.IsVisible(instance, catalogKey))
            return null;

        // Person ids already on an issued invitation letter for this case (query — not lazy navigations).
        // When editing one invitation, exclude it so its own people are not locked as "on another".
        var onOtherInvitation = kind == IssueIssuedHeaderKind.Invitation
            ? LoadInvitationOccupancyMap(objectSpace, applicationId, excludeInvitationIdFromOccupancy)
            : new Dictionary<Guid, string>();

        var defaultWpLocations = instance.MovementPermitLocation?.Trim() ?? string.Empty;
        var excluded = IssueIssuedSeretmezlikGate.ExcludedPersonIds(objectSpace, instance);
        // Create: hide Seretmezlik. Edit: keep people already on this letter even if excluded.
        var retainOnHeader = excludeInvitationIdFromOccupancy is Guid editHeaderId && editHeaderId != Guid.Empty
            ? LoadPersonIdsOnHeader(objectSpace, kind, editHeaderId)
            : null;
        var people = ApplicationRosterHelper.GetRosterPeople(instance)
            .Where(p => p != null)
            .Where(p =>
                !IssueIssuedSeretmezlikGate.IsExcluded(p!.ID, excluded)
                || (retainOnHeader != null && retainOnHeader.Contains(p.ID)))
            .Where(p => (kind != IssueIssuedHeaderKind.WorkPermit && kind != IssueIssuedHeaderKind.WorkPermitLocationGrant) || p!.IsEmployee)
            .OrderBy(p => p!.LastName)
            .ThenBy(p => p!.FirstName)
            .Select(p =>
            {
                var passport = ApplicationProfileInstancePersonValidItems.ResolvePassport(p);
                var ready = passport != null;
                var onOther = onOtherInvitation.TryGetValue(p!.ID, out var otherNumber);
                var include = kind switch
                {
                    IssueIssuedHeaderKind.Invitation => ready && !onOther,
                    // Create: officer opts employees in — same as issued visas.
                    IssueIssuedHeaderKind.WorkPermit => false,
                    IssueIssuedHeaderKind.WorkPermitLocationGrant => p.IsEmployee && ready,
                    _ => true,
                };
                var status = !ready
                    ? "Missing passport"
                    : onOther
                        ? (string.IsNullOrWhiteSpace(otherNumber) ? "Already on an invitation" : $"On invitation {otherNumber}")
                        : "Ready";
                var line = new IssueIssuedHeaderPersonLineDraft
                {
                    PersonId = p.ID,
                    PersonName = p.FullName?.Trim() ?? p.ToString() ?? string.Empty,
                    PassportId = passport?.ID,
                    PassportNumber = passport?.PassportNumber?.Trim() ?? string.Empty,
                    PassportExpiration = passport?.ExpirationDate,
                    Include = include,
                    IncludeLocked = kind == IssueIssuedHeaderKind.Invitation && onOther,
                    IsReady = ready,
                    StatusCaption = status,
                    IsEmployee = p.IsEmployee,
                };
                if (kind == IssueIssuedHeaderKind.WorkPermit)
                    ApplyWorkPermitCardDefaults(objectSpace, p, line, defaultWpLocations, instance);
                else if (kind == IssueIssuedHeaderKind.WorkPermitLocationGrant)
                    ApplyWorkPermitLocationGrantCardDefaults(objectSpace, p, line, defaultWpLocations, instance);
                else if (kind == IssueIssuedHeaderKind.BorderZone)
                    ApplyBorderZoneCardDefaults(objectSpace, p, line, instance);
                return line;
            })
            .Where(line => kind != IssueIssuedHeaderKind.Invitation || !line.IncludeLocked)
            .ToList();

        var visaCategories = kind == IssueIssuedHeaderKind.Invitation
            ? objectSpace.GetObjectsQuery<VisaCategory>()
                .OrderBy(c => c.NameTm)
                .Select(c => new IssueIssuedHeaderLookupOption { Id = c.ID, Caption = c.NameTm ?? c.Code ?? c.ID.ToString("N") })
                .ToList()
            : new List<IssueIssuedHeaderLookupOption>();
        var visaPeriods = kind == IssueIssuedHeaderKind.Invitation
            ? objectSpace.GetObjectsQuery<VisaPeriod>()
                .OrderBy(c => c.NameTm)
                .Select(c => new IssueIssuedHeaderLookupOption { Id = c.ID, Caption = c.NameTm ?? c.Code ?? c.ID.ToString("N") })
                .ToList()
            : new List<IssueIssuedHeaderLookupOption>();
        var validityDurations = new List<IssueIssuedHeaderLookupOption>();

        Guid? defaultCategoryId = kind == IssueIssuedHeaderKind.Invitation
            ? FirstAssignedId(
                instance.VisaCategory?.ID,
                objectSpace.GetObjectsQuery<VisaCategory>().Where(c => c.IsDefault).Select(c => (Guid?)c.ID).FirstOrDefault(),
                visaCategories.FirstOrDefault()?.Id)
            : null;
        Guid? defaultPeriodId = kind == IssueIssuedHeaderKind.Invitation
            ? FirstAssignedId(
                instance.VisaPeriod?.ID,
                objectSpace.GetObjectsQuery<VisaPeriod>().Where(c => c.IsDefault).Select(c => (Guid?)c.ID).FirstOrDefault(),
                visaPeriods.FirstOrDefault()?.Id)
            : null;
        Guid? defaultDurationId = null;

        var defaultBorderZone = kind == IssueIssuedHeaderKind.Invitation
            ? CasePersonRequestedLocation.ResolveBorderZoneForInvitationHeader(
                objectSpace,
                instance,
                BorderZoneSelectionHelper.ResolveForIssuedVisa(null, instance))
            : string.Empty;
        DateTime? expirationDate = kind == IssueIssuedHeaderKind.Invitation
            ? Invitation.ExpirationFromIssued(DateTime.Today)
            : null;
        DateTime? workPermitEndDate = null;

        // Çakylygy üýtgetmek: prefill expiry/category/period/border from the invitation being changed.
        if (kind == IssueIssuedHeaderKind.Invitation && IsChangeInvitationCase(instance))
        {
            var source = TryResolveChangeInvitationSource(objectSpace, instance);
            ApplyChangeInvitationSourceDefaults(
                source,
                ref expirationDate,
                ref defaultCategoryId,
                ref defaultPeriodId,
                ref defaultBorderZone,
                ref workPermitEndDate);
        }

        var draft = new IssueIssuedHeaderComposeDraft
        {
            Kind = kind,
            ApplicationProfileInstanceId = applicationId,
            ApplicationCaption = instance.FullApplicationNumber?.Trim()
                ?? instance.ApplicationNumber?.ToString()
                ?? applicationId.ToString("N")[..8],
            Title = kind switch
            {
                IssueIssuedHeaderKind.Invitation => "New invitation",
                IssueIssuedHeaderKind.WorkPermit => "New work permit",
                IssueIssuedHeaderKind.Rejection => "New rejection",
                IssueIssuedHeaderKind.BorderZone => "New border zone",
                IssueIssuedHeaderKind.WorkPermitLocationGrant => "New location permission",
                _ => "New issued record",
            },
            HeaderNumber = string.Empty,
            PrimaryDate = DateTime.Today,
            ExpirationDate = expirationDate,
            VisaCategoryId = defaultCategoryId,
            VisaPeriodId = defaultPeriodId,
            BorderZoneLocation = defaultBorderZone,
            ValidityDurationId = defaultDurationId,
            VisaCategories = visaCategories,
            VisaPeriods = visaPeriods,
            ValidityDurations = validityDurations,
            People = people,
            ShowWorkPermitEndDate = kind == IssueIssuedHeaderKind.Invitation
                && ApplicationProfileConfigurationResolver.CanIssueInvitation(instance)
                && ApplicationProfileConfigurationResolver.CanIssueWorkPermit(instance),
            WorkPermitEndDate = workPermitEndDate,
        };

        if (kind == IssueIssuedHeaderKind.BorderZone && excludeInvitationIdFromOccupancy == null)
        {
            var resolvedVisaId = sourceVisaId is Guid sid && sid != Guid.Empty
                ? sid
                : TryResolveNextUngrantedSourceVisaId(objectSpace, applicationId);
            if (resolvedVisaId is Guid visaId && visaId != Guid.Empty)
                ApplyBorderZoneSourceVisaToDraft(objectSpace, instance, draft, visaId);
        }

        return draft;
    }

    /// <summary>
    /// Case result is an invitation and a work permit (for example Çakylyk we iş Rugsatnamasyny Almak).
    /// </summary>
    public static bool ProducesInvitationAndWorkPermit(ApplicationProfileInstance? instance) =>
        ApplicationProfileConfigurationResolver.CanIssueInvitation(instance)
        && ApplicationProfileConfigurationResolver.CanIssueWorkPermit(instance);

    /// <summary>
    /// True for Çakylygy üýtgetmek (<c>change_invitation</c> / <see cref="ApplicationProfile.ChangeInvitations"/>).
    /// </summary>
    public static bool IsChangeInvitationCase(ApplicationProfileInstance? instance)
    {
        if (instance == null)
            return false;

        if (instance.ApplicationProfile?.ChangeInvitations == true)
            return true;

        if (ApplicationProfileInvitationAddressPolicy.IsChangeInvitation(null, instance.ApplicationProfile?.Code))
            return true;

        return ApplicationProfileInvitationAddressPolicy.IsChangeInvitationType(instance.ApplicationType);
    }

    /// <summary>
    /// Invitation being changed: linked People &amp; links <see cref="InvitationItem"/> pin(s), else roster current.
    /// Does not use invitations already issued on this case.
    /// </summary>
    public static Invitation? TryResolveChangeInvitationSource(
        IObjectSpace objectSpace,
        ApplicationProfileInstance instance)
    {
        if (instance == null)
            return null;

        if (objectSpace != null && instance.ID != Guid.Empty)
        {
            var linked = objectSpace.GetObjectsQuery<InvitationItem>()
                .Where(i =>
                    i.Invitation != null
                    && i.ApplicationProfileInstances.Any(a => a.ID == instance.ID))
                .ToList();
            var fromPins = PickInvitationHeader(linked.Select(i => i.Invitation));
            if (fromPins != null)
                return fromPins;
        }

        if (instance.InvitationItems != null)
        {
            var fromNav = PickInvitationHeader(instance.InvitationItems.Select(i => i?.Invitation));
            if (fromNav != null)
                return fromNav;
        }

        var fromRoster = PickInvitationHeader(
            ApplicationRosterHelper.GetMergeLineItems(instance)
                .Select(line => line.CurrentInvitationItem?.Invitation));
        return fromRoster;
    }

    /// <summary>
    /// Copies exact expiry, visa category, visa period, and border zone (including Ýok) from the source invitation.
    /// Number and issued date are left to the caller (new / today).
    /// </summary>
    public static void ApplyChangeInvitationSourceDefaults(
        Invitation? source,
        ref DateTime? expirationDate,
        ref Guid? visaCategoryId,
        ref Guid? visaPeriodId,
        ref string borderZoneLocation,
        ref DateTime? workPermitEndDate)
    {
        if (source == null)
            return;

        if (source.ExpirationDate is DateTime expiry && expiry != default)
            expirationDate = expiry.Date;

        if (source.VisaCategory != null)
            visaCategoryId = source.VisaCategory.ID;

        if (source.VisaPeriod != null)
            visaPeriodId = source.VisaPeriod.ID;

        borderZoneLocation = string.IsNullOrWhiteSpace(source.BorderZoneLocation)
            ? BorderZoneSelectionHelper.NoneValue
            : source.BorderZoneLocation.Trim();

        if (source.WorkPermitEndDate is DateTime workPermitEnd && workPermitEnd != default)
            workPermitEndDate = workPermitEnd.Date;
    }

    private static Invitation? PickInvitationHeader(IEnumerable<Invitation?> invitations)
    {
        Invitation? first = null;
        foreach (var invitation in invitations)
        {
            if (invitation == null)
                continue;
            first ??= invitation;
            if (!string.IsNullOrWhiteSpace(invitation.InvitationNumber))
                return invitation;
        }

        return first;
    }

    public static IssueIssuedHeaderCreateResult Create(
        IObjectSpace objectSpace,
        IssueIssuedHeaderComposeDraft draft)
    {
        if (objectSpace == null || draft == null)
        {
            return new IssueIssuedHeaderCreateResult
            {
                Succeeded = false,
                ErrorMessage = "Compose session is not available.",
            };
        }

        var selected = draft.Kind == IssueIssuedHeaderKind.Invitation
            ? SanitizeInvitationPersonSelection(draft)
            : draft.Kind == IssueIssuedHeaderKind.WorkPermit || draft.Kind == IssueIssuedHeaderKind.WorkPermitLocationGrant
                ? draft.People.Where(p => p.Include && p.IsEmployee).ToList()
                : draft.People.Where(p => p.Include).ToList();
        if (selected.Count == 0)
        {
            return new IssueIssuedHeaderCreateResult
            {
                Succeeded = false,
                ErrorMessage = "Select at least one person for the letter.",
            };
        }

        var notReady = selected.Where(p => !p.IsReady).ToList();
        if (notReady.Count > 0)
        {
            return new IssueIssuedHeaderCreateResult
            {
                Succeeded = false,
                ErrorMessage = $"Cannot create — {notReady.Count} selected person(s) have no passport.",
            };
        }

        if (string.IsNullOrWhiteSpace(draft.HeaderNumber))
        {
            return new IssueIssuedHeaderCreateResult
            {
                Succeeded = false,
                ErrorMessage = draft.Kind switch
                {
                    IssueIssuedHeaderKind.Invitation => "Invitation number is required.",
                    IssueIssuedHeaderKind.WorkPermit => "Work permit number is required.",
                    IssueIssuedHeaderKind.Rejection => "Rejected document number is required.",
                    IssueIssuedHeaderKind.BorderZone => "Border zone number is required.",
                    IssueIssuedHeaderKind.WorkPermitLocationGrant => "Grant number is required.",
                    _ => "Number is required.",
                },
            };
        }

        var instance = objectSpace.GetObjectByKey<ApplicationProfileInstance>(draft.ApplicationProfileInstanceId);
        if (instance == null)
        {
            return new IssueIssuedHeaderCreateResult
            {
                Succeeded = false,
                ErrorMessage = "Application profile instance was not found.",
            };
        }

        var excludedCreate = IssueIssuedSeretmezlikGate.RejectIfSelectingExcluded(
            objectSpace,
            instance,
            selected.Select(p => (p.PersonId, p.ExistingLineId, p.PersonName)));
        if (excludedCreate != null)
        {
            return new IssueIssuedHeaderCreateResult
            {
                Succeeded = false,
                ErrorMessage = excludedCreate,
            };
        }

        if ((draft.Kind == IssueIssuedHeaderKind.Invitation || draft.Kind == IssueIssuedHeaderKind.WorkPermit)
            && !ApplicationProcessNumberHelper.TryRequireForIssued(instance, out var processNumberError))
        {
            return new IssueIssuedHeaderCreateResult
            {
                Succeeded = false,
                ErrorMessage = processNumberError,
            };
        }

        if (draft.Kind == IssueIssuedHeaderKind.WorkPermitLocationGrant)
        {
            var grantError = ValidateWorkPermitLocationGrantCards(selected);
            if (grantError != null)
            {
                return new IssueIssuedHeaderCreateResult
                {
                    Succeeded = false,
                    ErrorMessage = grantError,
                };
            }
        }

        if (draft.Kind == IssueIssuedHeaderKind.BorderZone)
        {
            var borderZoneError = ValidateBorderZoneCards(selected);
            if (borderZoneError != null)
            {
                return new IssueIssuedHeaderCreateResult
                {
                    Succeeded = false,
                    ErrorMessage = borderZoneError,
                };
            }
        }

        if (draft.Kind == IssueIssuedHeaderKind.WorkPermit)
        {
            var already = objectSpace.GetObjectsQuery<WorkPermit>()
                .Any(w => w.ApplicationProfileInstance != null
                    && w.ApplicationProfileInstance.ID == instance.ID);
            if (already)
            {
                return new IssueIssuedHeaderCreateResult
                {
                    Succeeded = false,
                    ErrorMessage = "This case already has a work permit.",
                };
            }

            var wpError = ValidateWorkPermitCards(selected);
            if (wpError != null)
            {
                return new IssueIssuedHeaderCreateResult
                {
                    Succeeded = false,
                    ErrorMessage = wpError,
                };
            }
        }

        if (draft.Kind == IssueIssuedHeaderKind.Invitation)
        {
            var dup = FindPeopleAlreadyOnInvitation(objectSpace, instance.ID, selected.Select(p => p.PersonId), excludeInvitationId: null);
            if (dup.Count > 0)
            {
                return new IssueIssuedHeaderCreateResult
                {
                    Succeeded = false,
                    ErrorMessage = FormatAlreadyOnInvitationError(dup),
                };
            }
        }

        try
        {
            return draft.Kind switch
            {
                IssueIssuedHeaderKind.Invitation => CreateInvitation(objectSpace, instance, draft, selected),
                IssueIssuedHeaderKind.WorkPermit => CreateWorkPermit(objectSpace, instance, draft, selected),
                IssueIssuedHeaderKind.Rejection => CreateRejection(objectSpace, instance, draft, selected),
                IssueIssuedHeaderKind.BorderZone => CreateBorderZone(objectSpace, instance, draft, selected),
                IssueIssuedHeaderKind.WorkPermitLocationGrant => CreateWorkPermitLocationGrant(objectSpace, instance, draft, selected),
                _ => new IssueIssuedHeaderCreateResult { Succeeded = false, ErrorMessage = "Unknown header kind." },
            };
        }
        catch (Exception ex)
        {
            return new IssueIssuedHeaderCreateResult
            {
                Succeeded = false,
                ErrorMessage = ex.Message,
            };
        }
    }


    /// <summary>
    /// Invitation edit/create: never treat "on another letter" rows as selected, even if Include is stale.
    /// </summary>
    private static List<IssueIssuedHeaderPersonLineDraft> SanitizeInvitationPersonSelection(
        IssueIssuedHeaderComposeDraft draft)
    {
        if (draft?.People == null)
            return new List<IssueIssuedHeaderPersonLineDraft>();

        return draft.People
            .Where(p =>
                p.Include
                && p.PersonId != Guid.Empty
                && (p.ExistingLineId is Guid || !p.IncludeLocked))
            .ToList();
    }

    private static HashSet<Guid> QueryInvitationPersonIds(IObjectSpace objectSpace, Guid invitationId)
    {
        if (objectSpace == null || invitationId == Guid.Empty)
            return new HashSet<Guid>();

        return IssuedDocumentLifecycle.WhereInvitationItemNotCancelled(
            objectSpace.GetObjectsQuery<InvitationItem>()
                .Where(ii =>
                    ii.Invitation != null
                    && ii.Invitation.ID == invitationId
                    && ii.Person != null))
            .Select(ii => ii.Person!.ID)
            .ToHashSet();
    }

    private static HashSet<Guid> LoadPersonIdsOnHeader(
        IObjectSpace objectSpace,
        IssueIssuedHeaderKind kind,
        Guid headerId)
    {
        if (objectSpace == null || headerId == Guid.Empty)
            return new HashSet<Guid>();

        return kind switch
        {
            IssueIssuedHeaderKind.Invitation => QueryInvitationPersonIds(objectSpace, headerId),
            IssueIssuedHeaderKind.WorkPermit => objectSpace.GetObjectsQuery<WorkPermitItem>()
                .Where(i => i.WorkPermit != null && i.WorkPermit.ID == headerId && i.Person != null)
                .Select(i => i.Person!.ID)
                .ToHashSet(),
            IssueIssuedHeaderKind.Rejection => objectSpace.GetObjectsQuery<RejectionItem>()
                .Where(i => i.Rejection != null && i.Rejection.ID == headerId && i.Person != null)
                .Select(i => i.Person!.ID)
                .ToHashSet(),
            IssueIssuedHeaderKind.BorderZone => objectSpace.GetObjectsQuery<BorderZoneItem>()
                .Where(i => i.BorderZone != null && i.BorderZone.ID == headerId && i.Person != null)
                .Select(i => i.Person!.ID)
                .ToHashSet(),
            IssueIssuedHeaderKind.WorkPermitLocationGrant => objectSpace.GetObjectsQuery<WorkPermitLocationGrantItem>()
                .Where(i => i.Grant != null && i.Grant.ID == headerId && i.Person != null)
                .Select(i => i.Person!.ID)
                .ToHashSet(),
            _ => new HashSet<Guid>(),
        };
    }
    /// <summary>
    /// True when a new invitation or work permit cannot be issued because nobody on the case is still waiting.
    /// Invitation: every roster person is already on an issued invitation.
    /// Work permit: there are no employees, or every employee already has a line on this case's permit.
    /// </summary>
    public static bool NothingLeftToIssue(IObjectSpace objectSpace, Guid applicationId, IssueIssuedHeaderKind kind)
    {
        if (objectSpace == null || applicationId == Guid.Empty)
            return false;
        if (kind != IssueIssuedHeaderKind.Invitation && kind != IssueIssuedHeaderKind.WorkPermit)
            return false;

        var instance = objectSpace.GetObjectByKey<ApplicationProfileInstance>(applicationId);
        if (instance == null)
            return false;

        var excluded = IssueIssuedSeretmezlikGate.ExcludedPersonIds(objectSpace, instance);
        var roster = ApplicationRosterHelper.GetRosterPeople(instance)
            .Where(p => p != null && p.ID != Guid.Empty)
            .Where(p => !IssueIssuedSeretmezlikGate.IsExcluded(p!.ID, excluded))
            .ToList();

        if (kind == IssueIssuedHeaderKind.Invitation)
        {
            var occupied = LoadInvitationOccupancyMap(objectSpace, applicationId, null);
            return !roster.Any(p => !occupied.ContainsKey(p!.ID));
        }

        var employees = roster.Where(p => p!.IsEmployee).ToList();
        if (employees.Count == 0)
            return true;

        var onPermit = objectSpace.GetObjectsQuery<WorkPermitItem>()
            .Where(i => i.Person != null
                && i.WorkPermit != null
                && i.WorkPermit.ApplicationProfileInstance != null
                && i.WorkPermit.ApplicationProfileInstance.ID == applicationId)
            .Select(i => i.Person!.ID)
            .ToHashSet();
        return employees.All(p => onPermit.Contains(p!.ID));
    }

    private static Dictionary<Guid, string> LoadInvitationOccupancyMap(
        IObjectSpace objectSpace,
        Guid applicationProfileInstanceId,
        Guid? excludeInvitationId)
    {
        if (objectSpace == null || applicationProfileInstanceId == Guid.Empty)
            return new Dictionary<Guid, string>();

        var invitationQuery = objectSpace.GetObjectsQuery<Invitation>()
            .Where(inv =>
                inv.ApplicationProfileInstance != null
                && inv.ApplicationProfileInstance.ID == applicationProfileInstanceId);
        if (excludeInvitationId is Guid excludeId && excludeId != Guid.Empty)
            invitationQuery = invitationQuery.Where(inv => inv.ID != excludeId);

        var invitationNumbers = invitationQuery
            .Select(inv => new { inv.ID, Number = inv.InvitationNumber ?? string.Empty })
            .ToList();
        if (invitationNumbers.Count == 0)
            return new Dictionary<Guid, string>();

        var invitationIds = invitationNumbers.Select(x => x.ID).ToHashSet();
        var numberByInvitation = invitationNumbers.ToDictionary(x => x.ID, x => x.Number.Trim());

        return IssuedDocumentLifecycle.WhereInvitationItemNotCancelled(
            objectSpace.GetObjectsQuery<InvitationItem>()
                .Where(ii =>
                    ii.Person != null
                    && ii.Invitation != null
                    && invitationIds.Contains(ii.Invitation.ID)))
            .Select(ii => new { PersonId = ii.Person!.ID, InvitationId = ii.Invitation!.ID })
            .AsEnumerable()
            .GroupBy(x => x.PersonId)
            .ToDictionary(
                g => g.Key,
                g => numberByInvitation.TryGetValue(g.First().InvitationId, out var n) ? n : string.Empty);
    }
    /// <summary>
    /// People already listed on an invitation letter for this case (DB query — not navigation collections).
    /// </summary>
    private static List<(string PersonName, string InvitationNumber)> FindPeopleAlreadyOnInvitation(
        IObjectSpace objectSpace,
        Guid applicationProfileInstanceId,
        IEnumerable<Guid> personIds,
        Guid? excludeInvitationId)
    {
        var wanted = personIds.Where(id => id != Guid.Empty).ToHashSet();
        if (wanted.Count == 0 || applicationProfileInstanceId == Guid.Empty)
            return new List<(string, string)>();

        var invitationQuery = objectSpace.GetObjectsQuery<Invitation>()
            .Where(inv =>
                inv.ApplicationProfileInstance != null
                && inv.ApplicationProfileInstance.ID == applicationProfileInstanceId);
        if (excludeInvitationId is Guid excludeId && excludeId != Guid.Empty)
            invitationQuery = invitationQuery.Where(inv => inv.ID != excludeId);

        var invitationIds = invitationQuery.Select(inv => inv.ID).ToHashSet();
        if (invitationIds.Count == 0)
            return new List<(string, string)>();

        return IssuedDocumentLifecycle.WhereInvitationItemNotCancelled(
            objectSpace.GetObjectsQuery<InvitationItem>()
                .Where(ii =>
                    ii.Person != null
                    && ii.Invitation != null
                    && invitationIds.Contains(ii.Invitation.ID)
                    && wanted.Contains(ii.Person.ID)))
            .Select(ii => new
            {
                PersonName = ii.Person!.FullName ?? string.Empty,
                InvitationNumber = ii.Invitation!.InvitationNumber ?? string.Empty,
            })
            .AsEnumerable()
            .Select(x => (
                PersonName: x.PersonName.Trim(),
                InvitationNumber: x.InvitationNumber.Trim()))
            .GroupBy(x => x.PersonName + "|" + x.InvitationNumber, StringComparer.Ordinal)
            .Select(g => g.First())
            .ToList();
    }

    private static string FormatAlreadyOnInvitationError(List<(string PersonName, string InvitationNumber)> dup)
    {
        var parts = dup.Select(d =>
            string.IsNullOrWhiteSpace(d.InvitationNumber)
                ? d.PersonName
                : $"{d.PersonName} (invitation {d.InvitationNumber})");
        return "Each person may have only one invitation on this application. Already invited: "
            + string.Join(", ", parts) + ".";
    }
    private static IssueIssuedHeaderCreateResult CreateInvitation(
        IObjectSpace objectSpace,
        ApplicationProfileInstance instance,
        IssueIssuedHeaderComposeDraft draft,
        List<IssueIssuedHeaderPersonLineDraft> selected)
    {
        var invitation = objectSpace.CreateObject<Invitation>();
        invitation.ApplicationProfileInstance = instance;
        invitation.InvitationNumber = draft.HeaderNumber.Trim();
        invitation.IssuedDate = draft.PrimaryDate.Date;
        if (draft.ExpirationDate.HasValue)
            invitation.ExpirationDate = draft.ExpirationDate.Value.Date;

        if (draft.VisaCategoryId is Guid categoryId && categoryId != Guid.Empty)
            invitation.VisaCategory = objectSpace.GetObjectByKey<VisaCategory>(categoryId);
        if (draft.VisaPeriodId is Guid periodId && periodId != Guid.Empty)
            invitation.VisaPeriod = objectSpace.GetObjectByKey<VisaPeriod>(periodId);

        invitation.BorderZoneLocation = string.IsNullOrWhiteSpace(draft.BorderZoneLocation)
            ? CasePersonRequestedLocation.ResolveBorderZoneForInvitationHeader(
                objectSpace,
                instance,
                BorderZoneSelectionHelper.ResolveForIssuedVisa(null, instance))
            : draft.BorderZoneLocation.Trim();
        BorderZoneSelectionHelper.ApplyDefaultIfEmpty(invitation);
        CaseSavedLocation.RememberStored(
            objectSpace,
            instance,
            ApplicationProfileSavedLocationField.BorderZone,
            invitation.BorderZoneLocation,
            CommaSeparatedSelectionHelper.NoneValue);

        invitation.IsVisaStartAndEndDateDefined = draft.IsVisaStartAndEndDateDefined;
        invitation.VisaStartDate = draft.IsVisaStartAndEndDateDefined ? draft.VisaStartDate?.Date : null;
        invitation.VisaEndDate = draft.IsVisaStartAndEndDateDefined ? draft.VisaEndDate?.Date : null;
        invitation.WorkPermitEndDate = draft.WorkPermitEndDate?.Date;

        if (invitation.InvitationItems == null) invitation.InvitationItems = new System.Collections.ObjectModel.ObservableCollection<InvitationItem>();
        var lines = new List<IssueIssuedHeaderCreatedLine>();
        foreach (var row in selected)
        {
            var person = objectSpace.GetObjectByKey<Person>(row.PersonId);
            if (person == null)
                continue;

            var item = objectSpace.CreateObject<InvitationItem>();
            item.Invitation = invitation;
            item.Person = person;
            item.Passport = row.PassportId is Guid pid
                ? objectSpace.GetObjectByKey<Passport>(pid)
                : ApplicationProfileInstancePersonValidItems.ResolvePassport(person);
            invitation.InvitationItems.Add(item);
            lines.Add(new IssueIssuedHeaderCreatedLine
            {
                LineId = item.ID,
                PersonId = person.ID,
                PersonName = row.PersonName,
                PassportNumber = row.PassportNumber,
                CanIssueVisa = true,
            });
        }

        objectSpace.CommitChanges();

        // Refresh line ids after commit
        lines = invitation.InvitationItems
            .Where(i => i != null)
            .Select(i => new IssueIssuedHeaderCreatedLine
            {
                LineId = i.ID,
                PersonId = i.Person?.ID ?? Guid.Empty,
                PersonName = i.Person?.FullName?.Trim() ?? string.Empty,
                PassportNumber = i.Passport?.PassportNumber?.Trim() ?? string.Empty,
                CanIssueVisa = !IssuedDocumentLifecycle.IsClosedOrUsed(i) && i.Passport != null,
            })
            .ToList();

        return new IssueIssuedHeaderCreateResult
        {
            Succeeded = true,
            HeaderId = invitation.ID,
            HeaderCaption = invitation.InvitationNumber,
            Lines = lines,
        };
    }

    /// <summary>
    /// Saves the invitation header only. People are added afterwards, one item dialog at a time.
    /// </summary>
    public static IssueIssuedHeaderCreateResult CreateInvitationHeader(
        IObjectSpace objectSpace,
        Guid applicationProfileInstanceId,
        string? headerNumber,
        DateTime issuedDate,
        DateTime? expirationDate,
        Guid? visaCategoryId,
        Guid? visaPeriodId,
        string? borderZoneLocation,
        bool visaWindowDefined = false,
        DateTime? visaStart = null,
        DateTime? visaEnd = null)
    {
        if (objectSpace == null)
        {
            return new IssueIssuedHeaderCreateResult
            {
                Succeeded = false,
                ErrorMessage = "Compose session is not available.",
            };
        }

        var instance = objectSpace.GetObjectByKey<ApplicationProfileInstance>(applicationProfileInstanceId);
        if (instance == null)
        {
            return new IssueIssuedHeaderCreateResult
            {
                Succeeded = false,
                ErrorMessage = "Application profile instance was not found.",
            };
        }

        if (!ApplicationProfileConfigurationResolver.CanIssueInvitation(instance))
        {
            return new IssueIssuedHeaderCreateResult
            {
                Succeeded = false,
                ErrorMessage = "ApplicationProfileInstance must be a type that can issue an invitation.",
            };
        }

        if (!ApplicationProcessNumberHelper.TryRequireForIssued(instance, out var processNumberError))
        {
            return new IssueIssuedHeaderCreateResult
            {
                Succeeded = false,
                ErrorMessage = processNumberError,
            };
        }

        var already = objectSpace.GetObjectsQuery<Invitation>()
            .Any(invitation => invitation.ApplicationProfileInstance != null
                && invitation.ApplicationProfileInstance.ID == instance.ID);
        if (already)
        {
            return new IssueIssuedHeaderCreateResult
            {
                Succeeded = false,
                ErrorMessage = "This case already has an invitation.",
            };
        }

        var headerError = ValidateInvitationHeader(
            headerNumber,
            issuedDate,
            expirationDate,
            visaCategoryId,
            visaPeriodId,
            visaWindowDefined,
            visaStart,
            visaEnd);
        if (headerError != null)
        {
            return new IssueIssuedHeaderCreateResult
            {
                Succeeded = false,
                ErrorMessage = headerError,
            };
        }

        var draft = new IssueIssuedHeaderComposeDraft
        {
            Kind = IssueIssuedHeaderKind.Invitation,
            ApplicationProfileInstanceId = instance.ID,
            HeaderNumber = headerNumber!.Trim(),
            PrimaryDate = issuedDate == default ? DateTime.Today : issuedDate.Date,
            ExpirationDate = expirationDate?.Date,
            VisaCategoryId = visaCategoryId,
            VisaPeriodId = visaPeriodId,
            BorderZoneLocation = string.IsNullOrWhiteSpace(borderZoneLocation) || BorderZoneSelectionHelper.IsNoneValue(borderZoneLocation)
                ? BorderZoneSelectionHelper.NoneValue
                : borderZoneLocation.Trim(),
            IsVisaStartAndEndDateDefined = visaWindowDefined,
            VisaStartDate = visaWindowDefined ? visaStart?.Date : null,
            VisaEndDate = visaWindowDefined ? visaEnd?.Date : null,
        };

        try
        {
            return CreateInvitation(objectSpace, instance, draft, new List<IssueIssuedHeaderPersonLineDraft>());
        }
        catch (Exception ex)
        {
            return new IssueIssuedHeaderCreateResult
            {
                Succeeded = false,
                ErrorMessage = ex.Message,
            };
        }
    }

    /// <summary>
    /// Saves invitation header fields without adding or removing people.
    /// </summary>
    public static IssueIssuedHeaderCreateResult UpdateInvitationHeader(
        IObjectSpace objectSpace,
        Guid headerId,
        IssueIssuedHeaderComposeDraft draft)
    {
        if (objectSpace == null || draft == null || headerId == Guid.Empty)
        {
            return new IssueIssuedHeaderCreateResult
            {
                Succeeded = false,
                ErrorMessage = "Edit session is not available.",
            };
        }

        var headerError = ValidateInvitationHeader(
            draft.HeaderNumber,
            draft.PrimaryDate,
            draft.ExpirationDate,
            draft.VisaCategoryId,
            draft.VisaPeriodId,
            draft.IsVisaStartAndEndDateDefined,
            draft.VisaStartDate,
            draft.VisaEndDate);
        if (headerError != null)
        {
            return new IssueIssuedHeaderCreateResult
            {
                Succeeded = false,
                ErrorMessage = headerError,
            };
        }

        try
        {
            return UpdateInvitation(objectSpace, draft, headerId, new List<IssueIssuedHeaderPersonLineDraft>(), syncPeople: false);
        }
        catch (Exception ex)
        {
            return new IssueIssuedHeaderCreateResult
            {
                Succeeded = false,
                ErrorMessage = ex.Message,
            };
        }
    }

    public static IssueIssuedHeaderCreateResult AddInvitationPerson(
        IObjectSpace objectSpace,
        Guid headerId,
        Guid personId)
    {
        if (objectSpace == null || headerId == Guid.Empty || personId == Guid.Empty)
        {
            return new IssueIssuedHeaderCreateResult
            {
                Succeeded = false,
                ErrorMessage = "Edit session is not available.",
            };
        }

        var invitation = objectSpace.GetObjectByKey<Invitation>(headerId);
        if (invitation == null)
        {
            return new IssueIssuedHeaderCreateResult
            {
                Succeeded = false,
                ErrorMessage = "Invitation was not found.",
            };
        }

        if (invitation.InvitationItems == null)
            invitation.InvitationItems = new System.Collections.ObjectModel.ObservableCollection<InvitationItem>();

        if (invitation.InvitationItems.Any(i => i.Person != null && i.Person.ID == personId))
        {
            return new IssueIssuedHeaderCreateResult
            {
                Succeeded = true,
                HeaderId = invitation.ID,
                HeaderCaption = invitation.InvitationNumber,
            };
        }

        var appId = invitation.ApplicationProfileInstance?.ID ?? Guid.Empty;
        var dup = FindPeopleAlreadyOnInvitation(objectSpace, appId, new[] { personId }, invitation.ID);
        if (dup.Count > 0)
        {
            return new IssueIssuedHeaderCreateResult
            {
                Succeeded = false,
                ErrorMessage = FormatAlreadyOnInvitationError(dup),
            };
        }

        var person = objectSpace.GetObjectByKey<Person>(personId);
        if (person == null)
        {
            return new IssueIssuedHeaderCreateResult
            {
                Succeeded = false,
                ErrorMessage = "Select at least one person for the letter.",
            };
        }

        var excluded = IssueIssuedSeretmezlikGate.RejectIfSelectingExcluded(
            objectSpace,
            invitation.ApplicationProfileInstance,
            new[] { (personId, (Guid?)null, person.FullName ?? string.Empty) });
        if (excluded != null)
        {
            return new IssueIssuedHeaderCreateResult
            {
                Succeeded = false,
                ErrorMessage = excluded,
            };
        }

        var passport = ApplicationProfileInstancePersonValidItems.ResolvePassport(person);
        if (passport == null)
        {
            return new IssueIssuedHeaderCreateResult
            {
                Succeeded = false,
                ErrorMessage = "Cannot create — 1 selected person(s) have no passport.",
            };
        }

        var item = objectSpace.CreateObject<InvitationItem>();
        item.Invitation = invitation;
        item.Person = person;
        item.Passport = passport;
        invitation.InvitationItems.Add(item);
        try
        {
            objectSpace.CommitChanges();
        }
        catch (Exception ex)
        {
            return new IssueIssuedHeaderCreateResult
            {
                Succeeded = false,
                ErrorMessage = ex.Message,
            };
        }

        return new IssueIssuedHeaderCreateResult
        {
            Succeeded = true,
            HeaderId = invitation.ID,
            HeaderCaption = invitation.InvitationNumber,
        };
    }

    public static IssueIssuedHeaderCreateResult RemoveInvitationPerson(
        IObjectSpace objectSpace,
        Guid headerId,
        Guid personId)
    {
        if (objectSpace == null || headerId == Guid.Empty || personId == Guid.Empty)
        {
            return new IssueIssuedHeaderCreateResult
            {
                Succeeded = false,
                ErrorMessage = "Edit session is not available.",
            };
        }

        var invitation = objectSpace.GetObjectByKey<Invitation>(headerId);
        if (invitation == null)
        {
            return new IssueIssuedHeaderCreateResult
            {
                Succeeded = false,
                ErrorMessage = "Invitation was not found.",
            };
        }

        var item = invitation.InvitationItems?
            .FirstOrDefault(i => i.Person != null && i.Person.ID == personId);
        if (item == null)
        {
            return new IssueIssuedHeaderCreateResult
            {
                Succeeded = false,
                ErrorMessage = "Invitation item was not found.",
            };
        }

        if (IssuedDocumentLifecycle.IsClosedOrUsed(item) || item.IssuedVisa != null)
        {
            return new IssueIssuedHeaderCreateResult
            {
                Succeeded = false,
                ErrorMessage = "This invitation item cannot be removed.",
            };
        }

        invitation.InvitationItems!.Remove(item);
        objectSpace.Delete(item);
        try
        {
            objectSpace.CommitChanges();
        }
        catch (Exception ex)
        {
            return new IssueIssuedHeaderCreateResult
            {
                Succeeded = false,
                ErrorMessage = ex.Message,
            };
        }

        return new IssueIssuedHeaderCreateResult
        {
            Succeeded = true,
            HeaderId = invitation.ID,
            HeaderCaption = invitation.InvitationNumber,
        };
    }

    /// <summary>
    /// Saves the rejection header only. People are added afterwards, one item dialog at a time.
    /// </summary>
    public static IssueIssuedHeaderCreateResult CreateRejectionHeader(
        IObjectSpace objectSpace,
        Guid applicationProfileInstanceId,
        string? headerNumber,
        DateTime date,
        string? reason)
    {
        if (objectSpace == null)
        {
            return new IssueIssuedHeaderCreateResult
            {
                Succeeded = false,
                ErrorMessage = "Compose session is not available.",
            };
        }

        var instance = objectSpace.GetObjectByKey<ApplicationProfileInstance>(applicationProfileInstanceId);
        if (instance == null)
        {
            return new IssueIssuedHeaderCreateResult
            {
                Succeeded = false,
                ErrorMessage = "Application profile instance was not found.",
            };
        }

        if (!ApplicationProfileConfigurationResolver.CanIssueRejection(instance))
        {
            return new IssueIssuedHeaderCreateResult
            {
                Succeeded = false,
                ErrorMessage = "ApplicationProfileInstance must be a type that can produce a rejection.",
            };
        }

        if (string.IsNullOrWhiteSpace(headerNumber))
        {
            return new IssueIssuedHeaderCreateResult
            {
                Succeeded = false,
                ErrorMessage = "Rejected document number is required.",
            };
        }

        var already = objectSpace.GetObjectsQuery<Rejection>()
            .Any(rejection => rejection.ApplicationProfileInstance != null
                && rejection.ApplicationProfileInstance.ID == instance.ID);
        if (already)
        {
            return new IssueIssuedHeaderCreateResult
            {
                Succeeded = false,
                ErrorMessage = "This case already has a rejection.",
            };
        }

        var draft = new IssueIssuedHeaderComposeDraft
        {
            Kind = IssueIssuedHeaderKind.Rejection,
            ApplicationProfileInstanceId = instance.ID,
            HeaderNumber = headerNumber.Trim(),
            PrimaryDate = date == default ? DateTime.Today : date.Date,
            Reason = reason?.Trim() ?? string.Empty,
        };

        try
        {
            return CreateRejection(objectSpace, instance, draft, new List<IssueIssuedHeaderPersonLineDraft>());
        }
        catch (Exception ex)
        {
            return new IssueIssuedHeaderCreateResult
            {
                Succeeded = false,
                ErrorMessage = ex.Message,
            };
        }
    }

    /// <summary>
    /// Saves rejection header fields without adding or removing people.
    /// </summary>
    public static IssueIssuedHeaderCreateResult UpdateRejectionHeader(
        IObjectSpace objectSpace,
        Guid headerId,
        string? headerNumber,
        DateTime date,
        string? reason)
    {
        if (objectSpace == null || headerId == Guid.Empty)
        {
            return new IssueIssuedHeaderCreateResult
            {
                Succeeded = false,
                ErrorMessage = "Edit session is not available.",
            };
        }

        if (string.IsNullOrWhiteSpace(headerNumber))
        {
            return new IssueIssuedHeaderCreateResult
            {
                Succeeded = false,
                ErrorMessage = "Rejected document number is required.",
            };
        }

        var draft = new IssueIssuedHeaderComposeDraft
        {
            Kind = IssueIssuedHeaderKind.Rejection,
            HeaderNumber = headerNumber.Trim(),
            PrimaryDate = date == default ? DateTime.Today : date.Date,
            Reason = reason?.Trim() ?? string.Empty,
        };

        try
        {
            return UpdateRejection(objectSpace, draft, headerId, new List<IssueIssuedHeaderPersonLineDraft>());
        }
        catch (Exception ex)
        {
            return new IssueIssuedHeaderCreateResult
            {
                Succeeded = false,
                ErrorMessage = ex.Message,
            };
        }
    }

    public static IssueIssuedHeaderCreateResult AddRejectionPerson(
        IObjectSpace objectSpace,
        Guid headerId,
        Guid personId)
    {
        if (objectSpace == null || headerId == Guid.Empty || personId == Guid.Empty)
        {
            return new IssueIssuedHeaderCreateResult
            {
                Succeeded = false,
                ErrorMessage = "Edit session is not available.",
            };
        }

        var rejection = objectSpace.GetObjectByKey<Rejection>(headerId);
        if (rejection == null)
        {
            return new IssueIssuedHeaderCreateResult
            {
                Succeeded = false,
                ErrorMessage = "Rejection was not found.",
            };
        }

        if (rejection.RejectionItems == null)
            rejection.RejectionItems = new System.Collections.ObjectModel.ObservableCollection<RejectionItem>();

        if (rejection.RejectionItems.Any(i => i.Person != null && i.Person.ID == personId))
        {
            return new IssueIssuedHeaderCreateResult
            {
                Succeeded = true,
                HeaderId = rejection.ID,
                HeaderCaption = rejection.RejectedDocNumber,
            };
        }

        var person = objectSpace.GetObjectByKey<Person>(personId);
        if (person == null)
        {
            return new IssueIssuedHeaderCreateResult
            {
                Succeeded = false,
                ErrorMessage = "Select at least one person for the letter.",
            };
        }

        var excluded = IssueIssuedSeretmezlikGate.RejectIfSelectingExcluded(
            objectSpace,
            rejection.ApplicationProfileInstance,
            new[] { (personId, (Guid?)null, person.FullName ?? string.Empty) });
        if (excluded != null)
        {
            return new IssueIssuedHeaderCreateResult
            {
                Succeeded = false,
                ErrorMessage = excluded,
            };
        }

        var passport = ApplicationProfileInstancePersonValidItems.ResolvePassport(person);
        if (passport == null)
        {
            return new IssueIssuedHeaderCreateResult
            {
                Succeeded = false,
                ErrorMessage = "Cannot create — 1 selected person(s) have no passport.",
            };
        }

        var item = objectSpace.CreateObject<RejectionItem>();
        item.Rejection = rejection;
        item.Person = person;
        item.Passport = passport;
        rejection.RejectionItems.Add(item);
        try
        {
            objectSpace.CommitChanges();
        }
        catch (Exception ex)
        {
            return new IssueIssuedHeaderCreateResult
            {
                Succeeded = false,
                ErrorMessage = ex.Message,
            };
        }

        return new IssueIssuedHeaderCreateResult
        {
            Succeeded = true,
            HeaderId = rejection.ID,
            HeaderCaption = rejection.RejectedDocNumber,
        };
    }

    public static IssueIssuedHeaderCreateResult RemoveRejectionPerson(
        IObjectSpace objectSpace,
        Guid headerId,
        Guid personId)
    {
        if (objectSpace == null || headerId == Guid.Empty || personId == Guid.Empty)
        {
            return new IssueIssuedHeaderCreateResult
            {
                Succeeded = false,
                ErrorMessage = "Edit session is not available.",
            };
        }

        var rejection = objectSpace.GetObjectByKey<Rejection>(headerId);
        if (rejection == null)
        {
            return new IssueIssuedHeaderCreateResult
            {
                Succeeded = false,
                ErrorMessage = "Rejection was not found.",
            };
        }

        var item = rejection.RejectionItems?
            .FirstOrDefault(i => i.Person != null && i.Person.ID == personId);
        if (item == null)
        {
            return new IssueIssuedHeaderCreateResult
            {
                Succeeded = false,
                ErrorMessage = "Rejection item was not found.",
            };
        }

        rejection.RejectionItems!.Remove(item);
        objectSpace.Delete(item);
        try
        {
            objectSpace.CommitChanges();
        }
        catch (Exception ex)
        {
            return new IssueIssuedHeaderCreateResult
            {
                Succeeded = false,
                ErrorMessage = ex.Message,
            };
        }

        return new IssueIssuedHeaderCreateResult
        {
            Succeeded = true,
            HeaderId = rejection.ID,
            HeaderCaption = rejection.RejectedDocNumber,
        };
    }

    private static string? ValidateInvitationHeader(
        string? headerNumber,
        DateTime issuedDate,
        DateTime? expirationDate,
        Guid? visaCategoryId,
        Guid? visaPeriodId,
        bool visaWindowDefined,
        DateTime? visaStart,
        DateTime? visaEnd)
    {
        if (string.IsNullOrWhiteSpace(headerNumber))
            return "Invitation number is required.";
        if (!expirationDate.HasValue)
            return "Expiration date is required.";
        var issued = issuedDate == default ? DateTime.Today : issuedDate.Date;
        if (expirationDate.Value.Date <= issued)
            return "Expiration Date must be later than Issued Date.";
        if (visaCategoryId is not Guid categoryId || categoryId == Guid.Empty)
            return "Visa category is required.";
        if (visaPeriodId is not Guid periodId || periodId == Guid.Empty)
            return "Visa period is required.";
        if (visaWindowDefined && (!visaStart.HasValue || !visaEnd.HasValue || visaEnd.Value.Date <= visaStart.Value.Date))
            return "Visa End Date must be later than Visa Start Date when the visa window is defined.";
        return null;
    }

    /// <summary>
    /// Saves the work-permit header only. People are added afterwards, one item dialog at a time.
    /// </summary>
    public static IssueIssuedHeaderCreateResult CreateWorkPermitHeader(
        IObjectSpace objectSpace,
        Guid applicationProfileInstanceId,
        string? headerNumber,
        DateTime issuedDate)
    {
        if (objectSpace == null)
        {
            return new IssueIssuedHeaderCreateResult
            {
                Succeeded = false,
                ErrorMessage = "Compose session is not available.",
            };
        }

        if (string.IsNullOrWhiteSpace(headerNumber))
        {
            return new IssueIssuedHeaderCreateResult
            {
                Succeeded = false,
                ErrorMessage = "Work permit number is required.",
            };
        }

        var instance = objectSpace.GetObjectByKey<ApplicationProfileInstance>(applicationProfileInstanceId);
        if (instance == null)
        {
            return new IssueIssuedHeaderCreateResult
            {
                Succeeded = false,
                ErrorMessage = "Application profile instance was not found.",
            };
        }

        if (!ApplicationTypeCapabilities.CanIssueWorkPermit(instance))
        {
            return new IssueIssuedHeaderCreateResult
            {
                Succeeded = false,
                ErrorMessage = "ApplicationProfileInstance must be a type that can issue a work permit.",
            };
        }

        if (!ApplicationProcessNumberHelper.TryRequireForIssued(instance, out var processNumberError))
        {
            return new IssueIssuedHeaderCreateResult
            {
                Succeeded = false,
                ErrorMessage = processNumberError,
            };
        }

        var already = objectSpace.GetObjectsQuery<WorkPermit>()
            .Any(w => w.ApplicationProfileInstance != null
                && w.ApplicationProfileInstance.ID == instance.ID);
        if (already)
        {
            return new IssueIssuedHeaderCreateResult
            {
                Succeeded = false,
                ErrorMessage = "This case already has a work permit.",
            };
        }

        var draft = new IssueIssuedHeaderComposeDraft
        {
            Kind = IssueIssuedHeaderKind.WorkPermit,
            ApplicationProfileInstanceId = instance.ID,
            HeaderNumber = headerNumber.Trim(),
            PrimaryDate = issuedDate == default ? DateTime.Today : issuedDate.Date,
        };

        try
        {
            using (WorkPermitIssuedRosterItemsHelper.SuppressRosterFill())
                return CreateWorkPermit(objectSpace, instance, draft, new List<IssueIssuedHeaderPersonLineDraft>());
        }
        catch (Exception ex)
        {
            return new IssueIssuedHeaderCreateResult
            {
                Succeeded = false,
                ErrorMessage = ex.Message,
            };
        }
    }

    private static IssueIssuedHeaderCreateResult CreateWorkPermit(
        IObjectSpace objectSpace,
        ApplicationProfileInstance instance,
        IssueIssuedHeaderComposeDraft draft,
        List<IssueIssuedHeaderPersonLineDraft> selected)
    {
        var workPermit = objectSpace.CreateObject<WorkPermit>();
        workPermit.ApplicationProfileInstance = instance;
        workPermit.WorkPermitNumber = draft.HeaderNumber.Trim();
        workPermit.IssuedDate = draft.PrimaryDate.Date;

        var defaultLocations = instance.MovementPermitLocation?.Trim() ?? string.Empty;
        if (workPermit.WorkPermitItems == null) workPermit.WorkPermitItems = new System.Collections.ObjectModel.ObservableCollection<WorkPermitItem>();
        RememberWorkPermitLocationsOnce(objectSpace, instance, selected, defaultLocations);
        foreach (var row in selected)
        {
            var person = objectSpace.GetObjectByKey<Person>(row.PersonId);
            if (person == null || !person.IsEmployee)
                continue;

            var item = objectSpace.CreateObject<WorkPermitItem>();
            item.WorkPermit = workPermit;
            item.Person = person;
            ApplyWorkPermitItemFields(objectSpace, instance, item, row, defaultLocations, rememberLocations: false);
            workPermit.WorkPermitItems.Add(item);
        }

        objectSpace.CommitChanges();

        return new IssueIssuedHeaderCreateResult
        {
            Succeeded = true,
            HeaderId = workPermit.ID,
            HeaderCaption = workPermit.WorkPermitNumber,
            Lines = workPermit.WorkPermitItems.Select(ToWorkPermitCreatedLine).ToList(),
        };
    }

    private static IssueIssuedHeaderCreateResult CreateRejection(
        IObjectSpace objectSpace,
        ApplicationProfileInstance instance,
        IssueIssuedHeaderComposeDraft draft,
        List<IssueIssuedHeaderPersonLineDraft> selected)
    {
        var rejection = objectSpace.CreateObject<Rejection>();
        rejection.ApplicationProfileInstance = instance;
        rejection.RejectedDocNumber = draft.HeaderNumber.Trim();
        rejection.Date = draft.PrimaryDate.Date;
        rejection.Reason = draft.Reason?.Trim() ?? string.Empty;
        if (rejection.RejectionItems == null) rejection.RejectionItems = new System.Collections.ObjectModel.ObservableCollection<RejectionItem>();

        foreach (var row in selected)
        {
            var person = objectSpace.GetObjectByKey<Person>(row.PersonId);
            if (person == null)
                continue;

            var item = objectSpace.CreateObject<RejectionItem>();
            item.Rejection = rejection;
            item.Person = person;
            item.Passport = row.PassportId is Guid pid
                ? objectSpace.GetObjectByKey<Passport>(pid)
                : ApplicationProfileInstancePersonValidItems.ResolvePassport(person);
            rejection.RejectionItems.Add(item);
        }

        objectSpace.CommitChanges();

        return new IssueIssuedHeaderCreateResult
        {
            Succeeded = true,
            HeaderId = rejection.ID,
            HeaderCaption = rejection.RejectedDocNumber,
            Lines = rejection.RejectionItems.Select(i => new IssueIssuedHeaderCreatedLine
            {
                LineId = i.ID,
                PersonId = i.Person?.ID ?? Guid.Empty,
                PersonName = i.Person?.FullName?.Trim() ?? string.Empty,
                PassportNumber = i.Passport?.PassportNumber?.Trim() ?? string.Empty,
            }).ToList(),
        };
    }

    private static IssueIssuedHeaderCreateResult CreateBorderZone(
        IObjectSpace objectSpace,
        ApplicationProfileInstance instance,
        IssueIssuedHeaderComposeDraft draft,
        List<IssueIssuedHeaderPersonLineDraft> selected)
    {
        if (draft.SourceVisaId is not Guid sourceVisaId || sourceVisaId == Guid.Empty)
        {
            return new IssueIssuedHeaderCreateResult
            {
                Succeeded = false,
                ErrorMessage = "Source visa is required — open Border zone for a linked visa.",
            };
        }

        if (draft.ExpirationDate is not DateTime endDate || endDate == default)
        {
            return new IssueIssuedHeaderCreateResult
            {
                Succeeded = false,
                ErrorMessage = "End date is required.",
            };
        }

        var sourceVisa = objectSpace.GetObjectByKey<Visa>(sourceVisaId);
        if (sourceVisa == null)
        {
            return new IssueIssuedHeaderCreateResult
            {
                Succeeded = false,
                ErrorMessage = "Source visa was not found.",
            };
        }

        var borderZone = objectSpace.CreateObject<BorderZone>();
        borderZone.ApplicationProfileInstance = instance;
        borderZone.BorderZoneNumber = draft.HeaderNumber.Trim();
        borderZone.StartDate = draft.PrimaryDate.Date;
        borderZone.ExpirationDate = endDate.Date;
        borderZone.SourceVisa = sourceVisa;
        if (borderZone.BorderZoneItems == null) borderZone.BorderZoneItems = new System.Collections.ObjectModel.ObservableCollection<BorderZoneItem>();

        foreach (var row in selected)
        {
            var person = objectSpace.GetObjectByKey<Person>(row.PersonId);
            if (person == null)
                continue;

            var item = objectSpace.CreateObject<BorderZoneItem>();
            item.BorderZone = borderZone;
            item.Person = person;
            item.Passport = row.PassportId is Guid pid
                ? objectSpace.GetObjectByKey<Passport>(pid)
                : ApplicationProfileInstancePersonValidItems.ResolvePassport(person);
            item.BorderZoneLocation = ResolveBorderZoneItemLocations(objectSpace, instance, row);
            CaseSavedLocation.RememberStored(
                objectSpace,
                instance,
                ApplicationProfileSavedLocationField.BorderZone,
                item.BorderZoneLocation,
                CommaSeparatedSelectionHelper.NoneValue);
            borderZone.BorderZoneItems.Add(item);
        }

        objectSpace.CommitChanges();

        return new IssueIssuedHeaderCreateResult
        {
            Succeeded = true,
            HeaderId = borderZone.ID,
            HeaderCaption = borderZone.BorderZoneNumber,
            Lines = borderZone.BorderZoneItems.Select(i => new IssueIssuedHeaderCreatedLine
            {
                LineId = i.ID,
                PersonId = i.Person?.ID ?? Guid.Empty,
                PersonName = i.Person?.FullName?.Trim() ?? string.Empty,
                PassportNumber = i.Passport?.PassportNumber?.Trim() ?? string.Empty,
                LocationsCaption = i.BorderZoneLocation?.Trim() ?? string.Empty,
            }).ToList(),
        };
    }
    public static IssueIssuedHeaderComposeDraft? LoadExistingDraft(
        IObjectSpace objectSpace,
        Guid applicationId,
        IssueIssuedHeaderKind kind,
        Guid headerId)
    {
        var draft = LoadDraft(objectSpace, applicationId, kind, excludeInvitationIdFromOccupancy: headerId);
        if (draft == null || headerId == Guid.Empty)
            return null;

        draft.ExistingHeaderId = headerId;

        switch (kind)
        {
            case IssueIssuedHeaderKind.Invitation:
            {
                var invitation = objectSpace.GetObjectByKey<Invitation>(headerId);
                if (invitation == null)
                    return null;

                draft.Title = string.IsNullOrWhiteSpace(invitation.InvitationNumber)
                    ? "Edit invitation"
                    : $"Edit invitation {invitation.InvitationNumber.Trim()}";
                draft.HeaderNumber = invitation.InvitationNumber?.Trim() ?? string.Empty;
                draft.PrimaryDate = invitation.IssuedDate == default ? DateTime.Today : invitation.IssuedDate.Date;
                draft.ExpirationDate = invitation.ExpirationDate?.Date;
                draft.VisaCategoryId = invitation.VisaCategory?.ID;
                draft.VisaPeriodId = invitation.VisaPeriod?.ID;
                draft.BorderZoneLocation = string.IsNullOrWhiteSpace(invitation.BorderZoneLocation)
                    ? BorderZoneSelectionHelper.NoneValue
                    : invitation.BorderZoneLocation.Trim();
                draft.IsVisaStartAndEndDateDefined = invitation.IsVisaStartAndEndDateDefined;
                draft.VisaStartDate = invitation.VisaStartDate?.Date;
                draft.VisaEndDate = invitation.VisaEndDate?.Date;
                draft.WorkPermitEndDate = invitation.WorkPermitEndDate?.Date;

                // Force collection load (avoid empty/stale InvitationItems after switching headers).
                var items = (invitation.InvitationItems ?? Array.Empty<InvitationItem>())
                    .Where(i => i != null)
                    .ToList();
                if (items.Count == 0)
                {
                    objectSpace.ReloadObject(invitation);
                    items = (invitation.InvitationItems ?? Array.Empty<InvitationItem>())
                        .Where(i => i != null)
                        .ToList();
                }

                // Replace people lines so Blazor cannot reuse prior include/status state by reference.
                var rebuilt = new List<IssueIssuedHeaderPersonLineDraft>(draft.People.Count);
                foreach (var person in draft.People)
                {
                    var item = items.FirstOrDefault(i => i.Person != null && i.Person.ID == person.PersonId);
                    var line = new IssueIssuedHeaderPersonLineDraft
                    {
                        PersonId = person.PersonId,
                        PersonName = person.PersonName,
                        PassportId = person.PassportId,
                        PassportNumber = person.PassportNumber,
                        PassportExpiration = person.PassportExpiration,
                        IsReady = person.IsReady,
                        IsEmployee = person.IsEmployee,
                        Include = false,
                        IncludeLocked = person.IncludeLocked,
                        StatusCaption = person.StatusCaption,
                    };

                    if (item != null)
                    {
                        line.Include = true;
                        line.ExistingLineId = item.ID;
                        line.CanIssueVisa = !IssuedDocumentLifecycle.IsClosedOrUsed(item) && item.Passport != null;
                        line.IncludeLocked = IssuedDocumentLifecycle.IsUsed(item) || item.IssuedVisa != null;
                        if (item.Passport != null)
                        {
                            line.PassportId = item.Passport.ID;
                            line.PassportNumber = item.Passport.PassportNumber?.Trim() ?? line.PassportNumber;
                            line.IsReady = true;
                        }
                        line.StatusCaption = line.CanIssueVisa ? "On this invitation" : "On this invitation (visa issued/closed)";
                    }
                    else
                    {
                        line.ExistingLineId = null;
                        line.CanIssueVisa = false;
                        line.Include = false;
                    }

                    rebuilt.Add(line);
                }

                draft.People.Clear();
                foreach (var line in rebuilt)
                    draft.People.Add(line);

                BindDocuments(objectSpace, draft, kind, headerId);
                return draft;
            }
            case IssueIssuedHeaderKind.WorkPermit:
            {
                var workPermit = objectSpace.GetObjectByKey<WorkPermit>(headerId);
                if (workPermit == null)
                    return null;

                draft.Title = "Edit work permit";
                draft.HeaderNumber = workPermit.WorkPermitNumber?.Trim() ?? string.Empty;
                draft.PrimaryDate = workPermit.IssuedDate == default ? DateTime.Today : workPermit.IssuedDate.Date;

                // Query items by person id. The WorkPermitItems navigation can miss Person and then a real line has no Open.
                var itemIdsByPerson = objectSpace.GetObjectsQuery<WorkPermitItem>()
                    .Where(i => i.WorkPermit != null && i.WorkPermit.ID == headerId && i.Person != null)
                    .Select(i => new { i.ID, PersonId = i.Person.ID })
                    .ToList()
                    .GroupBy(i => i.PersonId)
                    .ToDictionary(g => g.Key, g => g.First().ID);
                foreach (var person in draft.People)
                {
                    if (!itemIdsByPerson.TryGetValue(person.PersonId, out var itemId))
                    {
                        person.Include = false;
                        person.ExistingLineId = null;
                        continue;
                    }

                    var item = objectSpace.GetObjectByKey<WorkPermitItem>(itemId);
                    if (item == null)
                    {
                        person.Include = false;
                        person.ExistingLineId = null;
                        continue;
                    }

                    person.Include = true;
                    person.ExistingLineId = item.ID;
                    person.IncludeLocked = true;
                    person.StatusCaption = "On this work permit";
                    BindWorkPermitItemToCard(item, person);
                    var instance = objectSpace.GetObjectByKey<ApplicationProfileInstance>(applicationId);
                    ApplyInstanceProcessNumberToWorkPermitCard(person, instance);
                }

                BindDocuments(objectSpace, draft, kind, headerId);
                return draft;
            }
            case IssueIssuedHeaderKind.Rejection:
            {
                var rejection = objectSpace.GetObjectByKey<Rejection>(headerId);
                if (rejection == null)
                    return null;

                draft.Title = "Edit rejection";
                draft.HeaderNumber = rejection.RejectedDocNumber?.Trim() ?? string.Empty;
                draft.PrimaryDate = rejection.Date == default ? DateTime.Today : rejection.Date.Date;
                draft.Reason = rejection.Reason ?? string.Empty;

                var items = rejection.RejectionItems?.Where(i => i != null).ToList()
                    ?? new List<RejectionItem>();
                foreach (var person in draft.People)
                {
                    var item = items.FirstOrDefault(i => i.Person != null && i.Person.ID == person.PersonId);
                    person.Include = item != null;
                    if (item != null)
                    {
                        person.ExistingLineId = item.ID;
                        person.IncludeLocked = false;
                        person.StatusCaption = "On this rejection";
                        if (item.Passport != null)
                        {
                            person.PassportId = item.Passport.ID;
                            person.PassportNumber = item.Passport.PassportNumber?.Trim() ?? person.PassportNumber;
                            person.IsReady = true;
                        }
                    }
                }

                BindDocuments(objectSpace, draft, kind, headerId);
                return draft;
            }
            case IssueIssuedHeaderKind.BorderZone:
            {
                var borderZone = objectSpace.GetObjectByKey<BorderZone>(headerId);
                if (borderZone == null)
                    return null;

                draft.Title = "Edit border zone";
                draft.HeaderNumber = borderZone.BorderZoneNumber?.Trim() ?? string.Empty;
                draft.PrimaryDate = borderZone.StartDate == default ? DateTime.Today : borderZone.StartDate.Date;
                draft.ExpirationDate = borderZone.ExpirationDate?.Date;
                if (borderZone.SourceVisa != null)
                {
                    draft.SourceVisaId = borderZone.SourceVisa.ID;
                    draft.SourceVisaCaption = FormatSourceVisaCaption(borderZone.SourceVisa);
                    draft.SourceVisaEndDate = borderZone.SourceVisa.ExpirationDate?.Date;
                    var bzInstance = objectSpace.GetObjectByKey<ApplicationProfileInstance>(draft.ApplicationProfileInstanceId)
                        ?? borderZone.ApplicationProfileInstance;
                    if (bzInstance != null)
                        ApplyBorderZoneVisaCaptionsToPeople(objectSpace, bzInstance, draft);
                }

                var items = borderZone.BorderZoneItems?.Where(i => i != null).ToList()
                    ?? new List<BorderZoneItem>();
                foreach (var person in draft.People)
                {
                    var item = items.FirstOrDefault(i => i.Person != null && i.Person.ID == person.PersonId);
                    person.Include = item != null;
                    if (item != null)
                    {
                        person.ExistingLineId = item.ID;
                        person.IncludeLocked = true;
                        person.StatusCaption = "On this border zone";
                        person.WorkPermittedLocations = MeaningfulBorderZoneLocations(item.BorderZoneLocation)
                            ?? person.WorkPermittedLocations;
                        if (item.Passport != null)
                        {
                            person.PassportId = item.Passport.ID;
                            person.PassportNumber = item.Passport.PassportNumber?.Trim() ?? person.PassportNumber;
                            person.IsReady = true;
                        }
                    }
                }

                BindDocuments(objectSpace, draft, kind, headerId);
                return draft;
            }
            case IssueIssuedHeaderKind.WorkPermitLocationGrant:
                return BindExistingWorkPermitLocationGrant(objectSpace, draft, headerId);
            default:
                return null;
        }
    }

    public static IssueIssuedHeaderCreateResult Update(IObjectSpace objectSpace, IssueIssuedHeaderComposeDraft draft)
    {
        if (objectSpace == null || draft?.ExistingHeaderId is not Guid headerId || headerId == Guid.Empty)
        {
            return new IssueIssuedHeaderCreateResult
            {
                Succeeded = false,
                ErrorMessage = "Edit session is not available.",
            };
        }

        var syncPeople = draft.SyncPeopleOnSave;
        var selected = draft.Kind == IssueIssuedHeaderKind.Invitation
            ? SanitizeInvitationPersonSelection(draft)
            : draft.Kind == IssueIssuedHeaderKind.WorkPermit || draft.Kind == IssueIssuedHeaderKind.WorkPermitLocationGrant
                ? draft.People.Where(p => p.Include && p.IsEmployee).ToList()
                : draft.People.Where(p => p.Include).ToList();

        if (syncPeople || draft.Kind != IssueIssuedHeaderKind.Invitation)
        {
            if (selected.Count == 0)
            {
                return new IssueIssuedHeaderCreateResult
                {
                    Succeeded = false,
                    ErrorMessage = "Select at least one person for the letter.",
                };
            }

            var notReady = selected.Where(p => !p.IsReady).ToList();
            if (notReady.Count > 0)
            {
                return new IssueIssuedHeaderCreateResult
                {
                    Succeeded = false,
                    ErrorMessage = $"Cannot save — {notReady.Count} selected person(s) have no passport.",
                };
            }

            if (draft.Kind == IssueIssuedHeaderKind.WorkPermit)
            {
                var wpError = ValidateWorkPermitCards(selected);
                if (wpError != null)
                {
                    return new IssueIssuedHeaderCreateResult
                    {
                        Succeeded = false,
                        ErrorMessage = wpError,
                    };
                }
            }

            if (draft.Kind == IssueIssuedHeaderKind.WorkPermitLocationGrant)
            {
                var grantError = ValidateWorkPermitLocationGrantCards(selected);
                if (grantError != null)
                {
                    return new IssueIssuedHeaderCreateResult
                    {
                        Succeeded = false,
                        ErrorMessage = grantError,
                    };
                }
            }

            if (draft.Kind == IssueIssuedHeaderKind.BorderZone)
            {
                var borderZoneError = ValidateBorderZoneCards(selected);
                if (borderZoneError != null)
                {
                    return new IssueIssuedHeaderCreateResult
                    {
                        Succeeded = false,
                        ErrorMessage = borderZoneError,
                    };
                }
            }
        }

        if (string.IsNullOrWhiteSpace(draft.HeaderNumber))
        {
            return new IssueIssuedHeaderCreateResult
            {
                Succeeded = false,
                ErrorMessage = "Number is required.",
            };
        }

        var updateInstance = objectSpace.GetObjectByKey<ApplicationProfileInstance>(draft.ApplicationProfileInstanceId);
        if (syncPeople || draft.Kind != IssueIssuedHeaderKind.Invitation)
        {
            var excludedUpdate = IssueIssuedSeretmezlikGate.RejectIfSelectingExcluded(
                objectSpace,
                updateInstance,
                selected.Select(p => (p.PersonId, p.ExistingLineId, p.PersonName)));
            if (excludedUpdate != null)
            {
                return new IssueIssuedHeaderCreateResult
                {
                    Succeeded = false,
                    ErrorMessage = excludedUpdate,
                };
            }
        }

        try
        {
            return draft.Kind switch
            {
                IssueIssuedHeaderKind.Invitation => UpdateInvitation(objectSpace, draft, headerId, selected, syncPeople),
                IssueIssuedHeaderKind.WorkPermit => UpdateWorkPermit(objectSpace, draft, headerId, selected),
                IssueIssuedHeaderKind.Rejection => UpdateRejection(objectSpace, draft, headerId, selected),
                IssueIssuedHeaderKind.BorderZone => UpdateBorderZone(objectSpace, draft, headerId, selected),
                IssueIssuedHeaderKind.WorkPermitLocationGrant => UpdateWorkPermitLocationGrant(objectSpace, draft, headerId, selected),
                _ => new IssueIssuedHeaderCreateResult { Succeeded = false, ErrorMessage = "Unknown header kind." },
            };
        }
        catch (Exception ex)
        {
            return new IssueIssuedHeaderCreateResult { Succeeded = false, ErrorMessage = ex.Message };
        }
    }

    private static IssueIssuedHeaderCreateResult UpdateInvitation(
        IObjectSpace objectSpace,
        IssueIssuedHeaderComposeDraft draft,
        Guid headerId,
        List<IssueIssuedHeaderPersonLineDraft> selected,
        bool syncPeople)
    {
        var invitation = objectSpace.GetObjectByKey<Invitation>(headerId);
        if (invitation == null)
            return new IssueIssuedHeaderCreateResult { Succeeded = false, ErrorMessage = "Invitation was not found." };

        invitation.InvitationNumber = draft.HeaderNumber.Trim();
        invitation.IssuedDate = draft.PrimaryDate.Date;
        invitation.ExpirationDate = draft.ExpirationDate?.Date;
        invitation.VisaCategory = draft.VisaCategoryId is Guid categoryId && categoryId != Guid.Empty
            ? objectSpace.GetObjectByKey<VisaCategory>(categoryId)
            : null;
        invitation.VisaPeriod = draft.VisaPeriodId is Guid periodId && periodId != Guid.Empty
            ? objectSpace.GetObjectByKey<VisaPeriod>(periodId)
            : null;
        invitation.BorderZoneLocation = string.IsNullOrWhiteSpace(draft.BorderZoneLocation)
            ? BorderZoneSelectionHelper.NoneValue
            : draft.BorderZoneLocation.Trim();
        BorderZoneSelectionHelper.ApplyDefaultIfEmpty(invitation);
        CaseSavedLocation.RememberStored(
            objectSpace,
            invitation.ApplicationProfileInstance,
            ApplicationProfileSavedLocationField.BorderZone,
            invitation.BorderZoneLocation,
            CommaSeparatedSelectionHelper.NoneValue);
        invitation.IsVisaStartAndEndDateDefined = draft.IsVisaStartAndEndDateDefined;
        invitation.VisaStartDate = draft.IsVisaStartAndEndDateDefined ? draft.VisaStartDate?.Date : null;
        invitation.VisaEndDate = draft.IsVisaStartAndEndDateDefined ? draft.VisaEndDate?.Date : null;
        invitation.WorkPermitEndDate = draft.WorkPermitEndDate?.Date;

        if (invitation.InvitationItems == null)
            invitation.InvitationItems = new System.Collections.ObjectModel.ObservableCollection<InvitationItem>();

        var appId = invitation.ApplicationProfileInstance?.ID
            ?? draft.ApplicationProfileInstanceId;

        // Panel sets SyncPeopleOnSave=false for header-only edits so stale Include flags cannot reshuffle people.
        if (syncPeople)
        {
            var persistedIds = QueryInvitationPersonIds(objectSpace, invitation.ID);
            var selectedIds = selected.Select(s => s.PersonId).Where(id => id != Guid.Empty).ToHashSet();

            if (!selectedIds.SetEquals(persistedIds))
            {
            var newlyAdded = selectedIds.Where(id => !persistedIds.Contains(id)).ToList();
            if (newlyAdded.Count > 0)
            {
                var dup = FindPeopleAlreadyOnInvitation(objectSpace, appId, newlyAdded, excludeInvitationId: invitation.ID);
                if (dup.Count > 0)
                {
                    return new IssueIssuedHeaderCreateResult
                    {
                        Succeeded = false,
                        ErrorMessage = FormatAlreadyOnInvitationError(dup),
                    };
                }
            }

            var persistedItems = objectSpace.GetObjectsQuery<InvitationItem>()
                .Where(i => i.Invitation != null && i.Invitation.ID == invitation.ID)
                .ToList();

            foreach (var item in persistedItems)
            {
                var personId = item.Person?.ID ?? Guid.Empty;
                if (personId == Guid.Empty || selectedIds.Contains(personId))
                    continue;
                if (IssuedDocumentLifecycle.IsClosedOrUsed(item) || item.IssuedVisa != null)
                    continue;
                invitation.InvitationItems.Remove(item);
                objectSpace.Delete(item);
            }

            foreach (var row in selected)
            {
                if (persistedIds.Contains(row.PersonId))
                    continue;
                if (invitation.InvitationItems.Any(i => i.Person != null && i.Person.ID == row.PersonId))
                    continue;

                var person = objectSpace.GetObjectByKey<Person>(row.PersonId);
                if (person == null)
                    continue;

                var item = objectSpace.CreateObject<InvitationItem>();
                item.Invitation = invitation;
                item.Person = person;
                item.Passport = row.PassportId is Guid pid
                    ? objectSpace.GetObjectByKey<Passport>(pid)
                    : ApplicationProfileInstancePersonValidItems.ResolvePassport(person);
                invitation.InvitationItems.Add(item);
            }
            }
        }

        objectSpace.CommitChanges();

        return new IssueIssuedHeaderCreateResult
        {
            Succeeded = true,
            HeaderId = invitation.ID,
            HeaderCaption = invitation.InvitationNumber,
            Lines = invitation.InvitationItems.Where(i => i != null).Select(i => new IssueIssuedHeaderCreatedLine
            {
                LineId = i.ID,
                PersonId = i.Person?.ID ?? Guid.Empty,
                PersonName = i.Person?.FullName?.Trim() ?? string.Empty,
                PassportNumber = i.Passport?.PassportNumber?.Trim() ?? string.Empty,
                CanIssueVisa = !IssuedDocumentLifecycle.IsClosedOrUsed(i) && i.Passport != null,
            }).ToList(),
        };
    }

    public static IssueIssuedHeaderCreateResult UpdateWorkPermitHeader(
        IObjectSpace objectSpace,
        Guid headerId,
        string? headerNumber,
        DateTime issuedDate)
    {
        if (objectSpace == null || headerId == Guid.Empty)
        {
            return new IssueIssuedHeaderCreateResult
            {
                Succeeded = false,
                ErrorMessage = "Edit session is not available.",
            };
        }

        if (string.IsNullOrWhiteSpace(headerNumber))
        {
            return new IssueIssuedHeaderCreateResult
            {
                Succeeded = false,
                ErrorMessage = "Work permit number is required.",
            };
        }

        var workPermit = objectSpace.GetObjectByKey<WorkPermit>(headerId);
        if (workPermit == null)
        {
            return new IssueIssuedHeaderCreateResult
            {
                Succeeded = false,
                ErrorMessage = "Work permit was not found.",
            };
        }

        workPermit.WorkPermitNumber = headerNumber.Trim();
        workPermit.IssuedDate = issuedDate == default ? DateTime.Today : issuedDate.Date;
        try
        {
            using (WorkPermitIssuedRosterItemsHelper.SuppressRosterFill())
                objectSpace.CommitChanges();
        }
        catch (Exception ex)
        {
            return new IssueIssuedHeaderCreateResult
            {
                Succeeded = false,
                ErrorMessage = ex.Message,
            };
        }

        return new IssueIssuedHeaderCreateResult
        {
            Succeeded = true,
            HeaderId = workPermit.ID,
            HeaderCaption = workPermit.WorkPermitNumber,
        };
    }

    public static IssueIssuedHeaderCreateResult RemoveWorkPermitPerson(
        IObjectSpace objectSpace,
        Guid headerId,
        Guid personId)
    {
        if (objectSpace == null || headerId == Guid.Empty || personId == Guid.Empty)
        {
            return new IssueIssuedHeaderCreateResult
            {
                Succeeded = false,
                ErrorMessage = "Edit session is not available.",
            };
        }

        var workPermit = objectSpace.GetObjectByKey<WorkPermit>(headerId);
        if (workPermit == null)
        {
            return new IssueIssuedHeaderCreateResult
            {
                Succeeded = false,
                ErrorMessage = "Work permit was not found.",
            };
        }

        var item = workPermit.WorkPermitItems?
            .FirstOrDefault(i => i.Person != null && i.Person.ID == personId);
        if (item == null)
        {
            return new IssueIssuedHeaderCreateResult
            {
                Succeeded = false,
                ErrorMessage = "Work permit item was not found.",
            };
        }

        workPermit.WorkPermitItems!.Remove(item);
        objectSpace.Delete(item);
        try
        {
            using (WorkPermitIssuedRosterItemsHelper.SuppressRosterFill())
                objectSpace.CommitChanges();
        }
        catch (Exception ex)
        {
            return new IssueIssuedHeaderCreateResult
            {
                Succeeded = false,
                ErrorMessage = ex.Message,
            };
        }

        return new IssueIssuedHeaderCreateResult
        {
            Succeeded = true,
            HeaderId = workPermit.ID,
            HeaderCaption = workPermit.WorkPermitNumber,
        };
    }

    private static IssueIssuedHeaderCreateResult UpdateWorkPermit(
        IObjectSpace objectSpace,
        IssueIssuedHeaderComposeDraft draft,
        Guid headerId,
        List<IssueIssuedHeaderPersonLineDraft> selected)
    {
        var workPermit = objectSpace.GetObjectByKey<WorkPermit>(headerId);
        if (workPermit == null)
            return new IssueIssuedHeaderCreateResult { Succeeded = false, ErrorMessage = "Work permit was not found." };

        workPermit.WorkPermitNumber = draft.HeaderNumber.Trim();
        workPermit.IssuedDate = draft.PrimaryDate.Date;

        if (workPermit.WorkPermitItems == null)
            workPermit.WorkPermitItems = new System.Collections.ObjectModel.ObservableCollection<WorkPermitItem>();

        var instance = workPermit.ApplicationProfileInstance;
        var defaultLocations = instance?.MovementPermitLocation?.Trim() ?? string.Empty;
        if (instance != null)
            RememberWorkPermitLocationsOnce(objectSpace, instance, selected, defaultLocations);
        foreach (var row in selected)
        {
            var person = objectSpace.GetObjectByKey<Person>(row.PersonId);
            if (person == null || !person.IsEmployee)
                continue;

            var item = workPermit.WorkPermitItems.FirstOrDefault(i => i.Person != null && i.Person.ID == row.PersonId);
            if (item == null)
            {
                item = objectSpace.CreateObject<WorkPermitItem>();
                item.WorkPermit = workPermit;
                item.Person = person;
                workPermit.WorkPermitItems.Add(item);
            }

            if (instance == null)
                continue;
            ApplyWorkPermitItemFields(objectSpace, instance, item, row, defaultLocations, rememberLocations: false);
        }

        objectSpace.CommitChanges();

        return new IssueIssuedHeaderCreateResult
        {
            Succeeded = true,
            HeaderId = workPermit.ID,
            HeaderCaption = workPermit.WorkPermitNumber,
            Lines = workPermit.WorkPermitItems.Select(ToWorkPermitCreatedLine).ToList(),
        };
    }

    private static IssueIssuedHeaderCreateResult UpdateRejection(
        IObjectSpace objectSpace,
        IssueIssuedHeaderComposeDraft draft,
        Guid headerId,
        List<IssueIssuedHeaderPersonLineDraft> selected)
    {
        var rejection = objectSpace.GetObjectByKey<Rejection>(headerId);
        if (rejection == null)
            return new IssueIssuedHeaderCreateResult { Succeeded = false, ErrorMessage = "Rejection was not found." };

        rejection.RejectedDocNumber = draft.HeaderNumber.Trim();
        rejection.Date = draft.PrimaryDate.Date;
        rejection.Reason = draft.Reason?.Trim() ?? string.Empty;

        if (rejection.RejectionItems == null)
            rejection.RejectionItems = new System.Collections.ObjectModel.ObservableCollection<RejectionItem>();

        foreach (var row in selected)
        {
            if (rejection.RejectionItems.Any(i => i.Person != null && i.Person.ID == row.PersonId))
                continue;

            var person = objectSpace.GetObjectByKey<Person>(row.PersonId);
            if (person == null)
                continue;

            var item = objectSpace.CreateObject<RejectionItem>();
            item.Rejection = rejection;
            item.Person = person;
            item.Passport = row.PassportId is Guid pid
                ? objectSpace.GetObjectByKey<Passport>(pid)
                : ApplicationProfileInstancePersonValidItems.ResolvePassport(person);
            rejection.RejectionItems.Add(item);
        }

        objectSpace.CommitChanges();

        return new IssueIssuedHeaderCreateResult
        {
            Succeeded = true,
            HeaderId = rejection.ID,
            HeaderCaption = rejection.RejectedDocNumber,
            Lines = rejection.RejectionItems.Select(i => new IssueIssuedHeaderCreatedLine
            {
                LineId = i.ID,
                PersonId = i.Person?.ID ?? Guid.Empty,
                PersonName = i.Person?.FullName?.Trim() ?? string.Empty,
                PassportNumber = i.Passport?.PassportNumber?.Trim() ?? string.Empty,
            }).ToList(),
        };
    }

    private static IssueIssuedHeaderCreateResult UpdateBorderZone(
        IObjectSpace objectSpace,
        IssueIssuedHeaderComposeDraft draft,
        Guid headerId,
        List<IssueIssuedHeaderPersonLineDraft> selected)
    {
        if (draft.ExpirationDate is not DateTime endDate || endDate == default)
        {
            return new IssueIssuedHeaderCreateResult
            {
                Succeeded = false,
                ErrorMessage = "End date is required.",
            };
        }

        var borderZone = objectSpace.GetObjectByKey<BorderZone>(headerId);
        if (borderZone == null)
            return new IssueIssuedHeaderCreateResult { Succeeded = false, ErrorMessage = "Border zone was not found." };

        borderZone.BorderZoneNumber = draft.HeaderNumber.Trim();
        borderZone.StartDate = draft.PrimaryDate.Date;
        borderZone.ExpirationDate = endDate.Date;
        if (draft.SourceVisaId is Guid sourceVisaId && sourceVisaId != Guid.Empty)
            borderZone.SourceVisa = objectSpace.GetObjectByKey<Visa>(sourceVisaId);

        if (borderZone.BorderZoneItems == null)
            borderZone.BorderZoneItems = new System.Collections.ObjectModel.ObservableCollection<BorderZoneItem>();

        var instance = borderZone.ApplicationProfileInstance;
        foreach (var row in selected)
        {
            var existing = borderZone.BorderZoneItems.FirstOrDefault(i => i.Person != null && i.Person.ID == row.PersonId);
            if (existing != null)
            {
                if (MeaningfulBorderZoneLocations(row.WorkPermittedLocations) != null)
                    existing.BorderZoneLocation = row.WorkPermittedLocations.Trim();
                else if (instance != null)
                    existing.BorderZoneLocation = ResolveBorderZoneItemLocations(objectSpace, instance, row);
                CaseSavedLocation.RememberStored(
                    objectSpace,
                    instance,
                    ApplicationProfileSavedLocationField.BorderZone,
                    existing.BorderZoneLocation,
                    CommaSeparatedSelectionHelper.NoneValue);
                continue;
            }

            var person = objectSpace.GetObjectByKey<Person>(row.PersonId);
            if (person == null)
                continue;

            var item = objectSpace.CreateObject<BorderZoneItem>();
            item.BorderZone = borderZone;
            item.Person = person;
            item.Passport = row.PassportId is Guid pid
                ? objectSpace.GetObjectByKey<Passport>(pid)
                : ApplicationProfileInstancePersonValidItems.ResolvePassport(person);
            item.BorderZoneLocation = instance == null
                ? (row.WorkPermittedLocations?.Trim() ?? string.Empty)
                : ResolveBorderZoneItemLocations(objectSpace, instance, row);
            CaseSavedLocation.RememberStored(
                objectSpace,
                instance,
                ApplicationProfileSavedLocationField.BorderZone,
                item.BorderZoneLocation,
                CommaSeparatedSelectionHelper.NoneValue);
            borderZone.BorderZoneItems.Add(item);
        }

        objectSpace.CommitChanges();

        return new IssueIssuedHeaderCreateResult
        {
            Succeeded = true,
            HeaderId = borderZone.ID,
            HeaderCaption = borderZone.BorderZoneNumber,
            Lines = borderZone.BorderZoneItems.Select(i => new IssueIssuedHeaderCreatedLine
            {
                LineId = i.ID,
                PersonId = i.Person?.ID ?? Guid.Empty,
                PersonName = i.Person?.FullName?.Trim() ?? string.Empty,
                PassportNumber = i.Passport?.PassportNumber?.Trim() ?? string.Empty,
                LocationsCaption = i.BorderZoneLocation?.Trim() ?? string.Empty,
            }).ToList(),
        };
    }

    public static IssueIssuedHeaderCreateResult? LoadExistingResult(
        IObjectSpace objectSpace,
        IssueIssuedHeaderKind kind,
        Guid headerId)
    {
        if (objectSpace == null || headerId == Guid.Empty)
            return null;

        switch (kind)
        {
            case IssueIssuedHeaderKind.Invitation:
            {
                var invitation = objectSpace.GetObjectByKey<Invitation>(headerId);
                if (invitation == null)
                    return null;
                return new IssueIssuedHeaderCreateResult
                {
                    Succeeded = true,
                    HeaderId = invitation.ID,
                    HeaderCaption = invitation.InvitationNumber ?? string.Empty,
                    Lines = (invitation.InvitationItems ?? Array.Empty<InvitationItem>())
                        .Where(i => i != null)
                        .Select(i => new IssueIssuedHeaderCreatedLine
                        {
                            LineId = i.ID,
                            PersonId = i.Person?.ID ?? Guid.Empty,
                            PersonName = i.Person?.FullName?.Trim() ?? string.Empty,
                            PassportNumber = i.Passport?.PassportNumber?.Trim() ?? string.Empty,
                            CanIssueVisa = !IssuedDocumentLifecycle.IsClosedOrUsed(i) && i.Passport != null,
                        })
                        .ToList(),
                };
            }
            case IssueIssuedHeaderKind.WorkPermit:
            {
                var workPermit = objectSpace.GetObjectByKey<WorkPermit>(headerId);
                if (workPermit == null)
                    return null;
                return new IssueIssuedHeaderCreateResult
                {
                    Succeeded = true,
                    HeaderId = workPermit.ID,
                    HeaderCaption = workPermit.WorkPermitNumber ?? string.Empty,
                    Lines = (workPermit.WorkPermitItems ?? Array.Empty<WorkPermitItem>())
                        .Where(i => i != null)
                        .Select(i => new IssueIssuedHeaderCreatedLine
                        {
                            LineId = i.ID,
                            PersonId = i.Person?.ID ?? Guid.Empty,
                            PersonName = i.Person?.FullName?.Trim() ?? string.Empty,
                            PassportNumber = i.Passport?.PassportNumber?.Trim() ?? string.Empty,
                        })
                        .ToList(),
                };
            }
            case IssueIssuedHeaderKind.Rejection:
            {
                var rejection = objectSpace.GetObjectByKey<Rejection>(headerId);
                if (rejection == null)
                    return null;
                return new IssueIssuedHeaderCreateResult
                {
                    Succeeded = true,
                    HeaderId = rejection.ID,
                    HeaderCaption = rejection.RejectedDocNumber ?? string.Empty,
                    Lines = (rejection.RejectionItems ?? Array.Empty<RejectionItem>())
                        .Where(i => i != null)
                        .Select(i => new IssueIssuedHeaderCreatedLine
                        {
                            LineId = i.ID,
                            PersonId = i.Person?.ID ?? Guid.Empty,
                            PersonName = i.Person?.FullName?.Trim() ?? string.Empty,
                            PassportNumber = i.Passport?.PassportNumber?.Trim() ?? string.Empty,
                        })
                        .ToList(),
                };
            }
            case IssueIssuedHeaderKind.BorderZone:
            {
                var borderZone = objectSpace.GetObjectByKey<BorderZone>(headerId);
                if (borderZone == null)
                    return null;
                return new IssueIssuedHeaderCreateResult
                {
                    Succeeded = true,
                    HeaderId = borderZone.ID,
                    HeaderCaption = borderZone.BorderZoneNumber ?? string.Empty,
                    Lines = (borderZone.BorderZoneItems ?? Array.Empty<BorderZoneItem>())
                        .Where(i => i != null)
                        .Select(i => new IssueIssuedHeaderCreatedLine
                        {
                            LineId = i.ID,
                            PersonId = i.Person?.ID ?? Guid.Empty,
                            PersonName = i.Person?.FullName?.Trim() ?? string.Empty,
                            PassportNumber = i.Passport?.PassportNumber?.Trim() ?? string.Empty,
                            LocationsCaption = i.BorderZoneLocation?.Trim() ?? string.Empty,
                        })
                        .ToList(),
                };
            }
            case IssueIssuedHeaderKind.WorkPermitLocationGrant:
                return SnapshotWorkPermitLocationGrant(objectSpace, headerId);
            default:
                return null;
        }
    }

    public static bool TryCopyDatesFromLastWorkPermit(WorkPermitItem? last, DateTime today, out DateTime start, out DateTime end)
    {
        start = default;
        end = default;
        if (last == null || last.StartDate == default || last.ExpirationDate == default)
            return false;
        if (last.ExpirationDate.Date < today.Date)
            return false;

        start = last.StartDate.Date;
        end = last.ExpirationDate.Date;
        return true;
    }

    public static bool IsWorkPermitCardComplete(IssueIssuedHeaderPersonLineDraft row)
    {
        if (row == null)
            return false;
        if (string.IsNullOrWhiteSpace(row.ItemNumber) || string.IsNullOrWhiteSpace(row.ASNumber))
            return false;
        if (row.PositionId is not Guid posId || posId == Guid.Empty)
            return false;
        if (row.PassportId is null || row.PassportId == Guid.Empty)
            return false;
        if (row.ItemStartDate is not DateTime start || start == default)
            return false;
        if (row.ItemExpirationDate is not DateTime end || end.Date <= start.Date)
            return false;
        return !string.IsNullOrWhiteSpace(row.WorkPermittedLocations);
    }

    private static string? ValidateWorkPermitCards(List<IssueIssuedHeaderPersonLineDraft> selected)
    {
        foreach (var row in selected)
        {
            if (string.IsNullOrWhiteSpace(row.ItemNumber))
                return $"{row.PersonName}: item work-permit number is required.";
            if (string.IsNullOrWhiteSpace(row.ASNumber))
                return $"{row.PersonName}: AS number is required.";
            if (row.PositionId is not Guid posId || posId == Guid.Empty)
                return $"{row.PersonName}: position is required.";
            if (row.PassportId is null || row.PassportId == Guid.Empty)
                return $"{row.PersonName}: passport is required.";
            if (row.ItemStartDate is not DateTime start || start == default)
                return $"{row.PersonName}: start date is required.";
            if (row.ItemExpirationDate is not DateTime end || end.Date <= start.Date)
                return $"{row.PersonName}: end date must be later than start date.";
            if (string.IsNullOrWhiteSpace(row.WorkPermittedLocations))
                return $"{row.PersonName}: work-permitted locations are required.";
        }

        return null;
    }
    public static bool IsWorkPermitLocationGrantCardComplete(IssueIssuedHeaderPersonLineDraft row) =>
        row != null
        && row.PassportId is Guid pid && pid != Guid.Empty
        && !string.IsNullOrWhiteSpace(row.WorkPermittedLocations);

    public static bool IsBorderZoneCardComplete(IssueIssuedHeaderPersonLineDraft row) =>
        row != null
        && row.PassportId is Guid pid && pid != Guid.Empty
        && MeaningfulBorderZoneLocations(row.WorkPermittedLocations) != null;

    private static string? ValidateWorkPermitLocationGrantCards(List<IssueIssuedHeaderPersonLineDraft> selected)
    {
        foreach (var row in selected)
        {
            if (row.PassportId is null || row.PassportId == Guid.Empty)
                return $"{row.PersonName}: passport is required.";
            if (string.IsNullOrWhiteSpace(row.WorkPermittedLocations))
                return $"{row.PersonName}: granted locations are required.";
        }

        return null;
    }

    private static string? ValidateBorderZoneCards(List<IssueIssuedHeaderPersonLineDraft> selected)
    {
        foreach (var row in selected)
        {
            if (row.PassportId is null || row.PassportId == Guid.Empty)
                return $"{row.PersonName}: passport is required.";
            if (MeaningfulBorderZoneLocations(row.WorkPermittedLocations) == null)
                return $"{row.PersonName}: granted border-zone locations are required.";
        }

        return null;
    }

    private static void ApplyBorderZoneCardDefaults(
        IObjectSpace objectSpace,
        Person person,
        IssueIssuedHeaderPersonLineDraft line,
        ApplicationProfileInstance instance)
    {
        _ = objectSpace;
        _ = person;
        _ = instance;
        // Officer enters granted border-zone locations on compose — no Case/Joined prefill.
        line.WorkPermittedLocations = string.Empty;
    }

    private static string ResolveBorderZoneItemLocations(
        IObjectSpace objectSpace,
        ApplicationProfileInstance instance,
        IssueIssuedHeaderPersonLineDraft row)
    {
        _ = objectSpace;
        _ = instance;
        return MeaningfulBorderZoneLocations(row.WorkPermittedLocations) ?? string.Empty;
    }

    private static string? MeaningfulBorderZoneLocations(string? stored)
    {
        var trimmed = stored?.Trim();
        if (string.IsNullOrWhiteSpace(trimmed) || BorderZoneSelectionHelper.IsNoneValue(trimmed))
            return null;
        return trimmed;
    }

    private static void ApplyWorkPermitLocationGrantCardDefaults(
        IObjectSpace objectSpace,
        Person person,
        IssueIssuedHeaderPersonLineDraft line,
        string defaultLocations,
        ApplicationProfileInstance instance)
    {
        if (line.PassportId is null || line.PassportId == Guid.Empty)
        {
            line.IsReady = false;
            line.StatusCaption = "Missing passport";
            line.Include = false;
        }
        else
        {
            line.IsReady = true;
            line.StatusCaption = "Ready";
            line.Include = true;
        }

        // Officer enters granted locations on compose — no Case/Joined prefill.
        _ = defaultLocations;
        line.WorkPermittedLocations = string.Empty;
        var linkedWp = ResolveLinkedWorkPermitItem(objectSpace, instance, person.ID);
        ApplySourceWorkPermitPreview(line, linkedWp);
        if (string.IsNullOrWhiteSpace(line.SourceWorkPermitCaption) || line.SourceWorkPermitId is null)
        {
            line.IsReady = false;
            line.StatusCaption = "Missing linked work permit";
            line.Include = false;
        }
    }

    private static void ApplyWorkPermitCardDefaults(
        IObjectSpace objectSpace,
        Person person,
        IssueIssuedHeaderPersonLineDraft line,
        string defaultLocations,
        ApplicationProfileInstance instance)
    {
        var currentPosition = PersonCurrentItems.GetCurrentPositionHistory(person);
        line.Positions = LoadPositionOptions(person);
        line.PositionId = currentPosition?.ID;
        if (line.PassportId is null || line.PassportId == Guid.Empty)
        {
            line.IsReady = false;
            line.StatusCaption = "Missing passport";
            line.Include = false;
        }
        else if (currentPosition == null)
        {
            line.IsReady = false;
            line.StatusCaption = "No position";
            line.Include = false;
        }
        else
        {
            line.IsReady = true;
            line.StatusCaption = "Ready";
            // Create: officer opts people in. Edit re-checks people already on this permit.
            line.Include = false;
        }

        var linked = IssuedExtensionDefaultsHelper.TryResolveLinkedWorkPermitItem(objectSpace, instance, person);
        // Invitation + work permit: the invitation holds the work-permit end. Item end is that date.
        // Item start is that end minus the invitation visa period. Extension cases keep their own rules.
        bool datesComputed;
        DateTime start;
        DateTime? end;
        string note;
        if (ProducesInvitationAndWorkPermit(instance))
        {
            var invitation = objectSpace.GetObjectsQuery<Invitation>()
                .Where(i => i.ApplicationProfileInstance != null && i.ApplicationProfileInstance.ID == instance.ID)
                .OrderByDescending(i => i.IssuedDate)
                .FirstOrDefault();
            datesComputed = IssuedExtensionDefaultsHelper.TryComputeWorkPermitDatesFromInvitation(
                invitation?.WorkPermitEndDate,
                invitation?.VisaPeriod ?? instance.VisaPeriod,
                out start,
                out var invitationEnd,
                out note);
            end = datesComputed ? invitationEnd : null;
            if (!datesComputed)
                start = default;
        }
        else if (IssuedExtensionDefaultsHelper.IsVisaAndWorkPermitExtension(instance))
        {
            datesComputed = IssuedExtensionDefaultsHelper.TryComputeVisaAndWorkPermitExtensionWorkPermitDates(
                linked?.ExpirationDate,
                instance.VisaPeriod,
                out start,
                out end,
                out note);
        }
        else
        {
            datesComputed = IssuedExtensionDefaultsHelper.TryComputeExtensionDates(
                linked?.ExpirationDate,
                DateTime.Today,
                instance.VisaPeriod,
                out start,
                out end,
                out note);
        }

        if (datesComputed)
        {
            if (start != default)
                line.ItemStartDate = start;
            line.ItemExpirationDate = end;
            if (ProducesInvitationAndWorkPermit(instance))
            {
                line.DatePrefillNote = note;
            }
            else
            {
                var number = linked?.WorkPermitNumber?.Trim();
                line.DatePrefillNote = string.IsNullOrWhiteSpace(number)
                    ? note
                    : $"{note} ({number})";
            }
        }
        else
        {
            line.DatePrefillNote = note;
        }

        line.WorkPermittedLocations = CasePersonRequestedLocation.ResolveForPrefill(
            objectSpace,
            instance.ID,
            person.ID,
            ApplicationProfileInstancePersonRequestedLocationKind.WorkPermit,
            IssuedExtensionDefaultsHelper.ResolveWorkPermitLocations(linked, defaultLocations));

        ApplyInstanceProcessNumberToWorkPermitCard(line, instance);
    }

    private static void ApplyInstanceProcessNumberToWorkPermitCard(
        IssueIssuedHeaderPersonLineDraft line,
        ApplicationProfileInstance? instance)
    {
        var copied = ApplicationProcessNumberHelper.CopyForIssuedDocument(instance);
        if (string.IsNullOrWhiteSpace(copied))
            return;

        line.ASNumber = copied;
        line.AsNumberReadOnly = true;
    }

    private static void BindWorkPermitItemToCard(WorkPermitItem item, IssueIssuedHeaderPersonLineDraft person)
    {
        if (item.Passport != null)
        {
            person.PassportId = item.Passport.ID;
            person.PassportNumber = item.Passport.PassportNumber?.Trim() ?? person.PassportNumber;
            person.IsReady = true;
        }

        person.ItemNumber = item.WorkPermitNumber?.Trim() ?? string.Empty;
        person.ASNumber = item.ASNumber?.Trim() ?? string.Empty;
        person.PositionId = item.CurrentPositionHistory?.ID;
        if (item.Person != null)
            person.Positions = LoadPositionOptions(item.Person);
        person.ItemStartDate = item.StartDate == default ? null : item.StartDate.Date;
        person.ItemExpirationDate = item.ExpirationDate == default ? null : item.ExpirationDate.Date;
        person.WorkPermittedLocations = item.WorkPermittedLocations?.Trim() ?? string.Empty;
        person.DatePrefillNote = string.Empty;
        if (person.PositionId is null || person.PositionId == Guid.Empty || person.PassportId is null)
        {
            person.IsReady = false;
            person.StatusCaption = person.PassportId is null ? "Missing passport" : "No position";
        }
    }

    private static List<IssueIssuedHeaderLookupOption> LoadPositionOptions(Person person)
    {
        return (person.PositionHistory ?? Array.Empty<EmployeePositionHistory>())
            .Where(h => h != null)
            .OrderByDescending(h => h.StartDate)
            .ThenByDescending(h => h.ID)
            .Select(h => new IssueIssuedHeaderLookupOption
            {
                Id = h.ID,
                Caption = string.IsNullOrWhiteSpace(h.Position?.NameTm)
                    ? (h.Title?.Trim() ?? h.ID.ToString("N")[..8])
                    : h.Position!.NameTm,
            })
            .ToList();
    }

    private static void RememberWorkPermitLocationsOnce(
        IObjectSpace objectSpace,
        ApplicationProfileInstance instance,
        IReadOnlyList<IssueIssuedHeaderPersonLineDraft> selected,
        string defaultLocations)
    {
        var labels = new List<string>();
        foreach (var row in selected)
        {
            var stored = string.IsNullOrWhiteSpace(row.WorkPermittedLocations)
                ? CasePersonRequestedLocation.ResolveForPrefill(
                    objectSpace,
                    instance.ID,
                    row.PersonId,
                    ApplicationProfileInstancePersonRequestedLocationKind.WorkPermit,
                    defaultLocations)
                : row.WorkPermittedLocations.Trim();
            labels.AddRange(CaseLocationAutocomplete.ParseChips(stored, string.Empty));
        }

        CaseSavedLocation.RememberAll(
            objectSpace,
            instance,
            ApplicationProfileSavedLocationField.WorkPermitLocation,
            labels);
    }

    private static void ApplyWorkPermitItemFields(
        IObjectSpace objectSpace,
        ApplicationProfileInstance instance,
        WorkPermitItem item,
        IssueIssuedHeaderPersonLineDraft row,
        string defaultLocations,
        bool rememberLocations = true)
    {
        item.WorkPermitNumber = row.ItemNumber.Trim();
        item.ASNumber = row.ASNumber.Trim();
        item.Passport = row.PassportId is Guid pid
            ? objectSpace.GetObjectByKey<Passport>(pid)
            : ApplicationProfileInstancePersonValidItems.ResolvePassport(item.Person);
        item.CurrentPositionHistory = row.PositionId is Guid posId
            ? objectSpace.GetObjectByKey<EmployeePositionHistory>(posId)
            : PersonCurrentItems.GetCurrentPositionHistory(item.Person);
        item.StartDate = row.ItemStartDate?.Date ?? default;
        item.ExpirationDate = row.ItemExpirationDate?.Date ?? default;
        item.WorkPermittedLocations = string.IsNullOrWhiteSpace(row.WorkPermittedLocations)
            ? CasePersonRequestedLocation.ResolveForPrefill(
                objectSpace,
                instance.ID,
                row.PersonId,
                ApplicationProfileInstancePersonRequestedLocationKind.WorkPermit,
                defaultLocations)
            : row.WorkPermittedLocations.Trim();
        if (rememberLocations)
        {
            CaseSavedLocation.RememberStored(
                objectSpace,
                instance,
                ApplicationProfileSavedLocationField.WorkPermitLocation,
                item.WorkPermittedLocations,
                string.Empty);
        }
    }

    private static Guid? FirstAssignedId(params Guid?[] ids)
    {
        foreach (var id in ids)
        {
            if (id is Guid value && value != Guid.Empty)
                return value;
        }

        return null;
    }

    private static IssueIssuedHeaderCreatedLine ToWorkPermitCreatedLine(WorkPermitItem item) =>
        new()
        {
            LineId = item.ID,
            PersonId = item.Person?.ID ?? Guid.Empty,
            PersonName = item.Person?.FullName?.Trim() ?? string.Empty,
            PassportNumber = item.Passport?.PassportNumber?.Trim() ?? string.Empty,
            ItemNumber = item.WorkPermitNumber?.Trim() ?? string.Empty,
            ASNumber = item.ASNumber?.Trim() ?? string.Empty,
            PositionCaption = item.CurrentPositionHistory?.Position?.NameTm
                ?? item.CurrentPositionHistory?.Title
                ?? string.Empty,
            StartDate = item.StartDate == default ? null : item.StartDate.Date,
            ExpirationDate = item.ExpirationDate == default ? null : item.ExpirationDate.Date,
            LocationsCaption = item.WorkPermittedLocations?.Trim() ?? string.Empty,
        };
}