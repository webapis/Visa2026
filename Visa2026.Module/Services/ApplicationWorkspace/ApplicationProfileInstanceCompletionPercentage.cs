using System;
using System.Collections.Generic;
using Visa2026.Module.BusinessObjects;

namespace Visa2026.Module.Services.ApplicationWorkspace;

/// <summary>
/// Process completion 0–100 for an instance ListView.
/// A green list row is always 100%: the same Via-ministry issuance gate (and finished Issued /
/// hand-in routes) that paints the row green.
/// Otherwise: Direct routes that end at hand-in score the two steps alone.
/// Routes that continue to the CO / AS step use Phase 1 (max 40) then Phase 2 coverage (max 60).
/// Phase 2 scores only the produce-flag chips the green gate requires (invitation apps omit
/// visa). Rejection chips stay out of Phase 2. On every profile, people already on a Rejection
/// are omitted from all required produce chips (invitation / visa / work permit / border zone /
/// location …) when chips are built. Empty roster (0/0) earns no Phase 2.
/// </summary>
public static class ApplicationProfileInstanceCompletionPercentage
{
    public const int Phase1Weight = 40;
    public const int Phase2Weight = 60;

    /// <summary>
    /// AS / process number received — past “Awaiting AS (CO) number”.
    /// Uses denormalized <see cref="ApplicationProfileInstance.ProcessNumber"/> and/or
    /// a <c>PROCESS_STARTED</c> history row (direct routes may only set the number).
    /// </summary>
    public static bool HasPassedAsGate(ApplicationProfileInstance? application)
    {
        if (application == null)
            return false;

        if (!string.IsNullOrWhiteSpace(ApplicationProcessNumberHelper.Normalize(application.ProcessNumber)))
            return true;

        return ApplicationProcessNumberHelper.HasProcessStartedStep(application);
    }

    public static int Calculate(ApplicationProfileInstance? application)
    {
        if (application == null)
            return 0;

        if (IsProcessComplete(application))
            return 100;

        return Calculate(
            application.ListViewProgressSteps,
            application.ListViewResultCoverageChips,
            HasPassedAsGate(application),
            ApplicationWorkspaceViaMinistryIssuanceGreenGate.RequiredChipKeys(application));
    }

    /// <summary>
    /// Same rule as a green list row: produce-flag chips complete at the CO / AS step,
    /// stored Issued, or a finished hand-in route (for example Seretmezlik).
    /// </summary>
    public static bool IsProcessComplete(ApplicationProfileInstance? application)
    {
        if (application == null)
            return false;

        var primary = PrimaryStateCode(application);
        if (string.Equals(
                primary,
                ApplicationProfileInstanceProgressStateCodes.ProcessIssued,
                StringComparison.OrdinalIgnoreCase))
            return true;

        if (ApplicationWorkspaceViaMinistryIssuanceGreenGate.IsGreen(application, primary))
            return true;

        return ApplicationProfileInstanceProgressTransitionHelper.IsTerminalStateCode(primary, application)
            && ApplicationMigrationSubmission.IsState(primary);
    }

    private static string PrimaryStateCode(ApplicationProfileInstance application)
    {
        if (!string.IsNullOrWhiteSpace(application.LatestPrimaryStateCode))
            return application.LatestPrimaryStateCode.Trim();

        var latest = ApplicationLatestProgressSyncHelper.ResolveLatestForDisplay(application);
        return ApplicationProfileInstanceProgressPrimaryStateCodeResolver.ResolveFromLatest(latest) ?? string.Empty;
    }

    public static int Calculate(
        IReadOnlyList<ApplicationWorkspaceListProgressSteps.Step>? steps,
        IReadOnlyList<ApplicationWorkspaceIssuedResultListCoverage.Chip>? chips,
        bool asGatePassed,
        IReadOnlyList<string>? requiredChipKeys = null)
    {
        // Direct hand-in is the last step: no CO node and no issued-document result.
        if (EndsAtHandIn(steps))
            return CalculateHandInPercent(steps);

        // Always score the timeline from actual step states — do not lock Phase 1 at 40
        // just because a process number exists (incomplete current step must stay below 100%).
        var phase1 = CalculatePhase1Points(steps);
        if (!asGatePassed)
            return Math.Clamp(phase1, 0, Phase1Weight);

        var phase2 = CalculatePhase2Points(chips, requiredChipKeys);
        return Math.Clamp(phase1 + phase2, 0, 100);
    }

