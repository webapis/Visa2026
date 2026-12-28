using System;
using System.Linq;
using DevExpress.Blazor;
using DevExpress.ExpressApp;
using DevExpress.ExpressApp.Blazor.Components.Models;
using DevExpress.ExpressApp.Blazor.Editors;
using Visa2026.Module.BusinessObjects;
using Visa2026.Module.Services.ApplicationWorkspace;

#nullable enable

namespace Visa2026.Blazor.Server.Controllers;

/// <summary>
/// Reloads ApplicationProfileInstance ListViews after Case Workspace progress changes,
/// using the same CollectionSource.Reload path as the toolbar Refresh action.
/// Subscribes to a process-wide hub (not DI) so the event cannot miss the list.
/// </summary>
public sealed class ApplicationProfileInstanceListProgressDisplayRefreshController : ViewController<ListView>
{
    private EventHandler<ComponentInstanceCapturedEventArgs<IGrid>>? _gridCapturedHandler;
    private readonly OwnerCircuitDispatcher _ownerCircuit = new();
    private bool _reloadInFlight;

    public ApplicationProfileInstanceListProgressDisplayRefreshController()
    {
        TargetObjectType = typeof(ApplicationProfileInstance);
        TargetViewNesting = Nesting.Root;
    }

    protected override void OnActivated()
    {
        base.OnActivated();
        _ownerCircuit.Attach();
        ApplicationProfileInstanceListDisplayHub.ProgressChanged += OnProgressChanged;
        FlushPendingAndReload();
    }

    protected override void OnViewControlsCreated()
    {
        base.OnViewControlsCreated();
        HookGridCapture();
        FlushPendingAndReload();
    }

    protected override void OnDeactivated()
    {
        ApplicationProfileInstanceListDisplayHub.ProgressChanged -= OnProgressChanged;
        _ownerCircuit.Detach();
        UnhookGridCapture();
        base.OnDeactivated();
    }

    private void HookGridCapture()
    {
        UnhookGridCapture();
        if (View?.Editor is not DxGridListEditor { GridModel: { } gridModel })
            return;

        _gridCapturedHandler = (_, _) => FlushPendingAndReload();
        gridModel.ComponentInstanceCaptured += _gridCapturedHandler;
    }

    private void UnhookGridCapture()
    {
        if (_gridCapturedHandler != null
            && View?.Editor is DxGridListEditor { GridModel: { } gridModel })
        {
            gridModel.ComponentInstanceCaptured -= _gridCapturedHandler;
        }

        _gridCapturedHandler = null;
    }

    private void OnProgressChanged(Guid instanceId) => _ownerCircuit.Post(ReloadListLikeToolbarRefresh);

    private void FlushPendingAndReload()
    {
        var pending = ApplicationProfileInstanceListDisplayHub.DrainPendingProgressChanges();
        if (pending.Count == 0)
            return;

        ReloadListLikeToolbarRefresh();
    }

    /// <summary>
    /// Same effect as clicking Refresh on the ListView: reload the collection from the DB,
    /// clear NotMapped row-color caches, and let preload + CustomizeElement repaint.
    /// </summary>
    private void ReloadListLikeToolbarRefresh()
    {
        if (_reloadInFlight || View is not { IsDisposed: false } || ObjectSpace == null || ObjectSpace.IsDisposed)
            return;

        _reloadInFlight = true;
        try
        {
            foreach (var row in View.CollectionSource.List.OfType<ApplicationProfileInstance>())
                row.InvalidateListViewDisplayCache();

            View.CollectionSource.Reload();

            if (View.Editor is DxGridListEditor { GridModel.ComponentInstance: { } grid })
            {
                try
                {
                    grid.Reload();
                }
                catch
                {
                    // OnDemand-unmounted grid; CollectionSource.Reload already refreshed data.
                }
            }

            Frame.GetController<ApplicationProfileInstanceProgressColorTabsController>()
                ?.NotifyProgressDisplayChanged();
        }
        catch
        {
            // Best-effort; RefreshViewOnTabFocus still reloads when the tab is focused.
        }
        finally
        {
            _reloadInFlight = false;
        }
    }
}