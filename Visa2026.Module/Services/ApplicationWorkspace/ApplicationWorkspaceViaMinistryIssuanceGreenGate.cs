using System;
using System.Collections.Generic;
using Visa2026.Module.BusinessObjects;

namespace Visa2026.Module.Services.ApplicationWorkspace;

/// <summary>
/// ListView row green once the CO / AS step is saved (<c>PROCESS_STARTED</c>) and the
/// documents the profile wizard is configured to produce are fully issued.
/// Which chips count comes from Produce invitation, work permit, visa, border zone, and
/// work-permit location. A profile that produces an invitation ignores Issued visa.
/// The same rule covers via-ministry invitation applications and direct change invitation.
/// <c>extend_visa_wp</c> is also green when the visa-issue counter has reached 0 while visas
/// are still missing. That counter and the Wiza pill stay amber; only the list row changes.
/// CO belgisi alyndy stays yellow until those chips are N/N.
/// </summary>
public static class ApplicationWorkspaceViaMinistryIssuanceGreenGate
{
    /// <summary>
    /// True when the row should use <see cref="ApplicationProfileInstanceProgressStateCodes.ProcessIssued"/> green.
    /// </summary>
    public static bool IsGreen(
        ApplicationProfileInstance? application,
        string? latestPrimaryStateCode)
    {
        if (application == null)
            return false;

        if (!string.Equals(
                latestPrimaryStateCode?.Trim(),
                ApplicationProfileInstanceProgressStateCodes.ProcessStarted,
                StringComparison.OrdinalIgnoreCase))
            return false;

        var required = RequiredChipKeys(application);
        if (required.Count == 0)
            return false;

        if (AllRequiredChipsComplete(application, required))
            return true;

        return ExtendVisaWorkPermitWindowExpired(application);
    }

    /// <summary>
    /// Wiza we Iş Rugsatnamasyny Uzaltmak has no Resmileşdirildi step. The list treats the
    /// case as finished when every work permit is in and the visa window has reached 0,
    /// even if visas are still missing.
    /// </summary>
    private static bool ExtendVisaWorkPermitWindowExpired(ApplicationProfileInstance application)
    {
        if (!VisaIssueWindowCalculator.Applies(application.ApplicationProfile?.Code))
            return false;

        if (application.ListViewVisaIssueWindow is not { Days: 0, RecolorVisaChip: true })
            return false;

        return IsChipComplete(
            application.ListViewResultCoverageChips,
            ApplicationWorkspaceIssuedRecordsCatalog.WorkPermit);
    }

    private static bool AllRequiredChipsComplete(
        ApplicationProfileInstance application,
        IReadOnlyList<string> required)
    {
        var chips = application.ListViewResultCoverageChips;
        foreach (var key in required)
        {
            if (!IsChipComplete(chips, key))
                return false;
        }

        return true;
    }

    /// <summary>
    /// Result chip keys that must be N/N for green. Visa is omitted whenever Invitation is required.
    /// </summary>
    public static IReadOnlyList<string> RequiredChipKeys(ApplicationProfileInstance? application)
    {
        if (application == null)
            return Array.Empty<string>();

        var invitation = ApplicationProfileConfigurationResolver.CanIssueInvitation(application);
        var workPermit = ApplicationProfileConfigurationResolver.CanIssueWorkPermit(application);
        var visa = ApplicationProfileConfigurationResolver.CanIssueVisa(application);
        var borderZone = ApplicationProfileConfigurationResolver.CanIssueBorderZone(application);
        var locationGrant = ApplicationProfileConfigurationResolver.CanIssueWorkPermitLocationGrant(application);

        if (invitation && workPermit)
        {
            return
            [
                ApplicationWorkspaceIssuedRecordsCatalog.Invitation,
                ApplicationWorkspaceIssuedRecordsCatalog.WorkPermit,
            ];
        }

        if (invitation)
            return [ApplicationWorkspaceIssuedRecordsCatalog.Invitation];

        if (visa && workPermit)
        {
            return
            [
                ApplicationWorkspaceIssuedRecordsCatalog.IssuedVisa,
                ApplicationWorkspaceIssuedRecordsCatalog.WorkPermit,
            ];
        }

        if (visa)
            return [ApplicationWorkspaceIssuedRecordsCatalog.IssuedVisa];

        if (workPermit)
            return [ApplicationWorkspaceIssuedRecordsCatalog.WorkPermit];

        if (borderZone)
            return [ApplicationWorkspaceIssuedRecordsCatalog.BorderZone];

        if (locationGrant)
            return [ApplicationWorkspaceIssuedRecordsCatalog.WorkPermitLocationGrant];

        return Array.Empty<string>();
    }

    private static bool IsChipComplete(
        IReadOnlyList<ApplicationWorkspaceIssuedResultListCoverage.Chip> chips,
        string key)
    {
        foreach (var chip in chips)
        {
            if (!string.Equals(chip.Key, key, StringComparison.OrdinalIgnoreCase))
                continue;

            return chip.ExpectedCount > 0 && chip.CoverageCount >= chip.ExpectedCount;
        }

        return false;
    }
}