using DevExpress.Blazor;
using DevExpress.ExpressApp;
using DevExpress.ExpressApp.Blazor.Components.Models;
using DevExpress.ExpressApp.Blazor.Editors;
using Microsoft.EntityFrameworkCore;
using Visa2026.Module.BusinessObjects;
using Visa2026.Module.Model;
using Visa2026.Module.Services.ApplicationWorkspace;
using Visa2026.Module.Services.WordReports;

namespace Visa2026.Blazor.Server.Controllers;

/// <summary>
/// EF Include + display-cache warmup for large <see cref="Application"/> ListViews.
/// Sync preloads the first viewport; background + scroll-ahead cover the rest.
/// </summary>
public sealed class ApplicationListViewPreloadController : ViewController<ListView>
{
    private const int BatchSize = 200;
    private const int InitialSyncBatchCount = 4;
    private const int ScrollAheadRows = 160;
    private const int ScrollBehindRows = 40;
    private const int BackgroundYieldEveryBatches = 3;

    private readonly HashSet<Guid> preloadedIds = new();
    private readonly Dictionary<Guid, IReadOnlyList<ApplicationWorkspaceListProgressSteps.Step>> progressById = new();
    private readonly Dictionary<Guid, IReadOnlyList<ApplicationWorkspaceIssuedResultListCoverage.Chip>> resultById = new();
    private readonly Dictionary<Guid, IReadOnlyList<ApplicationListLinkedPeople.Row>> peopleById = new();
    private readonly Dictionary<Guid, VisaIssueWindowCalculator.Badge?> visaWindowById = new();
    private readonly Dictionary<Guid, ApplicationProfileInstanceTemplateCompleteness.Result> templatesById = new();
    private EventHandler? collectionReloadedHandler;
    private EventHandler? collectionChangedHandler;
    private EventHandler<ComponentInstanceCapturedEventArgs<IGrid>>? gridCapturedHandler;
    private CancellationTokenSource? preloadCts;
    private int lastScrollAheadVisibleIndex = -1;

    public ApplicationListViewPreloadController()
    {
        TargetObjectType = typeof(ApplicationProfileInstance);
    }

    protected override void OnActivated()
    {
        base.OnActivated();
        // Toolbar Refresh recreates the collection (CollectionChanged). It does not raise CollectionReloaded.
        collectionReloadedHandler ??= (_, _) => StartPreload(syncBatches: InitialSyncBatchCount);
        collectionChangedHandler ??= (_, _) => StartPreload(syncBatches: InitialSyncBatchCount);
        View.CollectionSource.CollectionReloaded += collectionReloadedHandler;
        View.CollectionSource.CollectionChanged += collectionChangedHandler;
    }

    protected override void OnViewControlsCreated()
    {
        base.OnViewControlsCreated();
        if (View.Editor is DxGridListEditor gridListEditor && gridListEditor.GridModel != null)
        {
            gridListEditor.GridModel.TextWrapEnabled = false;
            gridCapturedHandler ??= (_, _) => StartPreload(syncBatches: InitialSyncBatchCount);
            gridListEditor.GridModel.ComponentInstanceCaptured += gridCapturedHandler;
        }

        StartPreload(syncBatches: InitialSyncBatchCount);
    }

    protected override void OnDeactivated()
    {
        preloadCts?.Cancel();
        preloadCts?.Dispose();
        preloadCts = null;
        preloadedIds.Clear();
        templatesById.Clear();
        lastScrollAheadVisibleIndex = -1;

        if (gridCapturedHandler != null && View.Editor is DxGridListEditor gridListEditor && gridListEditor.GridModel != null)
            gridListEditor.GridModel.ComponentInstanceCaptured -= gridCapturedHandler;

        if (collectionReloadedHandler != null)
            View.CollectionSource.CollectionReloaded -= collectionReloadedHandler;
        if (collectionChangedHandler != null)
            View.CollectionSource.CollectionChanged -= collectionChangedHandler;

        base.OnDeactivated();
    }

