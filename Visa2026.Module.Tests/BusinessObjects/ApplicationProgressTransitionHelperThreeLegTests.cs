using System;
using System.Collections.ObjectModel;
using Visa2026.Module.BusinessObjects;
using Xunit;

namespace Visa2026.Module.Tests.BusinessObjects;

public class ApplicationProfileInstanceProgressTransitionHelperThreeLegTests
{
    [Fact]
    public void ThreeLegProfile_AllowsFullMinistryChain()
    {
        var app = BuildThreeLegApplication();

        Assert.True(IsAllowedFirst(app, ApplicationProfileInstanceProgressLegCodes.ReviewStarted(1)));

        Assert.True(IsAllowed(app,
            ApplicationProfileInstanceProgressLegCodes.ReviewStarted(1),
            ApplicationProfileInstanceProgressLegCodes.ReviewApproved(1)));

        Assert.True(IsAllowed(app,
            ApplicationProfileInstanceProgressLegCodes.ReviewApproved(1),
            ApplicationProfileInstanceProgressLegCodes.ReviewApproved(2)));

        Assert.True(IsAllowed(app,
            ApplicationProfileInstanceProgressLegCodes.ReviewApproved(2),
            ApplicationProfileInstanceProgressLegCodes.ReviewApproved(3)));

        Assert.True(IsAllowed(app,
            ApplicationProfileInstanceProgressLegCodes.ReviewApproved(3),
            ApplicationProfileInstanceProgressStateCodes.SubmittedToMigration));

        Assert.False(IsAllowed(app,
            ApplicationProfileInstanceProgressLegCodes.ReviewApproved(3),
            ApplicationProfileInstanceProgressStateCodes.ProcessStarted));

        Assert.True(IsAllowed(app,
            ApplicationProfileInstanceProgressStateCodes.SubmittedToMigration,
            ApplicationProfileInstanceProgressStateCodes.ProcessStarted));
    }

    [Fact]
    public void ThreeLegProfile_HidesIssuedWhenTheTemplateTurnsThatStepOff()
    {
        var app = BuildThreeLegApplication();
        app.ApplicationProfile.ProgressStepVisibility = ApplicationProfileProgressStepVisibility.Normalize(
            app.ApplicationProfile,
            [
                new ApplicationProfileProgressStepVisibility.Step(
                    ApplicationProfileProgressStepVisibility.Issued,
                    false),
            ]);

        Assert.True(IsAllowed(app,
            ApplicationProfileInstanceProgressStateCodes.SubmittedToMigration,
            ApplicationProfileInstanceProgressStateCodes.ProcessStarted));
        Assert.False(IsAllowed(app,
            ApplicationProfileInstanceProgressStateCodes.ProcessStarted,
            ApplicationProfileInstanceProgressStateCodes.ProcessIssued));
        Assert.False(IsAllowed(app,
            ApplicationProfileInstanceProgressStateCodes.ProcessStarted,
            ApplicationProfileInstanceProgressStateCodes.ProcessRejected));
        Assert.False(IsAllowed(app,
            ApplicationProfileInstanceProgressStateCodes.ProcessStarted,
            ApplicationProfileInstanceProgressStateCodes.ProcessCancelled));
        Assert.True(IsAllowed(app,
            ApplicationProfileInstanceProgressStateCodes.SubmittedToMigration,
            ApplicationProfileInstanceProgressStateCodes.ProcessCancelled));
    }

    [Fact]
    public void DirectMigration_IssuanceChange_LeavesOfficeThenSubmittedThenIssued()
    {
        var app = BuildDirectApplication(ApplicationProfileActionFamily.Change);

        Assert.True(IsAllowedFirst(app, ApplicationProfileInstanceProgressLegCodes.ReviewStarted(1)));
        Assert.False(IsAllowedFirst(app, ApplicationProfileInstanceProgressStateCodes.SubmittedToMigration));
        Assert.False(IsAllowedFirst(app, ApplicationProfileInstanceProgressStateCodes.ProcessStarted));
        Assert.False(IsAllowedFirst(app, ApplicationProfileInstanceProgressStateCodes.ProcessIssued));

        Assert.True(IsAllowed(app,
            ApplicationProfileInstanceProgressLegCodes.ReviewStarted(1),
            ApplicationProfileInstanceProgressStateCodes.SubmittedToMigration));
        Assert.True(IsAllowed(app,
            ApplicationProfileInstanceProgressStateCodes.SubmittedToMigration,
            ApplicationProfileInstanceProgressStateCodes.ProcessIssued));
        Assert.False(IsAllowed(app,
            ApplicationProfileInstanceProgressStateCodes.SubmittedToMigration,
            ApplicationProfileInstanceProgressStateCodes.ProcessStarted));
        // Legacy mid-flight still allowed.
        Assert.True(IsAllowed(app,
            ApplicationProfileInstanceProgressStateCodes.ProcessStarted,
            ApplicationProfileInstanceProgressStateCodes.ProcessIssued));
        Assert.True(IsAllowed(app,
            ApplicationProfileInstanceProgressStateCodes.ProcessStarted,
            ApplicationProfileInstanceProgressStateCodes.ProcessRejected));
        Assert.True(IsAllowed(app,
            ApplicationProfileInstanceProgressStateCodes.ProcessStarted,
            ApplicationProfileInstanceProgressStateCodes.ProcessCancelled));

        Assert.Equal(
            ApplicationProfileInstanceProgressLegCodes.ReviewStarted(1),
            ApplicationProfileInstanceProgressRouteHelper.GetSuggestedNextStateAfterOfficePreparation(app));
    }

