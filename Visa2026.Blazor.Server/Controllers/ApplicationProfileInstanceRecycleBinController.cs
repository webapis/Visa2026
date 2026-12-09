using System;
using DevExpress.ExpressApp;
using Microsoft.Extensions.DependencyInjection;
using Visa2026.Blazor.Server.Services;
using Visa2026.Module.BusinessObjects;
using Visa2026.Module.Services.ApplicationWorkspace;

namespace Visa2026.Blazor.Server.Controllers;

/// <summary>
/// Shows the shared recycle bin on every application profile instance list.
/// </summary>
public sealed class ApplicationProfileInstanceRecycleBinController : ObjectViewController<ListView, ApplicationProfileInstance>
{
    private ApplicationProfileInstanceRecycleBinSession? _session;

    protected override void OnActivated()
    {
        base.OnActivated();
        if (View?.Id?.EndsWith("LookupListView", StringComparison.Ordinal) == true)
            return;

        _session = Application?.ServiceProvider?.GetService<ApplicationProfileInstanceRecycleBinSession>();
        if (_session == null)
            return;

        var objectSpace = ObjectSpace;
        _session.Attach(
            () => ApplicationProfileInstanceRecycleBin.List(objectSpace),
            id => ApplicationProfileInstanceRecycleBin.Restore(objectSpace, id),
            id => ApplicationProfileInstanceRecycleBin.Purge(objectSpace, id, DateTime.UtcNow),
            () =>
            {
                if (!objectSpace.IsDisposed)
                    objectSpace.Refresh();
            });
        _session.Reload();
    }

    protected override void OnDeactivated()
    {
        _session?.Detach();
        _session = null;
        base.OnDeactivated();
    }
}