    internal IReadOnlyList<ApplicationWorkspaceListProgressSteps.Step> ProgressStepsFor(Guid id) =>
        id != Guid.Empty && progressById.TryGetValue(id, out var steps)
            ? steps
            : Array.Empty<ApplicationWorkspaceListProgressSteps.Step>();

    internal IReadOnlyList<ApplicationWorkspaceIssuedResultListCoverage.Chip> ResultChipsFor(Guid id) =>
        id != Guid.Empty && resultById.TryGetValue(id, out var chips)
            ? chips
            : Array.Empty<ApplicationWorkspaceIssuedResultListCoverage.Chip>();

    internal IReadOnlyList<ApplicationListLinkedPeople.Row> LinkedPeopleFor(Guid id) =>
        id != Guid.Empty && peopleById.TryGetValue(id, out var people)
            ? people
            : Array.Empty<ApplicationListLinkedPeople.Row>();

    internal VisaIssueWindowCalculator.Badge? VisaWindowFor(Guid id) =>
        id != Guid.Empty && visaWindowById.TryGetValue(id, out var badge) ? badge : null;

    /// <summary>
    /// Re-query LatestProgress and re-warm NotMapped row color for one instance after a
    /// Case Workspace progress commit in another ObjectSpace.
    /// </summary>
    internal void RefreshDisplayFor(Guid id)
    {
        if (id == Guid.Empty || View is not { IsDisposed: false })
            return;

        preloadedIds.Remove(id);
        progressById.Remove(id);
        resultById.Remove(id);
        peopleById.Remove(id);
        visaWindowById.Remove(id);
        templatesById.Remove(id);
        PreloadByIds(new[] { id });
        RepaintLoadedRows();
    }

    internal void EnsureScrollAheadIfNeeded(IGrid grid, int visibleIndex)
    {
        if (visibleIndex < 0)
            return;

        if (lastScrollAheadVisibleIndex >= 0
            && visibleIndex >= lastScrollAheadVisibleIndex
            && visibleIndex < lastScrollAheadVisibleIndex + 40)
            return;

        EnsureScrollAhead(grid, visibleIndex);
    }

    private void EnsureScrollAhead(IGrid grid, int visibleIndex)
    {
        var pendingIds = new List<Guid>();
        for (var rowIndex = Math.Max(0, visibleIndex - ScrollBehindRows); rowIndex < visibleIndex + ScrollAheadRows; rowIndex++)
        {
            if (grid.GetDataItem(rowIndex) is not ApplicationProfileInstance application)
                break;

            if (!preloadedIds.Contains(application.ID))
                pendingIds.Add(application.ID);
        }

        if (pendingIds.Count == 0)
            return;

        lastScrollAheadVisibleIndex = visibleIndex;
        PreloadByIds(pendingIds);
    }

    private void StartPreload(int syncBatches = 0)
    {
        if (View?.CollectionSource.List == null || View.CollectionSource.List.Count == 0)
            return;

        // Paint the previous fill onto the new instances before the grid renders.
        ApplyIdCacheToListRows();

        preloadCts?.Cancel();
        preloadCts?.Dispose();
        preloadCts = new CancellationTokenSource();
        preloadedIds.Clear();
        lastScrollAheadVisibleIndex = -1;
        _ = PreloadListApplicationsAsync(preloadCts.Token, syncBatches);
    }

    private async Task PreloadListApplicationsAsync(CancellationToken cancellationToken, int syncBatches)
    {
        if (View?.CollectionSource.List == null || View.CollectionSource.List.Count == 0)
            return;

        var ids = View.CollectionSource.List.OfType<ApplicationProfileInstance>().Select(a => a.ID).Distinct().ToList();
        var syncRowCount = Math.Min(syncBatches * BatchSize, ids.Count);
        for (var offset = 0; offset < syncRowCount; offset += BatchSize)
            PreloadByIds(ids.Skip(offset).Take(BatchSize).ToList());

        if (syncRowCount > 0)
            RepaintLoadedRows();

        if (syncRowCount >= ids.Count)
            return;

        await Task.Yield();
        var batchesSinceYield = 0;
        for (var offset = syncRowCount; offset < ids.Count; offset += BatchSize)
        {
            cancellationToken.ThrowIfCancellationRequested();
            PreloadByIds(ids.Skip(offset).Take(BatchSize).ToList());
            if (++batchesSinceYield < BackgroundYieldEveryBatches)
                continue;

            batchesSinceYield = 0;
            await Task.Yield();
        }
    }

