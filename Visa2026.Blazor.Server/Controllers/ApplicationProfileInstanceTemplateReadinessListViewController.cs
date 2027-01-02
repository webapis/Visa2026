using DevExpress.ExpressApp;
using DevExpress.ExpressApp.Blazor.SystemModule;
using Visa2026.Module.BusinessObjects;

namespace Visa2026.Blazor.Server.Controllers;

/// <summary>
/// Şablon taýýarlygy lists sit in a DashboardView, so XAF treats them as nested.
/// Keep virtual scrolling on and let the grid fill the tab instead of sizing to the rows.
/// </summary>
public sealed class ApplicationProfileInstanceTemplateReadinessListViewController : ViewController<ListView>
{
    protected override void OnActivated()
    {
        base.OnActivated();
        if (!ApplicationProfileInstanceTemplateReadinessNavigation.IsReportListView(View?.Id))
            return;

        if (View.Model is IModelListViewBlazor blazorModel)
        {
            blazorModel.ShowAllRows = false;
            blazorModel.VirtualScrollingEnabled = true;
        }
    }
}