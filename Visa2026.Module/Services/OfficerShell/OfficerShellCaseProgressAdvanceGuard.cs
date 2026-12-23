using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using DevExpress.ExpressApp;
using Microsoft.EntityFrameworkCore;
using Visa2026.Module.BusinessObjects;
using Visa2026.Module.Localization;

namespace Visa2026.Module.Services.OfficerShell;

/// <summary>
/// Keeps Case Workspace Advance from treating a missing progress load or a stale Result
/// as the generic "not allowed for route" message.
/// </summary>
internal static class OfficerShellCaseProgressAdvanceGuard
{
    public static ApplicationProfileInstanceProgress? ResolveLatestForAdvance(
        ApplicationProfileInstance application,
        IObjectSpace? objectSpace)
    {
        EnsureHistoryAttached(application, objectSpace);
        var fromHistory = ApplicationProfileInstanceProgressHelper.GetLatest(application.ProgressHistory, objectSpace);
        if (fromHistory != null)
            return fromHistory;

        var fromPointer = ApplicationLatestProgressSyncHelper.ResolveLatestForDisplay(application);
        if (fromPointer == null)
            return null;

        // Transition validation walks ProgressHistory; keep the denormalized row in the collection.
        application.ProgressHistory ??= new ObservableCollection<ApplicationProfileInstanceProgress>();
        if (!application.ProgressHistory.Contains(fromPointer))
            application.ProgressHistory.Add(fromPointer);
        return fromPointer;
    }

    /// <summary>
    /// True when denormalized latest fields say the case has progress, but Advance still
    /// has no latest row after hydrate — UI was likely built from a fuller load.
    /// </summary>
    public static bool HistoryLooksBroken(
        ApplicationProfileInstance application,
        ApplicationProfileInstanceProgress? latest)
    {
        if (latest != null)
            return false;

        return application.LatestProgressId != null
            || application.LatestProgress != null
            || !string.IsNullOrWhiteSpace(application.LatestPrimaryStateCode);
    }

    /// <summary>
    /// True when Advance is asked to write the state that is already the latest row.
    /// The first save succeeded; the open dialog has not caught up.
    /// </summary>
    public static bool IsAlreadyRecorded(
        string? chosenCode,
        ApplicationProfileInstanceProgress? latest)
    {
        var current = latest?.State?.Code?.Trim();
        var chosen = chosenCode?.Trim();
        return !string.IsNullOrEmpty(current)
            && !string.IsNullOrEmpty(chosen)
            && string.Equals(current, chosen, StringComparison.OrdinalIgnoreCase);
    }

    public static string DescribeNotAllowed(
        string chosenCode,
        ApplicationProfileInstanceProgress? latest)
    {
        if (IsAlreadyRecorded(chosenCode, latest))
        {
            return VisaUiMessages.Get("ApplicationProfileInstance.Workspace.ProgressAlreadyRecorded");
        }

        var current = latest?.State?.Code?.Trim();
        return VisaUiMessages.Format(
            "ApplicationProgress.InvalidTransition",
            string.IsNullOrEmpty(current) ? "—" : current,
            chosenCode);
    }

    public static string DescribeMissingState(string chosenCode) =>
        VisaUiMessages.Format("ApplicationProfileInstance.Workspace.ProgressStateCatalogMissing", chosenCode);

    public static string DescribeHistoryUnavailable() =>
        VisaUiMessages.Get("ApplicationProfileInstance.Workspace.ProgressRefreshRequired");

    public static void EnsureHistoryAttached(
        ApplicationProfileInstance application,
        IObjectSpace? objectSpace)
    {
        if (application == null || objectSpace == null)
            return;

        if (application.ProgressHistory is { Count: > 0 })
            return;

        if (application.LatestProgressId == null
            && application.LatestProgress == null
            && string.IsNullOrWhiteSpace(application.LatestPrimaryStateCode))
        {
            return;
        }

        try
        {
            var instanceId = application.ID;
            var rows = objectSpace.GetObjectsQuery<ApplicationProfileInstanceProgress>()
                .Include(p => p.State)
                .Where(p => p.ApplicationProfileInstance != null && p.ApplicationProfileInstance.ID == instanceId)
                .ToList();

            application.ProgressHistory ??= new ObservableCollection<ApplicationProfileInstanceProgress>();
            foreach (var row in rows)
            {
                if (!application.ProgressHistory.Contains(row))
                    application.ProgressHistory.Add(row);
            }

            if (application.LatestProgress == null && application.LatestProgressId is Guid lid && lid != Guid.Empty)
            {
                application.LatestProgress = application.ProgressHistory.FirstOrDefault(p => p.ID == lid)
                    ?? objectSpace.GetObjectByKey<ApplicationProfileInstanceProgress>(lid);
            }
        }
        catch
        {
            // Caller reports ProgressRefreshRequired when latest is still missing.
        }
    }
}