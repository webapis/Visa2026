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
/// Dedicated template-readiness ListViews and the DashboardView that tabs them.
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
            ApplicationProfileInstanceTemplateReadinessNavigation.CaptionStaged);
        var via = EnsureListView(
            views,
            source,
            ApplicationProfileInstanceTemplateReadinessNavigation.ListViewViaMinistries,
            ApplicationProfileInstanceProgressRouteNavigation.CriteriaViaMinistries,
            ApplicationProfileInstanceTemplateReadinessNavigation.CaptionViaMinistries);
        var direct = EnsureListView(
            views,
            source,
            ApplicationProfileInstanceTemplateReadinessNavigation.ListViewDirectMigration,
            ApplicationProfileInstanceProgressRouteNavigation.CriteriaDirectMigration,
            ApplicationProfileInstanceTemplateReadinessNavigation.CaptionDirectMigration);

        EnsureDashboard(views, staged, via, direct);
    }

    private static IModelListView EnsureListView(
        IModelViews views,
        IModelListView source,
        string viewId,
        string criteria,
        string caption)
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

        ShowOnlyReportColumns(view, viewId);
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

    private static void ShowOnlyReportColumns(IModelListView view, string viewId)
    {
        foreach (var column in view.Columns)
            column.Index = -1;

        var index = 0;
        Show(view, nameof(ApplicationProfileInstance.FullApplicationNumber), index++);
        if (viewId == ApplicationProfileInstanceTemplateReadinessNavigation.ListViewStaged)
            Show(view, nameof(ApplicationProfileInstance.ApplicationDate), index++);
        Show(view, nameof(ApplicationProfileInstance.TotalPersonCount), index++);
        Show(view, nameof(ApplicationProfileInstance.ApplicationProfile), index++);
        foreach (var propertyName in ApplicationProfileInstanceTemplateReadinessNavigation.VisibilityColumns(viewId))
            Show(view, propertyName, index++);
        Show(view, nameof(ApplicationProfileInstance.TemplateCompletenessDisplay), index);
    }

    private static void Show(IModelListView view, string propertyName, int index)
    {
        var column = view.Columns[propertyName] ?? view.Columns.AddNode<IModelColumn>(propertyName);
        column.PropertyName = propertyName;
        column.Index = index;
        var width = WidthFor(propertyName);
        if (width > 0)
            column.Width = width;
    }

    private static int WidthFor(string propertyName) =>
        propertyName switch
        {
            nameof(ApplicationProfileInstance.TargetApplicationTypeDisplay) => 180,
            nameof(ApplicationProfileInstance.TemplateVisibilityContractorMinistryDisplay) => 140,
            nameof(ApplicationProfileInstance.TemplateVisibilityGuramaDisplay) => 180,
            nameof(ApplicationProfileInstance.TemplateVisibilityProjectDisplay) => 150,
            nameof(ApplicationProfileInstance.TemplateVisibilityDepartmentDisplay) => 120,
            nameof(ApplicationProfileInstance.TemplateVisibilityMigrationServiceDisplay) => 160,
            nameof(ApplicationProfileInstance.TemplateCompletenessDisplay) =>
                ApplicationProfileInstanceTemplateCompletenessColumnUpdater.ColumnWidth,
            _ => 0,
        };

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
        main.RelativeSize = 100;
        SetCssClass(main, "xaf-fill-root");
        AddLayoutItem(main, "Legend", legend, 8);
        if (main["Legend"] is IModelNode legendNode)
            SetCssClass(legendNode, "visa-template-readiness-legend");

        var tabs = main.AddNode<IModelTabbedGroup>("Tabs");
        tabs.RelativeSize = 92;
        SetCssClass(tabs, "xaf-fill-tabbed");
        AddTab(tabs, "StagedTab", stagedItem, 0);
        AddTab(tabs, "ViaMinistriesTab", viaItem, 1);
        AddTab(tabs, "DirectMigrationTab", directItem, 2);
    }

    private static void AddTab(
        IModelTabbedGroup tabs,
        string tabId,
        IModelDashboardViewItem item,
        int index)
    {
        var tab = tabs.AddNode<IModelLayoutGroup>(tabId);
        tab.Caption = item.Caption;
        tab.Index = index;
        tab.Direction = FlowDirection.Vertical;
        tab.ShowCaption = true;
        tab.RelativeSize = 100;
        SetCssClass(tab, "xaf-fill-available");
        AddLayoutItem(tab, item.Id, item, 100);
        if (tab[item.Id] is IModelLayoutViewItem layoutItem)
        {
            layoutItem.ShowCaption = false;
            SetCssClass(layoutItem, "xaf-fill-available");
        }
    }

    private static void SetCssClass(IModelNode node, string cssClass)
    {
        if (node is ModelNode modelNode)
            modelNode.SetValue("CustomCSSClassName", cssClass);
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