    /// <summary>
    /// Phase 1 points (0–40): completed steps / total steps.
    /// A step is completed when it is done, or when it is the migration step and the
    /// CO / AS number has already been received (that step comes after awaiting the number).
    /// Other current / pending steps do not count.
    /// </summary>
    public static int CalculatePhase1Points(IReadOnlyList<ApplicationWorkspaceListProgressSteps.Step>? steps)
    {
        if (steps == null || steps.Count == 0)
            return 0;

        var done = 0;
        for (var i = 0; i < steps.Count; i++)
        {
            if (IsPhase1Complete(steps[i]))
                done++;
        }

        return (int)Math.Round(Phase1Weight * (double)done / steps.Count);
    }

    /// <summary>
    /// Office + hand-in only. Both done is 100%; there is no result phase to withhold.
    /// </summary>
    private static int CalculateHandInPercent(IReadOnlyList<ApplicationWorkspaceListProgressSteps.Step> steps)
    {
        var done = 0;
        for (var i = 0; i < steps.Count; i++)
        {
            if (IsPhase1Complete(steps[i]))
                done++;
        }

        return (int)Math.Round(100d * done / steps.Count);
    }

    private static bool EndsAtHandIn(IReadOnlyList<ApplicationWorkspaceListProgressSteps.Step>? steps)
    {
        if (steps == null || steps.Count == 0)
            return false;

        var hasHandIn = false;
        for (var i = 0; i < steps.Count; i++)
        {
            if (string.Equals(
                    steps[i].Key,
                    ApplicationWorkspaceProgressTimeline.MigrationKey,
                    StringComparison.OrdinalIgnoreCase))
                return false;

            if (string.Equals(
                    steps[i].Key,
                    ApplicationMigrationSubmission.TimelineKey,
                    StringComparison.OrdinalIgnoreCase))
                hasHandIn = true;
        }

        return hasHandIn;
    }

    private static bool IsPhase1Complete(ApplicationWorkspaceListProgressSteps.Step step)
    {
        if (string.Equals(step.State, "done", StringComparison.OrdinalIgnoreCase))
            return true;

        return step.AsNumberReceived
            && string.Equals(
                step.Key,
                ApplicationWorkspaceProgressTimeline.MigrationKey,
                StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Phase 2 points (0–60): sum(coverage) / sum(expected) over produce-flag chips.
    /// When <paramref name="requiredChipKeys"/> is set (same as the green gate), only those
    /// keys score — invitation profiles omit visa. Otherwise every non-optional chip scores.
    /// No required expected (empty roster / 0/0 chips) → 0 Phase 2 points (not complete).
    /// </summary>
    public static int CalculatePhase2Points(
        IReadOnlyList<ApplicationWorkspaceIssuedResultListCoverage.Chip>? chips,
        IReadOnlyList<string>? requiredChipKeys = null)
    {
        if (chips == null || chips.Count == 0)
            return 0;

        var filterKeys = requiredChipKeys is { Count: > 0 };
        var issued = 0;
        var expected = 0;
        for (var i = 0; i < chips.Count; i++)
        {
            var chip = chips[i];
            if (chip.IsOptional)
                continue;
            if (filterKeys && !ContainsKey(requiredChipKeys!, chip.Key))
                continue;

            issued += Math.Max(0, chip.CoverageCount);
            expected += Math.Max(0, chip.ExpectedCount);
        }

        // 0/0 on required chips (no linked people) is incomplete — not a free 60 points.
        if (expected <= 0)
            return 0;

        return Math.Clamp((int)Math.Round(Phase2Weight * (double)issued / expected), 0, Phase2Weight);
    }

    private static bool ContainsKey(IReadOnlyList<string> keys, string key)
    {
        for (var i = 0; i < keys.Count; i++)
        {
            if (string.Equals(keys[i], key, StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }

    public static void ApplyTo(ApplicationProfileInstance application)
    {
        ArgumentNullException.ThrowIfNull(application);
        application.SetListViewCompletionPercentage(Calculate(application));
    }
}