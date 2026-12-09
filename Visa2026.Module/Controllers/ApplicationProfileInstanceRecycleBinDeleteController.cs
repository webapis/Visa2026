using System;
using System.Linq;
using DevExpress.ExpressApp;
using DevExpress.ExpressApp.SystemModule;
using DevExpress.ExpressApp.Validation;
using DevExpress.Persistent.Validation;
using Visa2026.Module.BusinessObjects;
using Visa2026.Module.Localization;
using Visa2026.Module.Services.ApplicationWorkspace;

namespace Visa2026.Module.Controllers;

/// <summary>
/// Delete on an application profile instance sends the case to the recycle bin.
/// Locked cases, issued records, progress history, and roster locks do not block that delete.
/// </summary>
public sealed class ApplicationProfileInstanceRecycleBinDeleteController : ViewController
{
    private DeleteObjectsViewController? _deleteController;
    private PersistenceValidationController? _validationController;
    private string? _previousConfirmation;
    private bool _reloadAfterBin;

    protected override void OnActivated()
    {
        base.OnActivated();
        ObjectSpace.ObjectDeleting += OnObjectDeleting;
        ObjectSpace.CustomDeleteObjects += OnCustomDeleteObjects;
        ObjectSpace.Committed += OnCommitted;
        _deleteController = Frame.GetController<DeleteObjectsViewController>();
        if (_deleteController != null)
        {
            _deleteController.Deleting += OnDeleting;
            if (View is ListView && View.ObjectTypeInfo?.Type == typeof(ApplicationProfileInstance))
            {
                _previousConfirmation = _deleteController.DeleteAction.ConfirmationMessage;
                _deleteController.DeleteAction.ConfirmationMessage =
                    VisaUiMessages.Get("ApplicationProfileInstance.RecycleBin.ConfirmDelete");
            }
        }

        _validationController = Frame.GetController<PersistenceValidationController>();
        if (_validationController != null)
            _validationController.ContextValidating += OnContextValidating;
    }

    protected override void OnDeactivated()
    {
        ObjectSpace.ObjectDeleting -= OnObjectDeleting;
        ObjectSpace.CustomDeleteObjects -= OnCustomDeleteObjects;
        ObjectSpace.Committed -= OnCommitted;
        if (_deleteController != null)
        {
            _deleteController.Deleting -= OnDeleting;
            if (_previousConfirmation != null)
                _deleteController.DeleteAction.ConfirmationMessage = _previousConfirmation;
            _deleteController = null;
            _previousConfirmation = null;
        }

        if (_validationController != null)
        {
            _validationController.ContextValidating -= OnContextValidating;
            _validationController = null;
        }

        base.OnDeactivated();
    }

    private void OnCustomDeleteObjects(object sender, CustomDeleteObjectsEventArgs e)
    {
        var objects = e.Objects.Cast<object>().ToList();
        var instances = objects.OfType<ApplicationProfileInstance>().ToList();
        if (instances.Count == 0 || instances.Count != objects.Count)
            return;

        e.Handled = true;
        _reloadAfterBin = true;
        foreach (var instance in instances)
            ApplicationProfileInstanceRecycleBin.Prepare(ObjectSpace, instance);
    }

    private void OnCommitted(object sender, EventArgs e)
    {
        if (!_reloadAfterBin)
            return;

        _reloadAfterBin = false;
        if (View is ListView listView)
            listView.CollectionSource.Reload();
    }

    private void OnDeleting(object sender, DeletingEventArgs e)
    {
        foreach (var instance in e.Objects.OfType<ApplicationProfileInstance>().ToList())
            ApplicationProfileInstanceRecycleBin.Prepare(ObjectSpace, instance);
    }

    private void OnObjectDeleting(object sender, ObjectsManipulatingEventArgs e)
    {
        foreach (var instance in e.Objects.OfType<ApplicationProfileInstance>().ToList())
            ApplicationProfileInstanceRecycleBin.Prepare(ObjectSpace, instance);
    }

    private void OnContextValidating(object sender, ContextValidatingEventArgs e)
    {
        var contextId = e.Context.Id;
        if (contextId != nameof(DefaultContexts.Save) && contextId != nameof(DefaultContexts.Delete))
            return;

        for (var i = e.TargetObjects.Count - 1; i >= 0; i--)
        {
            var target = e.TargetObjects[i];
            if (target == null)
                continue;

            if (target is ApplicationProfileInstance instance
                && ApplicationProfileInstanceRecycleBin.IsSendingToBin(ObjectSpace, instance.ID))
            {
                e.TargetObjects.RemoveAt(i);
                continue;
            }

            if (OwnsRecyclingInstance(target))
                e.TargetObjects.RemoveAt(i);
        }
    }

    private bool OwnsRecyclingInstance(object target)
    {
        var instanceId = target switch
        {
            ApplicationProfileInstanceProgress progress => progress.ApplicationProfileInstance?.ID ?? Guid.Empty,
            ApplicationProfileInstanceProgressFile file => file.Progress?.ApplicationProfileInstance?.ID ?? Guid.Empty,
            ApplicationProfileInstanceExclusion exclusion => exclusion.ApplicationProfileInstanceId,
            ApplicationProfileInstanceExclusionPerson person => person.Exclusion?.ApplicationProfileInstanceId ?? Guid.Empty,
            ApplicationProfileInstancePersonResolvedLink link => link.ApplicationProfileInstanceId,
            ApplicationProfileInstancePersonRequestedLocation location => location.ApplicationProfileInstanceId,
            ApplicationProfileInstancePersonAddress2Note note => note.ApplicationProfileInstanceId,
            ApplicationProfileInstanceApprovalLegSnapshot snapshot => snapshot.ApplicationProfileInstanceId,
            InvitationAddress address => address.ApplicationProfileInstanceId ?? Guid.Empty,
            Invitation invitation => invitation.ApplicationProfileInstance?.ID ?? Guid.Empty,
            InvitationItem invitationItem => invitationItem.Invitation?.ApplicationProfileInstance?.ID ?? Guid.Empty,
            WorkPermit permit => permit.ApplicationProfileInstance?.ID ?? Guid.Empty,
            WorkPermitItem permitItem => permitItem.WorkPermit?.ApplicationProfileInstance?.ID ?? Guid.Empty,
            BorderZone zone => zone.ApplicationProfileInstance?.ID ?? Guid.Empty,
            BorderZoneItem zoneItem => zoneItem.BorderZone?.ApplicationProfileInstance?.ID ?? Guid.Empty,
            Rejection rejection => rejection.ApplicationProfileInstance?.ID ?? Guid.Empty,
            RejectionItem rejectionItem => rejectionItem.Rejection?.ApplicationProfileInstance?.ID ?? Guid.Empty,
            Visa visa => visa.IssuingApplicationProfileInstance?.ID ?? Guid.Empty,
            WorkPermitLocationGrant grant => grant.ApplicationProfileInstance?.ID ?? Guid.Empty,
            _ => Guid.Empty,
        };

        return instanceId != Guid.Empty
            && ApplicationProfileInstanceRecycleBin.IsSendingToBin(ObjectSpace, instanceId);
    }
}
