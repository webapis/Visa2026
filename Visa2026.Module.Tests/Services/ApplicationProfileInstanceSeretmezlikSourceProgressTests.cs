using Visa2026.Module.BusinessObjects;
using Visa2026.Module.Services;
using Visa2026.Module.Services.ApplicationWorkspace;
using Xunit;

namespace Visa2026.Module.Tests.Services;

public class ApplicationProfileInstanceSeretmezlikSourceProgressTests
{
    [Fact]
    public void ListSelectable_KeepsMinistryDecisionStepsWithNumberAndDate()
    {
        var source = new ApplicationProfileInstance();
        source.ProgressHistory.Add(Step(source, "1_REVIEW_STARTED", new DateTime(2026, 8, 6), "4/3023"));
        source.ProgressHistory.Add(Step(source, "2_REVIEW_APPROVED", new DateTime(2026, 8, 10), "7/3146"));
        source.ProgressHistory.Add(Step(source, "3_REVIEW_REJECTED", new DateTime(2026, 9, 1), "7/3200"));
        source.ProgressHistory.Add(Step(source, "2_REVIEW_APPROVED", new DateTime(2026, 9, 22), "7/3722"));
        source.ProgressHistory.Add(Step(source, "2_REVIEW_APPROVED", new DateTime(2026, 9, 23), null));
        source.ProgressHistory.Add(Step(source, "PROCESS_STARTED", new DateTime(2026, 9, 26), "AS00235171"));

        var steps = ApplicationProfileInstanceSeretmezlikSourceProgress.ListSelectable(source);

        Assert.Equal(3, steps.Count);
        Assert.Equal("7/3146", steps[0].ResultNumber);
        Assert.Equal("7/3200", steps[1].ResultNumber);
        Assert.Equal("7/3722", steps[2].ResultNumber);
    }

    [Fact]
    public void FormatLabel_ShowsMinistryDateAndResultNumber()
    {
        var source = new ApplicationProfileInstance();
        source.ApprovalLegSnapshots.Add(new ApplicationProfileInstanceApprovalLegSnapshot
        {
            Sequence = 2,
            MinistryShortName = "Energetika",
        });
        var step = Step(source, "2_REVIEW_APPROVED", new DateTime(2026, 9, 22), "7/3722");

        Assert.Equal(
            "Energetika · 22.09.2026 · 7/3722",
            ApplicationProfileInstanceSeretmezlikSourceProgress.FormatLabel(step));
    }

    [Fact]
    public void Resolve_ReadsTheChosenStepAndIgnoresTheSourceCaseNumber()
    {
        var source = new ApplicationProfileInstance
        {
            ID = Guid.NewGuid(),
            FullApplicationNumber = "4/-1409",
            ApplicationDate = new DateTime(2026, 6, 4),
        };
        var step = Step(source, "2_REVIEW_APPROVED", new DateTime(2026, 9, 22), "7/3722");
        step.ID = Guid.NewGuid();
        source.ProgressHistory.Add(step);

        var seretmezlik = new ApplicationProfileInstance
        {
            TargetApplicationProfileInstance = source,
            TargetApplicationProfileInstanceId = source.ID,
            TargetApplicationProfileInstanceProgress = step,
            TargetApplicationProfileInstanceProgressId = step.ID,
        };

        var resolved = ApplicationProfileInstanceSeretmezlikSourceProgress.Resolve(seretmezlik, objectSpace: null);

        Assert.Same(step, resolved);
        Assert.Equal("7/3722", seretmezlik.TargetApplicationNumber);
        Assert.Equal("22.09.2026", seretmezlik.TargetApplicationDateText);
    }

    [Fact]
    public void Build_Seretmezlik_ShowsRequiredSourceProcessDropdown()
    {
        var profile = new ApplicationProfile { RequireTargetApplicationProfileInstance = true };
        var source = new ApplicationProfileInstance { ID = Guid.NewGuid() };
        source.ApprovalLegSnapshots.Add(new ApplicationProfileInstanceApprovalLegSnapshot
        {
            Sequence = 2,
            MinistryShortName = "Energetika",
        });
        var step = Step(source, "2_REVIEW_APPROVED", new DateTime(2026, 9, 22), "7/3722");
        step.ID = Guid.NewGuid();
        source.ProgressHistory.Add(step);
        var application = new ApplicationProfileInstance
        {
            ApplicationProfile = profile,
            TargetApplicationProfileInstance = source,
            TargetApplicationProfileInstanceId = source.ID,
            TargetApplicationProfileInstanceProgress = step,
            TargetApplicationProfileInstanceProgressId = step.ID,
        };

        var fields = ApplicationWorkspaceCaseHeaderFieldsHelper.Build(application, profile, null);
        var process = Assert.Single(
            fields,
            field => field.Key == ApplicationWorkspaceCaseHeaderFieldsHelper.TargetApplicationProfileInstanceProgress);

        Assert.Equal(ApplicationWorkspaceCaseHeaderFieldKind.Lookup, process.Kind);
        Assert.Equal("Energetika · 22.09.2026 · 7/3722", process.DisplayValue);
        Assert.Contains(process.Options, option => option.Id == step.ID);
        Assert.Equal(ApplicationWorkspaceCaseSummaryFillState.Officer, process.FillState);

        var empty = ApplicationWorkspaceCaseHeaderFieldsHelper.Build(
            new ApplicationProfileInstance { ApplicationProfile = profile },
            profile,
            null);
        var missing = ApplicationWorkspaceCaseSummaryCompletenessGate.MissingRequiredFields(empty);
        Assert.Contains(
            missing,
            field => field.Key == ApplicationWorkspaceCaseHeaderFieldsHelper.TargetApplicationProfileInstanceProgress);
    }

    private static ApplicationProfileInstanceProgress Step(
        ApplicationProfileInstance source,
        string stateCode,
        DateTime date,
        string? resultNumber) =>
        new()
        {
            ApplicationProfileInstance = source,
            State = new ApplicationState { Code = stateCode },
            Date = date,
            ResultNumber = resultNumber,
        };
}