    [Fact]
    public void DirectCancellation_InvitationVisaWorkPermit_EndsWithIssuedCompletion()
    {
        var app = BuildDirectApplication(ApplicationProfileActionFamily.Cancellation);
        app.ApplicationProfile.ProgressStepVisibility = ApplicationProfileProgressStepVisibility.Normalize(
            app.ApplicationProfile,
            [
                new ApplicationProfileProgressStepVisibility.Step(
                    ApplicationProfileProgressStepVisibility.Issued,
                    true),
            ]);

        Assert.True(IsAllowed(app,
            ApplicationProfileInstanceProgressLegCodes.ReviewStarted(1),
            ApplicationProfileInstanceProgressStateCodes.SubmittedToMigration));
        Assert.True(IsAllowed(app,
            ApplicationProfileInstanceProgressStateCodes.SubmittedToMigration,
            ApplicationProfileInstanceProgressStateCodes.ProcessIssued));
        Assert.False(IsAllowed(app,
            ApplicationProfileInstanceProgressStateCodes.SubmittedToMigration,
            ApplicationProfileInstanceProgressStateCodes.ProcessStarted));
        Assert.False(ApplicationProfileInstanceProgressTransitionHelper.IsTerminalStateCode(
            ApplicationProfileInstanceProgressStateCodes.SubmittedToMigration,
            app));
    }

    [Fact]
    public void DirectChange_HiddenOutcomeSteps_HandInGoesToProcessStarted()
    {
        var app = BuildDirectApplication(ApplicationProfileActionFamily.Change);
        app.ApplicationProfile.ProduceInvitation = true;
        app.ApplicationProfile.ProduceVisa = true;
        app.ApplicationProfile.ProgressStepVisibility = ApplicationProfileProgressStepVisibility.Normalize(
            app.ApplicationProfile,
            [
                new ApplicationProfileProgressStepVisibility.Step(
                    ApplicationProfileProgressStepVisibility.AsNumber, true),
                new ApplicationProfileProgressStepVisibility.Step(
                    ApplicationProfileProgressStepVisibility.Issued, false),
                new ApplicationProfileProgressStepVisibility.Step(
                    ApplicationProfileProgressStepVisibility.Rejected, false),
                new ApplicationProfileProgressStepVisibility.Step(
                    ApplicationProfileProgressStepVisibility.Cancelled, false),
            ]);

        Assert.True(IsAllowed(app,
            ApplicationProfileInstanceProgressStateCodes.SubmittedToMigration,
            ApplicationProfileInstanceProgressStateCodes.ProcessStarted));
        Assert.False(IsAllowed(app,
            ApplicationProfileInstanceProgressStateCodes.SubmittedToMigration,
            ApplicationProfileInstanceProgressStateCodes.ProcessIssued));
    }

    [Fact]
    public void DirectMigration_Registration_IssuedOnly_StartsAtProcessIssued()
    {
        var app = BuildDirectApplication(ApplicationProfileActionFamily.Registration);
        ApplyIssuedOnlyVisibility(app.ApplicationProfile!);

        Assert.True(IsAllowedFirst(app, ApplicationProfileInstanceProgressStateCodes.ProcessIssued));
        Assert.False(IsAllowedFirst(app, ApplicationProfileInstanceProgressStateCodes.SubmittedToMigration));

        Assert.True(IsAllowed(app,
            ApplicationProfileInstanceProgressStateCodes.IsBeingPrepared,
            ApplicationProfileInstanceProgressStateCodes.ProcessIssued));

        Assert.True(ApplicationProfileInstanceProgressTransitionHelper.IsTerminalStateCode(
            ApplicationProfileInstanceProgressStateCodes.ProcessIssued,
            app));
        Assert.False(ApplicationProfileInstanceProgressTransitionHelper.IsTerminalStateCode(
            ApplicationProfileInstanceProgressStateCodes.SubmittedToMigration,
            app));
    }

