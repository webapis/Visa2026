using System;
using System.Collections.ObjectModel;
using System.Globalization;
using Visa2026.Module.Appearance;
using Visa2026.Module.BusinessObjects;
using Visa2026.Module.Services.ApplicationWorkspace;
using Xunit;

namespace Visa2026.Module.Tests.BusinessObjects;

/// <summary>
/// Locks <see cref="docs/APPLICATION_PROFILE_LISTVIEW_PROGRESS_COLORS.md"/> palette + last-approval label.
/// </summary>
public class ApplicationProfileListViewProgressColorsTests
{
    [Theory]
    [InlineData(ApplicationProfileInstanceProgressStateCodes.IsBeingPrepared, "#FEDEAF", "#7c4a03")]
    [InlineData(ApplicationProfileInstanceProgressStateCodes.Review1Started, "#3FE0D0", "#134e4a")]
    [InlineData(ApplicationProfileInstanceProgressLegCodes.LastApprovalCompleteListAppearance, "#4169E2", "#ffffff")]
    [InlineData(ApplicationProfileInstanceProgressStateCodes.SubmittedToMigration, "#FFF59D", "#854d0e")]
    [InlineData(ApplicationProfileInstanceProgressStateCodes.ProcessStarted, "#FED700", "#1a1a1a")]
    [InlineData(ApplicationProfileInstanceProgressStateCodes.ProcessIssued, "#86efac", "#15803d")]
    [InlineData(ApplicationProfileInstanceProgressStateCodes.ProcessRejected, "#fca5a5", "#b91c1c")]
    [InlineData(ApplicationProfileInstanceProgressStateCodes.Review1Rejected, "#fca5a5", "#b91c1c")]
    [InlineData(ApplicationProfileInstanceProgressStateCodes.ProcessCancelled, "#fecaca", "#991b1b")]
    public void Registry_matches_listview_progress_color_strategy(string code, string background, string text)
    {
        Assert.True(BoStateAppearanceColors.TryGet(code, out var appearance));
        Assert.Equal(background, appearance.CssBackgroundHex, ignoreCase: true);
        Assert.Equal(text, appearance.CssTextHex, ignoreCase: true);
    }