    private void PreloadByIds(IReadOnlyList<Guid> ids)
    {
        if (ids.Count == 0)
            return;

        var pendingIds = ids.Where(id => !preloadedIds.Contains(id)).Distinct().ToList();
        if (pendingIds.Count == 0)
            return;

        for (var offset = 0; offset < pendingIds.Count; offset += BatchSize)
            PreloadBatch(pendingIds.Skip(offset).Take(BatchSize).ToList());
    }

    private void PreloadBatch(List<Guid> batchIds)
    {
        if (batchIds.Count == 0)
            return;

        var applications = ObjectSpace.GetObjectsQuery<ApplicationProfileInstance>()
            .Where(application => batchIds.Contains(application.ID))
            .Include(application => application.LatestProgress!).ThenInclude(progress => progress.State)
            .Include(application => application.LatestProgress!).ThenInclude(progress => progress.State)
            .Include(application => application.ApplicationProfile)
            .Include(application => application.ApplicationType!)
            .Include(application => application.ApprovalLegProfile!)
                .ThenInclude(profile => profile.MinistryLegs)
                .ThenInclude(leg => leg.ApprovingMinistry)
            .Include(application => application.Urgency)
            .Include(application => application.VisaPeriod)
            .Include(application => application.VisaType)
            .Include(application => application.MigrationService)
            .Include(application => application.ProjectContract)
            .Include(application => application.Department)
            .Include(application => application.TargetApplicationProfileInstance!)
                .ThenInclude(target => target.ApplicationProfile)
            .Include(application => application.SubmitToApprovingMinistry)
            .Include(application => application.SubmitToMigrationService)
            .Include(application => application.ApprovalLegSnapshots)
            .AsSplitQuery()
            .ToList();

        var personCounts = ObjectSpace.GetObjectsQuery<ApplicationProfileInstance>()
            .Where(application => batchIds.Contains(application.ID))
            .Select(application => new { ApplicationProfileInstanceId = application.ID, Count = application.People.Count })
            .ToDictionary(x => x.ApplicationProfileInstanceId, x => x.Count);

        ApplicationWorkspaceIssuedResultListCoverage.ApplyTo(ObjectSpace, applications);
        ApplicationWorkspaceListProgressSteps.ApplyTo(ObjectSpace, applications);
        ApplicationProfileInstanceTemplateCompleteness.ApplyTo(ObjectSpace, applications);

        var rejectionInstanceIds = ObjectSpace.GetObjectsQuery<Rejection>()
            .Where(r => r.ApplicationProfileInstance != null && batchIds.Contains(r.ApplicationProfileInstance.ID))
            .Select(r => r.ApplicationProfileInstance!.ID)
            .Distinct()
            .ToHashSet();

        foreach (var application in applications)
        {
            application.SetListViewTotalPersonCount(personCounts.GetValueOrDefault(application.ID, 0));
            application.SetListViewHasApplicationResultRejection(
                rejectionInstanceIds.Contains(application.ID));
            application.InvalidateListViewDisplayCache();
            application.WarmListViewDisplayCache();
            progressById[application.ID] = application.ListViewProgressSteps;
            resultById[application.ID] = application.ListViewResultCoverageChips;
            peopleById[application.ID] = application.ListViewLinkedPeople;
            visaWindowById[application.ID] = application.ListViewVisaIssueWindow;
            templatesById[application.ID] = application.ListViewTemplateCompleteness;
            preloadedIds.Add(application.ID);
        }

        CopyDisplayCacheToListRows(applications);
    }