    [Fact]
    public void DirectMigration_Registration_DefaultVisibility_SubmittedIsTerminal()
    {
        // Empty ProgressStepVisibility keeps route defaults (hand-in terminal; Issued off).
        var app = BuildDirectApplication(ApplicationProfileActionFamily.Registration);

        Assert.True(IsAllowed(app,
            ApplicationProfileInstanceProgressLegCodes.ReviewStarted(1),
            ApplicationProfileInstanceProgressStateCodes.SubmittedToMigration));
        Assert.False(IsAllowed(app,
            ApplicationProfileInstanceProgressStateCodes.SubmittedToMigration,
            ApplicationProfileInstanceProgressStateCodes.ProcessIssued));

        Assert.True(ApplicationProfileInstanceProgressTransitionHelper.IsTerminalStateCode(
            ApplicationProfileInstanceProgressStateCodes.SubmittedToMigration,
            app));
    }

    [Fact]
    public void ThreeLegProfile_AllowsRejectionFromPriorStep()
    {
        var app = BuildThreeLegApplication();

        Assert.True(IsAllowedFirst(app, ApplicationProfileInstanceProgressLegCodes.ReviewRejected(1)));

        Assert.True(IsAllowed(app,
            ApplicationProfileInstanceProgressLegCodes.ReviewStarted(1),
            ApplicationProfileInstanceProgressLegCodes.ReviewRejected(1)));

        Assert.True(IsAllowed(app,
            ApplicationProfileInstanceProgressLegCodes.ReviewApproved(1),
            ApplicationProfileInstanceProgressLegCodes.ReviewRejected(2)));
    }

    [Fact]
    public void ThreeLegProfile_BlocksPrepAsFirstStep()
    {
        var app = BuildThreeLegApplication();
        Assert.False(IsAllowedFirst(app, ApplicationProfileInstanceProgressStateCodes.IsBeingPrepared));
    }

    [Fact]
    public void ThreeLegProfile_BlocksLaterReviewStartedTransitions()
    {
        var app = BuildThreeLegApplication();

        Assert.False(IsAllowed(app,
            ApplicationProfileInstanceProgressLegCodes.ReviewApproved(1),
            ApplicationProfileInstanceProgressLegCodes.ReviewStarted(2)));
    }

    [Fact]
    public void SameDayNextStep_UsesExistingHistoryWhenCurrentIsNew()
    {
        var app = BuildThreeLegApplication();
        var existing = new ApplicationProfileInstanceProgress
        {
            ID = Guid.NewGuid(),
            ApplicationProfileInstance = app,
            State = new ApplicationState { Code = ApplicationProfileInstanceProgressLegCodes.ReviewStarted(1) },
            Date = DateTime.Today
        };
        app.ProgressHistory.Add(existing);

        var current = new ApplicationProfileInstanceProgress
        {
            ApplicationProfileInstance = app,
            State = new ApplicationState { Code = ApplicationProfileInstanceProgressLegCodes.ReviewApproved(1) },
            Date = DateTime.Today
        };
        app.ProgressHistory.Add(current);

        Assert.True(ApplicationProfileInstanceProgressTransitionHelper.TryValidateProgressStep(current, null, out var error));
        Assert.True(string.IsNullOrWhiteSpace(error));
    }

    [Fact]
    public void DateBeforePrevious_IsRejectedUnlessExceptional()
    {
        var app = BuildThreeLegApplication();
        var previous = new ApplicationProfileInstanceProgress
        {
            ID = Guid.NewGuid(),
            ApplicationProfileInstance = app,
            State = new ApplicationState { Code = ApplicationProfileInstanceProgressLegCodes.ReviewStarted(1) },
            Date = new DateTime(2023, 12, 18)
        };
        app.ProgressHistory.Add(previous);

        var current = new ApplicationProfileInstanceProgress
        {
            ApplicationProfileInstance = app,
            State = new ApplicationState { Code = ApplicationProfileInstanceProgressLegCodes.ReviewApproved(1) },
            Date = new DateTime(2023, 12, 17)
        };
        app.ProgressHistory.Add(current);

        Assert.False(ApplicationProfileInstanceProgressTransitionHelper.TryValidateProgressStep(current, null, out var error));
        Assert.False(string.IsNullOrWhiteSpace(error));
        Assert.DoesNotContain("ApplicationProfileInstanceProgress.DateCannotBeBeforePrevious", error, StringComparison.Ordinal);
        Assert.DoesNotContain("ApplicationProgress.DateCannotBeBeforePrevious", error, StringComparison.Ordinal);

        current.ExceptionalDate = true;
        Assert.True(ApplicationProfileInstanceProgressTransitionHelper.TryValidateProgressStep(current, null, out var okError));
        Assert.True(string.IsNullOrWhiteSpace(okError));
    }

