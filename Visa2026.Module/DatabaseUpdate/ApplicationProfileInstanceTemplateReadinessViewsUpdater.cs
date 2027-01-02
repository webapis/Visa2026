using DevExpress.ExpressApp;
using DevExpress.ExpressApp.Layout;
using DevExpress.ExpressApp.Model;
using DevExpress.ExpressApp.Model.Core;
using DevExpress.ExpressApp.Model.NodeGenerators;
using DevExpress.ExpressApp.SystemModule;
using Visa2026.Module.BusinessObjects;
using Visa2026.Module.Model;

namespace Visa2026.Module.DatabaseUpdate;

/// <summary>
/// Dedicated template-readiness ListViews and the DashboardView that stacks them.
/// </summary>
public sealed class ApplicationProfileInstanceTemplateReadinessViewsUpdater
    : ModelNodesGeneratorUpdater<ModelViewsNodesGenerator>
{
    public override void UpdateNode(ModelNode node) => Ensure((IModelViews)node);

    internal static void Ensure(IModelViews views)
    {
        var source = views[ApplicationProfileInstanceProgressRouteNavigation.SourceListView] as IModelListView
            ?? views[ApplicationProfileInstanceProgressRouteNavigation.LegacySourceListView] as IModelListView;
        if (source == null)
            return;

        var staged = EnsureListView(
            views,
            source,
            ApplicationProfileInstanceTemplateReadinessNavigation.ListViewStaged,
            ApplicationProfileInstanceProgressRouteNavigation.CriteriaStaged,
            ApplicationProfileInstanceTemplateReadinessNavigation.CaptionStaged,
            showDate: true);
        var via = EnsureListView(
            views,
            source,
            ApplicationProfileInstanceTemplateReadinessNavigation.ListViewViaMinistries,
            ApplicationProfileInstanceProgressRouteNavigation.CriteriaViaMinistries,
            ApplicationProfileInstanceTemplateReadinessNavigation.CaptionViaMinistries,
            showDate: false);
        var direct = EnsureListView(
            views,
            source,
            ApplicationProfileInstanceTemplateReadinessNavigation.ListViewDirectMigration,
            ApplicationProfileInstanceProgressRouteNavigation.CriteriaDirectMigration,
            ApplicationProfileInstanceTemplateReadinessNavigation.CaptionDirectMigration,
            showDate: false);

        EnsureDashboard(views, staged, via, direct);
    }

    private static IModelListView EnsureListView(
        IModelViews views,
        IModelListView source,
        string viewId,
        string criteria,
        string caption,
        bool showDate)
    {
        var view = views[viewId] as IModelListView ?? views.AddNode<IModelListView>(viewId);
        view.ModelClass = source.ModelClass;
        if (view.Columns.Count == 0)
            CopyColumns(source, view);
        view.Criteria = criteria;
        view.Caption = caption;
        view.AllowNew = false;
        view.AllowDelete = false;
        view.AllowEdit = false;
        view.DataAccessMode = CollectionSourceDataAccessMode.Client;
        if (source.DetailView != null)
            view.DetailView = source.DetailView;

        ShowOnlyReportColumns(view, showDate);
        ApplicationProfileInstanceTemplateCompletenessColumnUpdater.EnsureColumn(view);
        return view;
    }

    private static void CopyColumns(IModelListView source, IModelListView target)
    {
        foreach (var sourceColumn in source.Columns)
        {
            if (string.IsNullOrWhiteSpace(sourceColumn.PropertyName))
                continue;

            var targetColumn = target.Columns[sourceColumn.Id] ?? target.Columns.AddNode<IModelColumn>(sourceColumn.Id);
            targetColumn.PropertyName = sourceColumn.PropertyName;
            targetColumn.Index = sourceColumn.Index;
            targetColumn.Caption = sourceColumn.Caption;
            targetColumn.Width = sourceColumn.Width;
        }
    }

    private static void ShowOnlyReportColumns(IModelListView view, bool showDate)
    {
        foreach (var column in view.Columns)
            column.Index = -1;

        var index = 0;
        Show(view, nameof(ApplicationProfileInstance.FullApplicationNumber), index++);
        if (showDate)
            Show(view, nameof(ApplicationProfileInstance.ApplicationDate), index++);
        Show(view, nameof(ApplicationProfileInstance.TotalPersonCount), index++);
        Show(view, nameof(ApplicationProfileInstance.ApplicationProfile), index++);
        Show(view, nameof(ApplicationProfileInstance.TemplateCompletenessDisplay), index);
    }

    private static void Show(IModelListView view, string propertyName, int index)
    {
        var column = view.Columns[propertyName] ?? view.Columns.AddNode<IModelColumn>(propertyName);
        column.PropertyName = propertyName;
        column.Index = index;
    }

    private static void EnsureDashboard(
        IModelViews views,
        IModelListView staged,
        IModelListView via,
        IModelListView direct)
    {
        var dashboard = views[ApplicationProfileInstanceTemplateReadinessNavigation.DashboardViewId] as IModelDashboardView
            ?? views.AddNode<IModelDashboardView>(ApplicationProfileInstanceTemplateReadinessNavigation.DashboardViewId);
        dashboard.Caption = ApplicationProfileInstanceTemplateReadinessNavigation.Caption;

        var stagedItem = EnsureDashboardItem(dashboard, "Staged", staged, ApplicationProfileInstanceTemplateReadinessNavigation.CaptionStaged);
        var viaItem = EnsureDashboardItem(dashboard, "ViaMinistries", via, ApplicationProfileInstanceTemplateReadinessNavigation.CaptionViaMinistries);
        var directItem = EnsureDashboardItem(dashboard, "DirectMigration", direct, ApplicationProfileInstanceTemplateReadinessNavigation.CaptionDirectMigration);
        var legend = dashboard.Items["Legend"] as IModelStaticText
            ?? dashboard.Items.AddNode<IModelStaticText>("Legend");
        legend.Text = ApplicationProfileInstanceTemplateReadinessNavigation.Legend;

        var layout = dashboard.Layout;
        while (layout.Count > 0)
            layout[0].Remove();

        var main = layout.AddNode<IModelLayoutGroup>("Main");
        main.Direction = FlowDirection.Vertical;
        AddLayoutItem(main, "Staged", stagedItem, 32);
        AddLayoutItem(main, "ViaMinistries", viaItem, 28);
        AddLayoutItem(main, "DirectMigration", directItem, 28);
        AddLayoutItem(main, "Legend", legend, 12);
    }

    private static IModelDashboardViewItem EnsureDashboardItem(
        IModelDashboardView dashboard,
        string id,
        IModelListView view,
        string caption)
    {
        var item = dashboard.Items[id] as IModelDashboardViewItem
            ?? dashboard.Items.AddNode<IModelDashboardViewItem>(id);
        item.View = view;
        item.Caption = caption;
        return item;
    }

    private static void AddLayoutItem(IModelLayoutGroup parent, string id, IModelViewItem item, double relativeSize)
    {
        var layoutItem = parent.AddNode<IModelLayoutViewItem>(id);
        layoutItem.ViewItem = item;
        layoutItem.RelativeSize = relativeSize;
        layoutItem.ShowCaption = item is IModelDashboardViewItem;
    }
}