    /// <summary>
    /// The grid is bound to the collection instances. A separate query can return
    /// different objects; the progress and result caches have to be on the rows shown.
    /// </summary>
    private void CopyDisplayCacheToListRows(IReadOnlyList<ApplicationProfileInstance> loaded)
    {
        var list = View?.CollectionSource.List;
        if (list == null || loaded.Count == 0)
            return;

        var loadedById = new Dictionary<Guid, ApplicationProfileInstance>(loaded.Count);
        foreach (var application in loaded)
            loadedById[application.ID] = application;

        foreach (var row in list.OfType<ApplicationProfileInstance>())
        {
            if (!loadedById.TryGetValue(row.ID, out var source) || ReferenceEquals(source, row))
                continue;

            row.SetListViewTotalPersonCount(source.TotalPersonCount);
            row.SetListViewResultCoverage(source.ListViewResultCoverageChips);
            row.SetListViewVisaIssueWindow(source.ListViewVisaIssueWindow);
            row.SetListViewProgressSteps(source.ListViewProgressSteps);
            row.SetListViewLinkedPeople(source.ListViewLinkedPeople);
            row.SetListViewTemplateCompleteness(source.ListViewTemplateCompleteness);
            if (source.ListViewHasApplicationResultRejection.HasValue)
            {
                row.SetListViewHasApplicationResultRejection(
                    source.ListViewHasApplicationResultRejection.Value);
            }

            row.InvalidateListViewDisplayCache();
            row.WarmListViewDisplayCache();
        }
    }

    /// <summary>
    /// Copies the id cache onto whatever instances the recreated collection is holding.
    /// </summary>
    private void ApplyIdCacheToListRows()
    {
        var list = View?.CollectionSource.List;
        if (list == null)
            return;

        foreach (var row in list.OfType<ApplicationProfileInstance>())
        {
            if (row.ListViewProgressSteps.Count == 0
                && progressById.TryGetValue(row.ID, out var steps)
                && steps.Count > 0)
                row.SetListViewProgressSteps(steps);

            var stampedChips = false;
            if (row.ListViewResultCoverageChips.Count == 0
                && resultById.TryGetValue(row.ID, out var chips)
                && chips.Count > 0)
            {
                row.SetListViewResultCoverage(chips);
                stampedChips = true;
            }

            var stampedWindow = false;
            if (row.ListViewVisaIssueWindow == null && visaWindowById.TryGetValue(row.ID, out var visaWindow))
            {
                row.SetListViewVisaIssueWindow(visaWindow);
                stampedWindow = true;
            }

            if (row.ListViewLinkedPeople.Count == 0
                && peopleById.TryGetValue(row.ID, out var people)
                && people.Count > 0)
                row.SetListViewLinkedPeople(people);

            if (templatesById.TryGetValue(row.ID, out var templates))
                row.SetListViewTemplateCompleteness(templates);

            if (stampedChips || stampedWindow)
            {
                row.InvalidateListViewDisplayCache();
                row.WarmListViewDisplayCache();
            }
        }
    }

    /// <summary>
    /// Puts the stepper and chip templates back on the columns. Does not reload the grid,
    /// because a reload replaces the instances and drops the in-memory progress.
    /// </summary>
    private void RepaintLoadedRows()
    {
        ApplyIdCacheToListRows();
        Frame.GetController<ApplicationListViewProgressStepsController>()?.ApplyStepperTemplate();
        Frame.GetController<ApplicationListViewLinkedPeopleController>()?.ApplyPeopleTemplate();
        Frame.GetController<ApplicationListViewResultCoverageController>()?.ApplyChipTemplate();
        Frame.GetController<ApplicationListViewCompletionPercentageController>()?.ApplyPercentTemplate();
        Frame.GetController<ApplicationListViewTemplateCompletenessController>()?.ApplyTemplate();

        if (View != null
            && !PersonLinkedApplicationsColumnWidths.SkipAutoFit(View.Id)
            && View.Editor is DxGridListEditor { GridModel.ComponentInstance: { } grid })
        {
            Frame.GetController<ApplicationListViewProgressStepsController>()?.SuppressWidthSave();
            grid.AutoFitColumnWidths();
        }

        Frame.GetController<ApplicationListViewProgressStepsController>()?.RestoreProgressColumnWidth();
    }
}
