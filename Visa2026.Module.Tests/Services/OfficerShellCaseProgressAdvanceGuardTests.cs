using System;
using System.Collections.ObjectModel;
using Visa2026.Module.BusinessObjects;
using Visa2026.Module.Localization;
using Visa2026.Module.Services.OfficerShell;
using Xunit;

namespace Visa2026.Module.Tests.Services;

public class OfficerShellCaseProgressAdvanceGuardTests
{
    [Fact]
    public void HistoryLooksBroken_WhenLatestPointerExistsButNoRow_IsTrue()
    {
        var application = new ApplicationProfileInstance
        {
            LatestProgressId = Guid.NewGuid(),
            ProgressHistory = new ObservableCollection<ApplicationProfileInstanceProgress>(),
        };

        Assert.True(OfficerShellCaseProgressAdvanceGuard.HistoryLooksBroken(application, latest: null));
    }

    [Fact]
    public void HistoryLooksBroken_WhenPrimaryStateDenormalizedButNoRow_IsTrue()
    {
        var application = new ApplicationProfileInstance
        {
            LatestPrimaryStateCode = ApplicationProfileInstanceProgressLegCodes.ReviewStarted(1),
            ProgressHistory = new ObservableCollection<ApplicationProfileInstanceProgress>(),
        };

        Assert.True(OfficerShellCaseProgressAdvanceGuard.HistoryLooksBroken(application, latest: null));
    }

    [Fact]
    public void HistoryLooksBroken_FreshCaseWithNoProgress_IsFalse()
    {
        var application = new ApplicationProfileInstance
        {
            ProgressHistory = new ObservableCollection<ApplicationProfileInstanceProgress>(),
        };

        Assert.False(OfficerShellCaseProgressAdvanceGuard.HistoryLooksBroken(application, latest: null));
    }

    [Fact]
    public void HistoryLooksBroken_WhenLatestResolved_IsFalse()
    {
        var application = new ApplicationProfileInstance
        {
            LatestProgressId = Guid.NewGuid(),
        };
        var latest = new ApplicationProfileInstanceProgress
        {
            State = new ApplicationState { Code = ApplicationProfileInstanceProgressLegCodes.ReviewStarted(1) },
        };

        Assert.False(OfficerShellCaseProgressAdvanceGuard.HistoryLooksBroken(application, latest));
    }

    [Fact]
    public void IsAlreadyRecorded_WhenChosenMatchesLatest_IsTrue()
    {
        var latest = new ApplicationProfileInstanceProgress
        {
            State = new ApplicationState { Code = ApplicationProfileInstanceProgressLegCodes.ReviewApproved(1) },
        };

        Assert.True(OfficerShellCaseProgressAdvanceGuard.IsAlreadyRecorded(
            ApplicationProfileInstanceProgressLegCodes.ReviewApproved(1),
            latest));
    }

    [Fact]
    public void IsAlreadyRecorded_WhenChosenDiffers_IsFalse()
    {
        var latest = new ApplicationProfileInstanceProgress
        {
            State = new ApplicationState { Code = ApplicationProfileInstanceProgressLegCodes.ReviewStarted(1) },
        };

        Assert.False(OfficerShellCaseProgressAdvanceGuard.IsAlreadyRecorded(
            ApplicationProfileInstanceProgressLegCodes.ReviewApproved(1),
            latest));
    }

    [Fact]
    public void DescribeNotAllowed_WhenChosenMatchesLatest_AsksToRefresh()
    {
        var latest = new ApplicationProfileInstanceProgress
        {
            State = new ApplicationState { Code = ApplicationProfileInstanceProgressLegCodes.ReviewApproved(1) },
        };

        var message = OfficerShellCaseProgressAdvanceGuard.DescribeNotAllowed(
            ApplicationProfileInstanceProgressLegCodes.ReviewApproved(1),
            latest);

        Assert.Equal(
            VisaUiMessages.Get("ApplicationProfileInstance.Workspace.ProgressAlreadyRecorded"),
            message);
    }

    [Fact]
    public void DescribeNotAllowed_WhenChosenDiffers_UsesInvalidTransition()
    {
        var latest = new ApplicationProfileInstanceProgress
        {
            State = new ApplicationState { Code = ApplicationProfileInstanceProgressLegCodes.ReviewStarted(1) },
        };

        var message = OfficerShellCaseProgressAdvanceGuard.DescribeNotAllowed(
            ApplicationProfileInstanceProgressLegCodes.ReviewApproved(2),
            latest);

        Assert.Equal(
            VisaUiMessages.Format(
                "ApplicationProgress.InvalidTransition",
                ApplicationProfileInstanceProgressLegCodes.ReviewStarted(1),
                ApplicationProfileInstanceProgressLegCodes.ReviewApproved(2)),
            message);
    }

    [Fact]
    public void DescribeMissingState_IncludesCode()
    {
        var message = OfficerShellCaseProgressAdvanceGuard.DescribeMissingState("1_REVIEW_APPROVED");
        Assert.Contains("1_REVIEW_APPROVED", message, StringComparison.Ordinal);
        Assert.DoesNotContain("InvalidForRoute", message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void DescribeHistoryUnavailable_IsSpecificRefreshMessage()
    {
        var message = OfficerShellCaseProgressAdvanceGuard.DescribeHistoryUnavailable();
        Assert.Equal(
            VisaUiMessages.Get("ApplicationProfileInstance.Workspace.ProgressRefreshRequired"),
            message);
        Assert.DoesNotContain(
            VisaUiMessages.Get("ApplicationProgress.InvalidForRoute"),
            message,
            StringComparison.Ordinal);
    }
}