    private static bool IsAllowedFirst(ApplicationProfileInstance app, string toState)
    {
        app.ProgressHistory = new ObservableCollection<ApplicationProfileInstanceProgress>();
        var current = new ApplicationProfileInstanceProgress
        {
            ApplicationProfileInstance = app,
            State = new ApplicationState { Code = toState },
            Date = DateTime.Today
        };
        return ApplicationProfileInstanceProgressTransitionHelper.TryValidateProgressStep(current, null, out _);
    }

    private static bool IsAllowed(ApplicationProfileInstance app, string fromState, string toState)
    {
        app.ProgressHistory = new ObservableCollection<ApplicationProfileInstanceProgress>
        {
            new()
            {
                ApplicationProfileInstance = app,
                State = new ApplicationState { Code = fromState },
                Date = DateTime.Today.AddDays(-1)
            }
        };

        var current = new ApplicationProfileInstanceProgress
        {
            ApplicationProfileInstance = app,
            State = new ApplicationState { Code = toState },
            Date = DateTime.Today
        };

        return ApplicationProfileInstanceProgressTransitionHelper.TryValidateProgressStep(current, null, out _);
    }

    private static ApplicationProfileInstance BuildDirectApplication(
        ApplicationProfileActionFamily actionFamily = ApplicationProfileActionFamily.Issuance) =>
        new()
        {
            ApplicationProfile = new ApplicationProfile
            {
                ProgressRoute = ApplicationProfileInstanceProgressRouteKind.DirectToMigrationService,
                ActionFamily = actionFamily,
                MigrationSlaDays = 2,
            },
            ProgressHistory = new ObservableCollection<ApplicationProfileInstanceProgress>(),
        };

    private static void ApplyIssuedOnlyVisibility(ApplicationProfile profile) =>
        profile.ProgressStepVisibility = ApplicationProfileProgressStepVisibility.Normalize(
            profile,
            [
                new ApplicationProfileProgressStepVisibility.Step(
                    ApplicationProfileProgressStepVisibility.Office, false),
                new ApplicationProfileProgressStepVisibility.Step(
                    ApplicationProfileProgressStepVisibility.Ministry, false),
                new ApplicationProfileProgressStepVisibility.Step(
                    ApplicationProfileProgressStepVisibility.Submission, false),
                new ApplicationProfileProgressStepVisibility.Step(
                    ApplicationProfileProgressStepVisibility.AsNumber, false),
                new ApplicationProfileProgressStepVisibility.Step(
                    ApplicationProfileProgressStepVisibility.Issued, true),
                new ApplicationProfileProgressStepVisibility.Step(
                    ApplicationProfileProgressStepVisibility.Rejected, false),
                new ApplicationProfileProgressStepVisibility.Step(
                    ApplicationProfileProgressStepVisibility.Cancelled, false),
            ]);

    private static ApplicationProfileInstance BuildThreeLegApplication()
    {
        var type = new ApplicationType
        {
            ApplicationProfileInstanceProgressRoute = ApplicationProfileInstanceProgressRouteKind.ViaMinistries,
            ShowApprovalLegProfile = true,
        };
        var profile = new ApprovalLegProfile
        {
            MinistryLegs =
            [
                new ApprovalLegProfileMinistryLeg { Sequence = 1, ApprovingMinistry = new ApprovingMinistry() },
                new ApprovalLegProfileMinistryLeg { Sequence = 2, ApprovingMinistry = new ApprovingMinistry() },
                new ApprovalLegProfileMinistryLeg { Sequence = 3, ApprovingMinistry = new ApprovingMinistry() }
            ]
        };

        return new ApplicationProfileInstance
        {
            ApplicationType = type,
            ApplicationProfile = new ApplicationProfile
            {
                MigrationSlaDays = 10,
                ProgressRoute = ApplicationProfileInstanceProgressRouteKind.ViaMinistries,
            },
            ApprovalLegProfile = profile,
            ProgressHistory = new ObservableCollection<ApplicationProfileInstanceProgress>()
        };
    }
}