    [Fact]
    public void Yellow_pair_keeps_submitted_lighter_than_as_co()
    {
        Assert.True(BoStateAppearanceColors.TryGet(
            ApplicationProfileInstanceProgressStateCodes.SubmittedToMigration, out var submitted));
        Assert.True(BoStateAppearanceColors.TryGet(
            ApplicationProfileInstanceProgressStateCodes.ProcessStarted, out var asCo));

        Assert.Equal("#FFF59D", submitted.CssBackgroundHex, ignoreCase: true);
        Assert.Equal("#FED700", asCo.CssBackgroundHex, ignoreCase: true);
        Assert.False(string.Equals(submitted.CssBackgroundHex, asCo.CssBackgroundHex, StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void IsLastApprovalLegComplete_only_for_final_leg()
    {
        Assert.True(ApplicationProfileInstanceProgressLegCodes.IsLastApprovalLegComplete("2_REVIEW_APPROVED", 2));
        Assert.False(ApplicationProfileInstanceProgressLegCodes.IsLastApprovalLegComplete("1_REVIEW_APPROVED", 2));
        Assert.True(ApplicationProfileInstanceProgressLegCodes.IsLastApprovalLegComplete("1_REVIEW_APPROVED", 1));
        Assert.False(ApplicationProfileInstanceProgressLegCodes.IsLastApprovalLegComplete("2_REVIEW_STARTED", 2));
    }

    [Fact]
    public void Resolve_uses_last_approval_appearance_and_ministrlikden_cykan_label()
    {
        var previous = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("tk-TM");

            var app = new ApplicationProfileInstance
            {
                ApplicationProfile = new ApplicationProfile
                {
                    ProgressRoute = ApplicationProfileInstanceProgressRouteKind.ViaMinistries,
                },
                ApprovalLegSnapshots = new ObservableCollection<ApplicationProfileInstanceApprovalLegSnapshot>
                {
                    new() { MinistryShortName = "Energetika", Sequence = 1 },
                    new() { MinistryShortName = "Türkmengaz", Sequence = 2 },
                },
                ProgressHistory = new ObservableCollection<ApplicationProfileInstanceProgress>
                {
                    new()
                    {
                        Date = DateTime.Today,
                        State = new ApplicationState
                        {
                            Code = ApplicationProfileInstanceProgressLegCodes.ReviewApproved(2),
                            NameTm = "Ylalaşykdan çykdy",
                        },
                    },
                },
            };

            var state = ApplicationListViewDisplayState.Resolve(app);

            Assert.Equal(
                ApplicationProfileInstanceProgressLegCodes.LastApprovalCompleteListAppearance,
                state.ListRowAppearanceStateCode);
            Assert.Contains("LAST_APPROVAL_COMPLETE", state.ListRowCssClass, StringComparison.OrdinalIgnoreCase);
            Assert.Equal("Ministrlikden çykan", state.CurrentState);
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }
    }

    [Fact]
    public void Resolve_keeps_intermediate_approval_teal_appearance()
    {
        var app = new ApplicationProfileInstance
        {
            ApplicationProfile = new ApplicationProfile
            {
                ProgressRoute = ApplicationProfileInstanceProgressRouteKind.ViaMinistries,
            },
            ApprovalLegSnapshots = new ObservableCollection<ApplicationProfileInstanceApprovalLegSnapshot>
            {
                new() { MinistryShortName = "Energetika", Sequence = 1 },
                new() { MinistryShortName = "Türkmengaz", Sequence = 2 },
            },
            ProgressHistory = new ObservableCollection<ApplicationProfileInstanceProgress>
            {
                new()
                {
                    Date = DateTime.Today,
                    State = new ApplicationState
                    {
                        Code = ApplicationProfileInstanceProgressLegCodes.ReviewApproved(1),
                        NameTm = "Ylalaşykdan çykdy",
                    },
                },
            },
        };

        var state = ApplicationListViewDisplayState.Resolve(app);

        Assert.Equal(
            ApplicationProfileInstanceProgressLegCodes.ReviewApproved(1),
            state.ListRowAppearanceStateCode);
        Assert.DoesNotContain("LAST_APPROVAL_COMPLETE", state.ListRowCssClass, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Resolve_seretmezlik_hand_in_is_green()
    {
        var app = new ApplicationProfileInstance
        {
            ApplicationProfile = new ApplicationProfile
            {
                Code = "seretmezlik",
                ProgressRoute = ApplicationProfileInstanceProgressRouteKind.DirectToMigrationService,
                ActionFamily = ApplicationProfileActionFamily.Cancellation,
                RequireSubmitToOrganization = true,
                RequireTargetApplicationProfileInstance = true,
                ProgressStepVisibility =
                    "[{\"Key\":\"office\",\"Visible\":false},{\"Key\":\"ministry\",\"Visible\":false},{\"Key\":\"migration-submitted\",\"Visible\":true},{\"Key\":\"migration\",\"Visible\":false},{\"Key\":\"process-issued\",\"Visible\":false},{\"Key\":\"process-rejected\",\"Visible\":false},{\"Key\":\"process-cancelled\",\"Visible\":false}]",
            },
            ProgressHistory = new ObservableCollection<ApplicationProfileInstanceProgress>
            {
                new()
                {
                    Date = new DateTime(2026, 11, 17),
                    State = new ApplicationState
                    {
                        Code = ApplicationProfileInstanceProgressStateCodes.SubmittedToMigration,
                    },
                },
            },
        };

        var state = ApplicationListViewDisplayState.Resolve(app);

        Assert.Equal(
            ApplicationProfileInstanceProgressStateCodes.SubmittedToMigration,
            state.PrimaryStateCode);
        Assert.Equal(
            ApplicationProfileInstanceProgressStateCodes.ProcessIssued,
            state.ListRowAppearanceStateCode);
        Assert.Contains("PROCESS_ISSUED", state.ListRowCssClass, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Resolve_registration_issued_is_green()
    {
        var app = new ApplicationProfileInstance
        {
            ApplicationProfile = new ApplicationProfile
            {
                Code = "check_in_from_abroad",
                ProgressRoute = ApplicationProfileInstanceProgressRouteKind.DirectToMigrationService,
                ActionFamily = ApplicationProfileActionFamily.Registration,
                ProgressStepVisibility =
                    "[{\"Key\":\"office\",\"Visible\":false},{\"Key\":\"ministry\",\"Visible\":false},{\"Key\":\"migration-submitted\",\"Visible\":false},{\"Key\":\"migration\",\"Visible\":false},{\"Key\":\"process-issued\",\"Visible\":true},{\"Key\":\"process-rejected\",\"Visible\":false},{\"Key\":\"process-cancelled\",\"Visible\":false}]",
            },
            ProgressHistory = new ObservableCollection<ApplicationProfileInstanceProgress>
            {
                new()
                {
                    Date = new DateTime(2026, 12, 14),
                    State = new ApplicationState
                    {
                        Code = ApplicationProfileInstanceProgressStateCodes.ProcessIssued,
                    },
                },
            },
        };

        var state = ApplicationListViewDisplayState.Resolve(app);

        Assert.Equal(
            ApplicationProfileInstanceProgressStateCodes.ProcessIssued,
            state.PrimaryStateCode);
        Assert.Equal(
            ApplicationProfileInstanceProgressStateCodes.ProcessIssued,
            state.ListRowAppearanceStateCode);
        Assert.Contains("PROCESS_ISSUED", state.ListRowCssClass, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Resolve_submitted_stays_yellow_when_a_later_step_is_still_visible()
    {
        var app = new ApplicationProfileInstance
        {
            ApplicationProfile = new ApplicationProfile
            {
                Code = "cancel_visa",
                ProgressRoute = ApplicationProfileInstanceProgressRouteKind.DirectToMigrationService,
                ActionFamily = ApplicationProfileActionFamily.Cancellation,
                ProgressStepVisibility =
                    "[{\"Key\":\"office\",\"Visible\":true},{\"Key\":\"ministry\",\"Visible\":false},{\"Key\":\"migration-submitted\",\"Visible\":true},{\"Key\":\"migration\",\"Visible\":false},{\"Key\":\"process-issued\",\"Visible\":true},{\"Key\":\"process-rejected\",\"Visible\":false},{\"Key\":\"process-cancelled\",\"Visible\":false}]",
            },
            ProgressHistory = new ObservableCollection<ApplicationProfileInstanceProgress>
            {
                new()
                {
                    Date = new DateTime(2026, 11, 17),
                    State = new ApplicationState
                    {
                        Code = ApplicationProfileInstanceProgressStateCodes.SubmittedToMigration,
                    },
                },
            },
        };

        var state = ApplicationListViewDisplayState.Resolve(app);

        Assert.Equal(
            ApplicationProfileInstanceProgressStateCodes.SubmittedToMigration,
            state.ListRowAppearanceStateCode);
    }

    [Fact]
    public void Resolve_change_invitation_at_as_number_stays_yellow_until_the_invitation_is_issued()
    {
        var app = ChangeInvitation(ApplicationProfileInstanceProgressStateCodes.ProcessStarted);
        app.SetListViewResultCoverage(
        [
            new ApplicationWorkspaceIssuedResultListCoverage.Chip(
                ApplicationWorkspaceIssuedRecordsCatalog.Invitation,
                "Invitation",
                0,
                1,
                false),
        ]);

        var state = ApplicationListViewDisplayState.Resolve(app);

        Assert.Equal(
            ApplicationProfileInstanceProgressStateCodes.ProcessStarted,
            state.PrimaryStateCode);
        Assert.Equal(
            ApplicationProfileInstanceProgressStateCodes.ProcessStarted,
            state.ListRowAppearanceStateCode);
        Assert.False(ApplicationProfileInstanceCompletionPercentage.IsProcessComplete(app));
    }

    [Fact]
    public void Resolve_change_invitation_turns_green_when_the_invitation_is_issued()
    {
        var app = ChangeInvitation(ApplicationProfileInstanceProgressStateCodes.ProcessStarted);
        app.SetListViewResultCoverage(
        [
            new ApplicationWorkspaceIssuedResultListCoverage.Chip(
                ApplicationWorkspaceIssuedRecordsCatalog.Invitation,
                "Invitation",
                1,
                1,
                false),
        ]);

        var state = ApplicationListViewDisplayState.Resolve(app);

        Assert.Equal(
            ApplicationProfileInstanceProgressStateCodes.ProcessStarted,
            state.PrimaryStateCode);
        Assert.Equal(
            ApplicationProfileInstanceProgressStateCodes.ProcessIssued,
            state.ListRowAppearanceStateCode);
        Assert.Contains("PROCESS_ISSUED", state.ListRowCssClass, StringComparison.OrdinalIgnoreCase);
        Assert.True(ApplicationProfileInstanceCompletionPercentage.IsProcessComplete(app));
    }

    [Fact]
    public void Resolve_change_invitation_stays_yellow_before_the_as_number()
    {
        var app = ChangeInvitation(ApplicationProfileInstanceProgressStateCodes.SubmittedToMigration);

        var state = ApplicationListViewDisplayState.Resolve(app);

        Assert.Equal(
            ApplicationProfileInstanceProgressStateCodes.SubmittedToMigration,
            state.ListRowAppearanceStateCode);
    }

    private static ApplicationProfileInstance ChangeInvitation(string latestStateCode)
    {
        var profile = new ApplicationProfile
        {
            Code = "change_invitation",
            ProgressRoute = ApplicationProfileInstanceProgressRouteKind.DirectToMigrationService,
            ActionFamily = ApplicationProfileActionFamily.Change,
            ProduceInvitation = true,
        };
        profile.ProgressStepVisibility = ApplicationProfileProgressStepVisibility.Normalize(
            profile,
            [
                new ApplicationProfileProgressStepVisibility.Step(
                    ApplicationProfileProgressStepVisibility.Office, true),
                new ApplicationProfileProgressStepVisibility.Step(
                    ApplicationProfileProgressStepVisibility.Ministry, false),
                new ApplicationProfileProgressStepVisibility.Step(
                    ApplicationProfileProgressStepVisibility.Submission, true),
                new ApplicationProfileProgressStepVisibility.Step(
                    ApplicationProfileProgressStepVisibility.AsNumber, true),
                new ApplicationProfileProgressStepVisibility.Step(
                    ApplicationProfileProgressStepVisibility.Issued, false),
                new ApplicationProfileProgressStepVisibility.Step(
                    ApplicationProfileProgressStepVisibility.Rejected, false),
                new ApplicationProfileProgressStepVisibility.Step(
                    ApplicationProfileProgressStepVisibility.Cancelled, false),
            ]);

        return new ApplicationProfileInstance
        {
            ApplicationProfile = profile,
            LatestPrimaryStateCode = latestStateCode,
            ProgressHistory = new ObservableCollection<ApplicationProfileInstanceProgress>
            {
                new()
                {
                    Date = new DateTime(2026, 12, 1),
                    State = new ApplicationState { Code = latestStateCode },
                },
            },
        };
    }
}