using System;
using System.Linq;
using DevExpress.ExpressApp;
using Microsoft.Extensions.DependencyInjection;
using Visa2026.Module.BusinessObjects;
using Visa2026.Module.Services.ApplicationWorkspace;

#nullable enable

namespace Visa2026.Module.Controllers;

/// <summary>
/// Refreshes open ApplicationProfileInstance ListViews after a case is deleted, its
/// special-follow-up flag changes, or Case Workspace progress is saved in another ObjectSpace,
/// so list rows and color-tab counts stay current without a manual Refresh click.
/// </summary>
public sealed class ApplicationProfileInstanceListDeletedRefreshController : ViewController<ListView>
{
    private IApplicationProfileInstanceDeletedNotifier? _notifier;

    public ApplicationProfileInstanceListDeletedRefreshController()
    {
        TargetObjectType = typeof(ApplicationProfileInstance);
        TargetViewNesting = Nesting.Root;
    }

    protected override void OnActivated()
    {
        base.OnActivated();
        _notifier = Application?.ServiceProvider?.GetService<IApplicationProfileInstanceDeletedNotifier>();
        if (_notifier == null)
            return;

        _notifier.Deleted += OnInstanceDeleted;
        _notifier.SpecialFollowUpChanged += OnSpecialFollowUpChanged;
        _notifier.ProgressChanged += OnProgressChanged;
    }

    protected override void OnDeactivated()
    {
        if (_notifier != null)
        {
            _notifier.Deleted -= OnInstanceDeleted;
            _notifier.SpecialFollowUpChanged -= OnSpecialFollowUpChanged;
            _notifier.ProgressChanged -= OnProgressChanged;
            _notifier = null;
        }

        base.OnDeactivated();
    }

    private void OnInstanceDeleted(Guid instanceId) => RefreshList();

    private void OnSpecialFollowUpChanged(Guid instanceId, bool enabled) => RefreshList();

    private void OnProgressChanged(Guid instanceId) => RefreshProgressRow(instanceId);

    private void RefreshList()
    {
        if (View?.ObjectSpace == null || View.ObjectSpace.IsDisposed)
            return;

        View.ObjectSpace.Refresh();
    }

    /// <summary>
    /// ObjectSpace.Refresh keeps the same BO instances; NotMapped ListRowCssClass stays stale
    /// unless we invalidate and re-warm after the denormalized latest-progress fields reload.
    /// </summary>
    private void RefreshProgressRow(Guid instanceId)
    {
        if (View?.ObjectSpace == null || View.ObjectSpace.IsDisposed || instanceId == Guid.Empty)
            return;

        try
        {
            var local = View.ObjectSpace.GetObjectByKey<ApplicationProfileInstance>(instanceId);
            if (local != null)
            {
                View.ObjectSpace.ReloadObject(local);
                local.InvalidateListViewDisplayCache();
                local.WarmListViewDisplayCache();
            }
            else
            {
                View.ObjectSpace.Refresh();
                foreach (var row in View.CollectionSource.List.OfType<ApplicationProfileInstance>())
                    row.InvalidateListViewDisplayCache();
            }
        }
        catch
        {
            if (!View.ObjectSpace.IsDisposed)
                View.ObjectSpace.Refresh();
        }
    }
}