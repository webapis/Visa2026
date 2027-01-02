using DevExpress.ExpressApp.Model;
using DevExpress.ExpressApp.Model.Core;
using DevExpress.ExpressApp.Model.NodeGenerators;
using Visa2026.Module.BusinessObjects;

namespace Visa2026.Module.Model;

/// <summary>
/// Last visible column on instance ListViews: created / expected templates and percent.
/// </summary>
public sealed class ApplicationProfileInstanceTemplateCompletenessColumnUpdater
    : ModelNodesGeneratorUpdater<ModelViewsNodesGenerator>
{
    public const string ColumnId = nameof(ApplicationProfileInstance.TemplateCompletenessDisplay);

    public const int ColumnWidth = 120;

    private static readonly string[] ApplicationInstanceListViewIds =
    [
        ApplicationProfileInstanceProgressRouteNavigation.LegacySourceListView,
        ApplicationProfileInstanceProgressRouteNavigation.SourceListView,
        ApplicationProfileInstanceProgressRouteNavigation.ListViewViaMinistries,
        ApplicationProfileInstanceProgressRouteNavigation.ListViewDirectMigration,
        ApplicationProfileInstanceProgressRouteNavigation.ListViewStaged,
        ApplicationProfileInstanceProgressRouteNavigation.ListViewInProcess,
        ApplicationProfileInstanceTemplateReadinessNavigation.ListViewStaged,
        ApplicationProfileInstanceTemplateReadinessNavigation.ListViewViaMinistries,
        ApplicationProfileInstanceTemplateReadinessNavigation.ListViewDirectMigration,
        global::Visa2026.Module.PersonNestedCollectionLayout.ApplicationProfileInstancesListView,
    ];

    public override void UpdateNode(ModelNode node)
    {
        var views = (IModelViews)node;
        foreach (var listViewId in ApplicationInstanceListViewIds)
        {
            if (views[listViewId] is not IModelListView listView)
                continue;

            EnsureColumn(listView);
        }
    }

    internal static void EnsureColumn(IModelListView listView)
    {
        var column = listView.Columns[ColumnId]
            ?? listView.Columns.AddNode<IModelColumn>(ColumnId);
        column.PropertyName = ColumnId;
        column.Width = ColumnWidth;

        var lastVisible = listView.Columns
            .Where(c => !ReferenceEquals(c, column) && c.Index >= 0)
            .Select(c => c.Index)
            .DefaultIfEmpty(-1)
            .Max();
        column.Index = lastVisible + 1;
    }
}