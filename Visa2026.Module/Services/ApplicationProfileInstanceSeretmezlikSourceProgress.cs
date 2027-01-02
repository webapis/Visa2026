#nullable enable

using System.Globalization;
using DevExpress.ExpressApp;
using Microsoft.EntityFrameworkCore;
using Visa2026.Module.BusinessObjects;
using Visa2026.Module.Services.ApplicationWorkspace;

namespace Visa2026.Module.Services;

/// <summary>
/// Seretmezlik letter number and date come from one ministry decision step
/// on the source case, not from that case's own application number and date.
/// </summary>
public static class ApplicationProfileInstanceSeretmezlikSourceProgress
{
    public static bool IsSelectable(ApplicationProfileInstanceProgress? step)
    {
        if (step == null)
            return false;
        if (!ApplicationProfileInstanceProgressLegCodes.IsMinistryDecisionStateCode(step.State?.Code))
            return false;
        if (string.IsNullOrWhiteSpace(step.ResultNumber))
            return false;
        return step.Date != default;
    }

    public static string FormatLabel(ApplicationProfileInstanceProgress step)
    {
        ArgumentNullException.ThrowIfNull(step);
        var ministry = step.MinistryStepLabel?.Trim() ?? string.Empty;
        var date = step.Date == default
            ? string.Empty
            : step.Date.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture);
        var number = step.ResultNumber?.Trim() ?? string.Empty;
        return string.Join(
            " · ",
            new[] { ministry, date, number }.Where(part => !string.IsNullOrWhiteSpace(part)));
    }

    public static string ResultNumberText(ApplicationProfileInstanceProgress? step) =>
        IsSelectable(step) ? step!.ResultNumber!.Trim() : string.Empty;

    public static string ResultDateText(ApplicationProfileInstanceProgress? step) =>
        IsSelectable(step)
            ? step!.Date.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture)
            : string.Empty;

    public static IReadOnlyList<ApplicationProfileInstanceProgress> ListSelectable(
        ApplicationProfileInstance? source)
    {
        if (source?.ProgressHistory == null)
            return Array.Empty<ApplicationProfileInstanceProgress>();

        return source.ProgressHistory
            .Where(IsSelectable)
            .OrderBy(step => step.Date)
            .ThenBy(step => step.Order)
            .ToList();
    }

    public static IReadOnlyList<ApplicationProfileInstanceProgress> ListSelectable(
        IObjectSpace objectSpace,
        Guid sourceId)
    {
        ArgumentNullException.ThrowIfNull(objectSpace);
        if (sourceId == Guid.Empty)
            return Array.Empty<ApplicationProfileInstanceProgress>();

        return objectSpace.GetObjectsQuery<ApplicationProfileInstanceProgress>()
            .Include(step => step.State)
            .Include(step => step.ApplicationProfileInstance!)
                .ThenInclude(application => application.ApprovalLegSnapshots)
            .Include(step => step.ApplicationProfileInstance!)
                .ThenInclude(application => application.ApprovalLegProfile!)
                    .ThenInclude(profile => profile.MinistryLegs)
                        .ThenInclude(leg => leg.ApprovingMinistry)
            .Where(step => step.ApplicationProfileInstance != null
                && step.ApplicationProfileInstance.ID == sourceId)
            .AsEnumerable()
            .Where(IsSelectable)
            .OrderBy(step => step.Date)
            .ThenBy(step => step.Order)
            .ToList();
    }

    public static ApplicationWorkspaceLookupOption ToLookupOption(ApplicationProfileInstanceProgress step) =>
        new()
        {
            Id = step.ID,
            DisplayName = FormatLabel(step),
        };

    public static ApplicationProfileInstanceProgress? Resolve(
        ApplicationProfileInstance application,
        IObjectSpace? objectSpace)
    {
        ArgumentNullException.ThrowIfNull(application);

        var step = application.TargetApplicationProfileInstanceProgress;
        var stepId = application.TargetApplicationProfileInstanceProgressId
            ?? step?.ID;
        if (step == null && objectSpace != null && stepId is Guid id && id != Guid.Empty)
            step = objectSpace.GetObjectByKey<ApplicationProfileInstanceProgress>(id);
        if (step == null && stepId is Guid historyId && historyId != Guid.Empty)
        {
            step = application.TargetApplicationProfileInstance?.ProgressHistory?
                .FirstOrDefault(row => row != null && row.ID == historyId);
        }

        if (!IsSelectable(step))
            return null;

        var targetId = application.TargetApplicationProfileInstanceId
            ?? application.TargetApplicationProfileInstance?.ID;
        var parentId = step!.ApplicationProfileInstance?.ID;
        if (targetId is Guid expected && expected != Guid.Empty
            && parentId is Guid actual && actual != Guid.Empty
            && actual != expected)
            return null;

        return step;
    }

    public static void Clear(ApplicationProfileInstance application)
    {
        ArgumentNullException.ThrowIfNull(application);
        application.TargetApplicationProfileInstanceProgress = null;
        application.TargetApplicationProfileInstanceProgressId = null;
    }

    public static bool TryAssign(
        ApplicationProfileInstance application,
        IObjectSpace objectSpace,
        string? value,
        out string? error)
    {
        ArgumentNullException.ThrowIfNull(application);
        ArgumentNullException.ThrowIfNull(objectSpace);
        error = null;

        if (string.IsNullOrWhiteSpace(value))
        {
            Clear(application);
            return true;
        }

        if (!Guid.TryParse(value.Trim(), out var id) || id == Guid.Empty)
        {
            error = "Select a valid application process.";
            return false;
        }

        var targetId = application.TargetApplicationProfileInstanceId
            ?? application.TargetApplicationProfileInstance?.ID;
        if (targetId is not Guid sourceId || sourceId == Guid.Empty)
        {
            error = "Select the target application first.";
            return false;
        }

        var step = objectSpace.GetObjectByKey<ApplicationProfileInstanceProgress>(id);
        if (step == null)
        {
            error = "Application process was not found.";
            return false;
        }

        var parentId = step.ApplicationProfileInstance?.ID;
        if (parentId is not Guid actual || actual != sourceId)
        {
            error = "Choose a process from the target application.";
            return false;
        }

        if (!IsSelectable(step))
        {
            error = "Choose a ministry step that has a result number and date.";
            return false;
        }

        application.TargetApplicationProfileInstanceProgress = step;
        application.TargetApplicationProfileInstanceProgressId = step.ID;
        return true;
    }

    public static IReadOnlyList<ApplicationWorkspaceCaseHeaderFieldUpdate> OrderForApply(
        IEnumerable<ApplicationWorkspaceCaseHeaderFieldUpdate>? updates)
    {
        if (updates == null)
            return Array.Empty<ApplicationWorkspaceCaseHeaderFieldUpdate>();

        return updates
            .Select((update, index) => (update, index))
            .OrderBy(item => ApplyRank(item.update?.Key))
            .ThenBy(item => item.index)
            .Select(item => item.update)
            .Where(update => update != null)
            .Cast<ApplicationWorkspaceCaseHeaderFieldUpdate>()
            .ToList();
    }

    private static int ApplyRank(string? key)
    {
        if (string.Equals(
            key,
            ApplicationWorkspaceCaseHeaderFieldsHelper.TargetApplicationProfileInstance,
            StringComparison.Ordinal))
            return 0;
        if (string.Equals(
            key,
            ApplicationWorkspaceCaseHeaderFieldsHelper.TargetApplicationProfileInstanceProgress,
            StringComparison.Ordinal))
            return 2;
        return 1;
    }
}
