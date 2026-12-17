using System;
using DevExpress.Blazor;
using DevExpress.ExpressApp;
using DevExpress.ExpressApp.Blazor.Editors;
using Microsoft.Extensions.DependencyInjection;
using Visa2026.Module.BusinessObjects;
using Visa2026.Module.Services.ApplicationWorkspace;

#nullable enable

namespace Visa2026.Blazor.Server.Controllers;

/// <summary>
/// After Case Workspace progress commits, reloads the list row display cache and forces
/// DxGrid to re-run CustomizeElement so visa-progress-row background colors update without
/// the officer clicking Refresh. Also drains pending progress ids when the list tab is shown.
/// </summary>
public sealed class ApplicationProfileInstanceListProgressDisplayRefreshController : ViewController<ListView>
{
    private IApplicationProfileInstanceDeletedNotifier? _notifier;

    public ApplicationProfileInstanceListProgressDisplayRefreshController()
    {
        TargetObjectType = typeof(ApplicationProfileInstance);
        TargetViewNesting = Nesting.Root;
    }

    protected override void OnActivated()
    {
        base.OnActivated();
        _notifier = Application?.ServiceProvider?.GetService<IApplicationProfileInstanceDeletedNotifier>();
        if (_notifier != null)
            _notifier.ProgressChanged += OnProgressChanged;

        FlushPendingProgressChanges();
    }

    protected override void OnViewControlsCreated()
    {
        base.OnViewControlsCreated();
        FlushPendingProgressChanges();
    }

    protected override void OnDeactivated()
    {
        if (_notifier != null)
        {
            _notifier.ProgressChanged -= OnProgressChanged;
            _notifier = null;
        }

        base.OnDeactivated();
    }

    private void OnProgressChanged(Guid instanceId) => RefreshProgressDisplayFromOutside(instanceId);

    private void FlushPendingProgressChanges()
    {
        if (_notifier == null || View is not { IsDisposed: false })
            return;

        var pending = _notifier.DrainPendingProgressChanges();
        if (pending.Count == 0)
            return;

        foreach (var id in pending)
            RefreshProgressDisplayFromOutside(id);
    }

    public void RefreshProgressDisplayFromOutside(Guid instanceId)
    {
        if (View is not { IsDisposed: false } || ObjectSpace == null || ObjectSpace.IsDisposed)
            return;

        if (instanceId != Guid.Empty)
        {
            try
            {
                var local = ObjectSpace.GetObjectByKey<ApplicationProfileInstance>(instanceId);
                if (local != null)
                {
                    ObjectSpace.ReloadObject(local);
                    local.InvalidateListViewDisplayCache();
                }
            }
            catch
            {
                // Preload path below still re-queries LatestProgress.
            }

            Frame.GetController<ApplicationListViewPreloadController>()?.RefreshDisplayFor(instanceId);
        }

        var painted = TryForceGridReload();
        if (painted && instanceId != Guid.Empty)
            _notifier?.ClearPendingProgress(instanceId);

        Frame.GetController<ApplicationProfileInstanceProgressColorTabsController>()
            ?.NotifyProgressDisplayChanged();
    }

    /// <summary>
    /// Returns true only when DxGrid was available and Reload ran (list tab is mounted).
    /// </summary>
    private bool TryForceGridReload()
    {
        if (View?.Editor is DxGridListEditor { GridModel.ComponentInstance: { } grid })
        {
            try
            {
                grid.Reload();
                return true;
            }
            catch
            {
                return false;
            }
        }

        return false;
    }
}