using System.Globalization;
using DevExpress.Blazor;
using DevExpress.ExpressApp;
using DevExpress.ExpressApp.Blazor.Editors;
using DevExpress.ExpressApp.Blazor.Editors.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Visa2026.Module.BusinessObjects;
using Visa2026.Module.Model;
using Visa2026.Module.Services.WordReports;

namespace Visa2026.Blazor.Server.Controllers;

/// <summary>
/// Paints the Şablonlar pill. The cell is display-only; the row still opens the case.
/// </summary>
public sealed class ApplicationListViewTemplateCompletenessController : ViewController<ListView>
{
    private CancellationTokenSource? deferredApplyCts;

    public ApplicationListViewTemplateCompletenessController()
    {
        TargetObjectType = typeof(ApplicationProfileInstance);
    }

    protected override void OnViewControlsCreated()
    {
        base.OnViewControlsCreated();
        ApplyTemplate();
        ScheduleDeferredApply();
    }

    protected override void OnDeactivated()
    {
        deferredApplyCts?.Cancel();
        deferredApplyCts?.Dispose();
        deferredApplyCts = null;
        base.OnDeactivated();
    }

    internal void ApplyTemplate()
    {
        if (View?.Editor is not DxGridListEditor { GridModel: not null } gridListEditor)
            return;

        foreach (var columnModel in gridListEditor.GridDataColumnModels)
        {
            if (!IsTemplateCompletenessColumn(columnModel))
                continue;

            columnModel.AllowSort = true;
            columnModel.SortMode = GridColumnSortMode.Value;
            columnModel.Width = ApplicationProfileInstanceTemplateCompletenessColumnUpdater.ColumnWidth
                .ToString(CultureInfo.InvariantCulture) + "px";
            columnModel.CellDisplayTemplate = context => builder => RenderPill(builder, context.DataItem);
        }
    }

    private void ScheduleDeferredApply()
    {
        deferredApplyCts?.Cancel();
        deferredApplyCts?.Dispose();
        deferredApplyCts = new CancellationTokenSource();
        var token = deferredApplyCts.Token;
        _ = ApplyDeferredAsync(token);
    }

    private async Task ApplyDeferredAsync(CancellationToken cancellationToken)
    {
        try
        {
            await Task.Delay(150, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            return;
        }

        if (View is { IsDisposed: false })
            ApplyTemplate();
    }

    private static bool IsTemplateCompletenessColumn(DxGridDataColumnModel column) =>
        string.Equals(
            column.FieldName,
            ApplicationProfileInstanceTemplateCompletenessColumnUpdater.ColumnId,
            StringComparison.Ordinal)
        || string.Equals(
            column.Name,
            ApplicationProfileInstanceTemplateCompletenessColumnUpdater.ColumnId,
            StringComparison.Ordinal);

    private static void RenderPill(RenderTreeBuilder builder, object? dataItem)
    {
        if (dataItem is not ApplicationProfileInstance application)
        {
            builder.AddContent(0, "\u2014");
            return;
        }

        var result = application.ListViewTemplateCompleteness
            ?? ApplicationProfileInstanceTemplateCompleteness.Evaluate(application);
        builder.OpenElement(0, "span");
        builder.AddAttribute(1, "class", "lv-template-pill lv-template-pill--" + result.Tone);
        builder.AddContent(2, result.Display);
        builder.CloseElement();
    }
}