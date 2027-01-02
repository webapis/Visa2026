using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using Visa2026.Module.BusinessObjects;
using Visa2026.Module.Services.TemplateAuthoring;
using Visa2026.Module.Services.WordReports;
using Xunit;

namespace Visa2026.Module.Tests.Services;

public class ApplicationProfileInstanceTemplateCompletenessTests
{
    [Fact]
    public void Default_profile_expects_word_and_excel_lists()
    {
        var profile = Profile("case");
        var app = App(profile);

        var result = ApplicationProfileInstanceTemplateCompleteness.Evaluate(app, Array.Empty<ApplicationProfileTemplate>());

        Assert.Equal(0, result.Created);
        Assert.Equal(2, result.Expected);
        Assert.Equal("0/2 · 0%", result.Display);
        Assert.Equal(ApplicationProfileInstanceTemplateCompleteness.ToneNone, result.Tone);
    }

    [Fact]
    public void Included_shared_prompts_add_to_expected()
    {
        var profile = Profile("case");
        var templates = new[]
        {
            Shared("Borcnama"),
            Shared("Sahsy kagyz"),
        };
        var app = App(profile, templates);

        var result = ApplicationProfileInstanceTemplateCompleteness.Evaluate(app, templates);

        Assert.Equal(2, result.Created);
        Assert.Equal(4, result.Expected);
        Assert.Equal("2/4 · 50%", result.Display);
        Assert.Equal(ApplicationProfileInstanceTemplateCompleteness.ToneIncomplete, result.Tone);
    }

    [Fact]
    public void Shared_counts_only_when_included()
    {
        var profile = Profile("case");
        var app = App(profile);

        var result = ApplicationProfileInstanceTemplateCompleteness.Evaluate(
            app,
            Array.Empty<ApplicationProfileTemplate>());

        Assert.Equal(2, result.Expected);
    }

    [Fact]
    public void Employee_invitation_expects_clonable_slots()
    {
        var profile = Profile(EmployeeInvitationLetterPrompt.ProfileCode);
        var app = App(profile);

        var result = ApplicationProfileInstanceTemplateCompleteness.Evaluate(
            app,
            Array.Empty<ApplicationProfileTemplate>());

        Assert.Equal(3, result.Expected);
        Assert.Equal("0/3 · 0%", result.Display);
    }

    [Fact]
    public void Clonable_library_row_does_not_count_as_created()
    {
        var profile = Profile(EmployeeInvitationLetterPrompt.ProfileCode);
        var library = Template("Letter", ApplicationProfileTemplateCatalogScope.Clonable);
        var app = App(profile, library);

        var result = ApplicationProfileInstanceTemplateCompleteness.Evaluate(app, new[] { library });

        Assert.Equal(0, result.Created);
        Assert.Equal(3, result.Expected);
    }

    [Fact]
    public void Clone_saved_on_the_case_counts()
    {
        var profile = Profile(EmployeeInvitationLetterPrompt.ProfileCode);
        var clone = Template("Letter clone", ApplicationProfileTemplateCatalogScope.ProfileSpecific);
        var app = App(profile, clone);

        var result = ApplicationProfileInstanceTemplateCompleteness.Evaluate(app, new[] { clone });

        Assert.Equal(1, result.Created);
        Assert.Equal(3, result.Expected);
        Assert.Equal("1/3 · 33%", result.Display);
    }

    [Fact]
    public void Two_word_lists_count_as_two()
    {
        var profile = Profile("case");
        var first = Template("Word list A", ApplicationProfileTemplateCatalogScope.ProfileSpecific);
        var second = Template("Word list B", ApplicationProfileTemplateCatalogScope.ProfileSpecific);
        var app = App(profile, first, second);

        var result = ApplicationProfileInstanceTemplateCompleteness.Evaluate(app, new[] { first, second });

        Assert.Equal(2, result.Created);
        Assert.Equal(2, result.Expected);
        Assert.Equal(ApplicationProfileInstanceTemplateCompleteness.ToneComplete, result.Tone);
    }

    [Fact]
    public void Extra_files_may_exceed_one_hundred_percent()
    {
        var profile = Profile("case");
        var templates = new[]
        {
            Template("A", ApplicationProfileTemplateCatalogScope.ProfileSpecific),
            Template("B", ApplicationProfileTemplateCatalogScope.ProfileSpecific),
            Template("C", ApplicationProfileTemplateCatalogScope.ProfileSpecific),
        };
        var app = App(profile, templates);

        var result = ApplicationProfileInstanceTemplateCompleteness.Evaluate(app, templates);

        Assert.Equal(3, result.Created);
        Assert.Equal(2, result.Expected);
        Assert.Equal("3/2 · 150%", result.Display);
        Assert.Equal(ApplicationProfileInstanceTemplateCompleteness.ToneOver, result.Tone);
    }

    [Fact]
    public void Recycled_templates_do_not_count()
    {
        var profile = Profile("case");
        var live = Template("Live", ApplicationProfileTemplateCatalogScope.ProfileSpecific);
        var recycled = Template("Recycled", ApplicationProfileTemplateCatalogScope.ProfileSpecific);
        recycled.RecycledAtUtc = DateTime.UtcNow;
        var app = App(profile, live, recycled);

        var result = ApplicationProfileInstanceTemplateCompleteness.Evaluate(app, new[] { live, recycled });

        Assert.Equal(1, result.Created);
    }

    [Fact]
    public void Inactive_user_template_does_not_count()
    {
        var profile = Profile("case");
        var live = Template("Live", ApplicationProfileTemplateCatalogScope.ProfileSpecific);
        var app = App(profile, live);
        var active = new Dictionary<string, IReadOnlyList<UserReportTemplate>>(StringComparer.OrdinalIgnoreCase);

        var result = ApplicationProfileInstanceTemplateCompleteness.Evaluate(app, new[] { live }, active);

        Assert.Equal(0, result.Created);
        Assert.Equal(2, result.Expected);
    }

    [Fact]
    public void Active_user_template_counts()
    {
        var profile = Profile("case");
        var live = Template("Live", ApplicationProfileTemplateCatalogScope.ProfileSpecific);
        var app = App(profile, live);
        var active = new Dictionary<string, IReadOnlyList<UserReportTemplate>>(StringComparer.OrdinalIgnoreCase)
        {
            ["Live"] = new[]
            {
                new UserReportTemplate
                {
                    TemplateName = "Live",
                    IsActive = true,
                    TemplateOutputFormat = TemplateOutputFormat.Word,
                },
            },
        };

        var result = ApplicationProfileInstanceTemplateCompleteness.Evaluate(app, new[] { live }, active);

        Assert.Equal(1, result.Created);
    }

    [Fact]
    public void Seretmezlik_counts_only_the_matching_visibility()
    {
        var invitation = new ApplicationProfile { ID = Guid.NewGuid(), Name = "Çakylyk" };
        var visa = new ApplicationProfile { ID = Guid.NewGuid(), Name = "Wiza" };
        var seretmezlik = Profile("seretmezlik");
        seretmezlik.RequireTargetApplicationProfileInstance = true;
        var gurlusyk = new ApprovingMinistry { ID = Guid.NewGuid(), ShortNameTm = "Gurluşyk" };
        var energetika = new ApprovingMinistry { ID = Guid.NewGuid(), ShortNameTm = "Energetika" };

        var matching = Template("Match", ApplicationProfileTemplateCatalogScope.ProfileSpecific);
        matching.ApplicableTargetApplicationProfileId = invitation.ID;
        matching.ApplicableContractorMinistry = "DEME";
        matching.ApplicableSubmitToApprovingMinistry = gurlusyk;
        matching.ApplicableSubmitToApprovingMinistryId = gurlusyk.ID;

        var otherGurama = Template("Other", ApplicationProfileTemplateCatalogScope.ProfileSpecific);
        otherGurama.ApplicableTargetApplicationProfileId = invitation.ID;
        otherGurama.ApplicableContractorMinistry = "DEME";
        otherGurama.ApplicableSubmitToApprovingMinistry = energetika;
        otherGurama.ApplicableSubmitToApprovingMinistryId = energetika.ID;

        var app = App(seretmezlik, matching, otherGurama);
        app.TargetApplicationProfileInstance = new ApplicationProfileInstance { ApplicationProfile = invitation };
        app.ContractorMinistry = "DEME";
        app.SubmitToApprovingMinistry = gurlusyk;
        app.SubmitToApprovingMinistryId = gurlusyk.ID;

        var result = ApplicationProfileInstanceTemplateCompleteness.Evaluate(app, new[] { matching, otherGurama });

        Assert.Equal(1, result.Created);
        Assert.Equal(3, result.Expected);
        Assert.Equal("Çakylyk", app.TargetApplicationTypeDisplay);
        Assert.Equal("Gurluşyk", app.TemplateVisibilityGuramaDisplay);

        var otherType = App(seretmezlik);
        otherType.TargetApplicationProfileInstance = new ApplicationProfileInstance { ApplicationProfile = visa };
        otherType.ContractorMinistry = "DEME";
        otherType.SubmitToApprovingMinistry = gurlusyk;
        otherType.SubmitToApprovingMinistryId = gurlusyk.ID;
        Assert.Equal(0, ApplicationProfileInstanceTemplateCompleteness.Evaluate(otherType, new[] { matching }).Created);
    }

    [Fact]
    public void Seretmezlik_empty_visibility_fields_do_not_match_a_scoped_template()
    {
        var invitation = new ApplicationProfile { ID = Guid.NewGuid(), Name = "Çakylyk" };
        var seretmezlik = Profile("seretmezlik");
        seretmezlik.RequireTargetApplicationProfileInstance = true;
        var ministry = new ApprovingMinistry { ID = Guid.NewGuid(), ShortNameTm = "Energetika" };
        var matching = Template("Match", ApplicationProfileTemplateCatalogScope.ProfileSpecific);
        matching.ApplicableTargetApplicationProfileId = invitation.ID;
        matching.ApplicableContractorMinistry = "DEME";
        matching.ApplicableSubmitToApprovingMinistry = ministry;
        matching.ApplicableSubmitToApprovingMinistryId = ministry.ID;

        var empty = App(seretmezlik, matching);
        var result = ApplicationProfileInstanceTemplateCompleteness.Evaluate(empty, new[] { matching });

        Assert.Equal(0, result.Created);
        Assert.Equal(3, result.Expected);
        Assert.Equal(string.Empty, empty.TargetApplicationTypeDisplay);
        Assert.Equal(string.Empty, empty.TemplateVisibilityGuramaDisplay);
        Assert.Equal(ApplicationProfileInstanceTemplateCompleteness.ToneNone, result.Tone);
    }

    [Fact]
    public void Report_navigation_lives_under_configuration()
    {
        Assert.Equal(
            @"Application/NavigationItems/Items/Configuration/Items/Application_TemplateReadiness",
            ApplicationProfileInstanceTemplateReadinessNavigation.PermissionPath);
    }

    [Fact]
    public void Report_lists_show_the_visibility_fields_for_that_route()
    {
        Assert.Equal(
            new[]
            {
                nameof(ApplicationProfileInstance.TemplateVisibilityProjectDisplay),
                nameof(ApplicationProfileInstance.TemplateVisibilityDepartmentDisplay),
            },
            ApplicationProfileInstanceTemplateReadinessNavigation.VisibilityColumns(
                ApplicationProfileInstanceTemplateReadinessNavigation.ListViewViaMinistries));
        Assert.Contains(
            nameof(ApplicationProfileInstance.TemplateVisibilityGuramaDisplay),
            ApplicationProfileInstanceTemplateReadinessNavigation.VisibilityColumns(
                ApplicationProfileInstanceTemplateReadinessNavigation.ListViewDirectMigration));
        Assert.Contains(
            nameof(ApplicationProfileInstance.TemplateVisibilityProjectDisplay),
            ApplicationProfileInstanceTemplateReadinessNavigation.VisibilityColumns(
                ApplicationProfileInstanceTemplateReadinessNavigation.ListViewStaged));
    }

    [Fact]
    public void Unscoped_profile_template_counts_on_every_case_of_that_profile()
    {
        var profile = Profile("case");
        profile.ProgressRoute = ApplicationProfileInstanceProgressRouteKind.ViaMinistries;
        var unscoped = Template("Every case", ApplicationProfileTemplateCatalogScope.ProfileSpecific);
        var first = App(profile, unscoped);
        first.CreationProgressRoute = ApplicationProfileInstanceProgressRouteKind.ViaMinistries;
        first.ProjectContract = new ProjectContract { ID = Guid.NewGuid(), NameTm = "Project A" };
        var second = App(profile);
        second.CreationProgressRoute = ApplicationProfileInstanceProgressRouteKind.ViaMinistries;
        second.ProjectContract = new ProjectContract { ID = Guid.NewGuid(), NameTm = "Project B" };

        Assert.Equal(1, ApplicationProfileInstanceTemplateCompleteness.Evaluate(first, new[] { unscoped }).Created);
        Assert.Equal(1, ApplicationProfileInstanceTemplateCompleteness.Evaluate(second, new[] { unscoped }).Created);
        Assert.Equal("Project A", first.TemplateVisibilityProjectDisplay);
        Assert.Equal("Project B", second.TemplateVisibilityProjectDisplay);
    }

    [Fact]
    public void Case_fields_stay_blank_when_that_profile_does_not_use_them_for_templates()
    {
        var via = Profile("case");
        via.ProgressRoute = ApplicationProfileInstanceProgressRouteKind.ViaMinistries;
        var viaApp = App(via);
        viaApp.CreationProgressRoute = ApplicationProfileInstanceProgressRouteKind.ViaMinistries;
        viaApp.ContractorMinistry = "DEME";
        viaApp.ProjectContract = new ProjectContract { ID = Guid.NewGuid(), NameTm = "Project A" };
        viaApp.MigrationService = new MigrationService { ID = Guid.NewGuid(), NameTm = "Ashgabat" };
        viaApp.SubmitToApprovingMinistry = new ApprovingMinistry { ID = Guid.NewGuid(), ShortNameTm = "Energetika" };

        Assert.Equal("Project A", viaApp.TemplateVisibilityProjectDisplay);
        Assert.Equal(string.Empty, viaApp.TargetApplicationTypeDisplay);
        Assert.Equal(string.Empty, viaApp.TemplateVisibilityContractorMinistryDisplay);
        Assert.Equal(string.Empty, viaApp.TemplateVisibilityGuramaDisplay);
        Assert.Equal(string.Empty, viaApp.TemplateVisibilityMigrationServiceDisplay);

        var direct = Profile("direct");
        direct.ProgressRoute = ApplicationProfileInstanceProgressRouteKind.DirectToMigrationService;
        var directApp = App(direct);
        directApp.CreationProgressRoute = ApplicationProfileInstanceProgressRouteKind.DirectToMigrationService;
        directApp.ProjectContract = new ProjectContract { ID = Guid.NewGuid(), NameTm = "Project A" };
        directApp.MigrationService = new MigrationService { ID = Guid.NewGuid(), NameTm = "Ashgabat" };

        Assert.Equal("Ashgabat", directApp.TemplateVisibilityMigrationServiceDisplay);
        Assert.Equal(string.Empty, directApp.TemplateVisibilityProjectDisplay);
    }

    [Fact]
    public void Scalar_set_uses_that_expected_count()
    {
        var profile = Profile("case");
        profile.ExpectedTemplateCount = 5;
        var first = Template("A", ApplicationProfileTemplateCatalogScope.ProfileSpecific);
        var second = Template("B", ApplicationProfileTemplateCatalogScope.ProfileSpecific);
        var app = App(profile, first, second);

        var result = ApplicationProfileInstanceTemplateCompleteness.Evaluate(app, new[] { first, second });

        Assert.Equal(2, result.Created);
        Assert.Equal(5, result.Expected);
        Assert.Equal("2/5 · 40%", result.Display);
        Assert.Equal(ApplicationProfileInstanceTemplateCompleteness.ToneIncomplete, result.Tone);
    }

    [Fact]
    public void Empty_scalar_keeps_prompt_slot_expected()
    {
        var profile = Profile("case");
        profile.ExpectedTemplateCount = null;
        var app = App(profile);

        var result = ApplicationProfileInstanceTemplateCompleteness.Evaluate(
            app,
            Array.Empty<ApplicationProfileTemplate>());

        Assert.Equal(2, result.Expected);
    }

    [Fact]
    public void Zero_scalar_keeps_prompt_slot_expected()
    {
        var profile = Profile("case");
        profile.ExpectedTemplateCount = 0;
        var app = App(profile);

        Assert.Equal(2, ApplicationProfileInstanceTemplateCompleteness.CountExpected(profile, Array.Empty<ApplicationProfileTemplate>()));
    }

    [Fact]
    public void Instance_override_wins_over_profile_expected_count()
    {
        var profile = Profile("case");
        profile.ExpectedTemplateCount = 5;
        var app = App(profile);
        app.ExpectedTemplateCount = 3;
        var created = Template("A", ApplicationProfileTemplateCatalogScope.ProfileSpecific);
        created.ApplicationProfile = profile;
        profile.NestedTemplates.Add(created);

        var result = ApplicationProfileInstanceTemplateCompleteness.Evaluate(app, new[] { created });

        Assert.Equal(1, result.Created);
        Assert.Equal(3, result.Expected);
        Assert.Equal("1/3 · 33%", result.Display);
    }

    [Fact]
    public void Empty_instance_override_uses_profile_expected_count()
    {
        var profile = Profile("case");
        profile.ExpectedTemplateCount = 5;
        var app = App(profile);
        app.ExpectedTemplateCount = null;

        var result = ApplicationProfileInstanceTemplateCompleteness.Evaluate(
            app,
            Array.Empty<ApplicationProfileTemplate>());

        Assert.Equal(5, result.Expected);
    }

    [Fact]
    public void Cleared_instance_override_falls_back_to_prompt_slots()
    {
        var profile = Profile("case");
        var app = App(profile);
        app.ExpectedTemplateCount = 0;

        Assert.Equal(2, ApplicationProfileInstanceTemplateCompleteness.CountExpected(app, Array.Empty<ApplicationProfileTemplate>()));
    }

    [Fact]
    public void Instance_override_stays_the_same_when_visibility_differs()
    {
        var profile = Profile("case");
        profile.ProgressRoute = ApplicationProfileInstanceProgressRouteKind.ViaMinistries;
        profile.ExpectedTemplateCount = 8;
        var contract = new ProjectContract { ID = Guid.NewGuid() };
        var other = new ProjectContract { ID = Guid.NewGuid() };
        var matching = Template("Match", ApplicationProfileTemplateCatalogScope.ProfileSpecific);
        matching.ApplicableProjectContractId = contract.ID;
        var hidden = Template("Other", ApplicationProfileTemplateCatalogScope.ProfileSpecific);
        hidden.ApplicableProjectContractId = other.ID;
        var app = App(profile, matching, hidden);
        app.ProjectContract = contract;
        app.ExpectedTemplateCount = 2;

        var result = ApplicationProfileInstanceTemplateCompleteness.Evaluate(app, new[] { matching, hidden });

        Assert.Equal(1, result.Created);
        Assert.Equal(2, result.Expected);
        Assert.Equal("1/2 · 50%", result.Display);
    }

    [Fact]
    public void Scalar_expected_stays_the_same_when_visibility_differs()
    {
        var profile = Profile("case");
        profile.ProgressRoute = ApplicationProfileInstanceProgressRouteKind.ViaMinistries;
        profile.ExpectedTemplateCount = 4;
        var contract = new ProjectContract { ID = Guid.NewGuid() };
        var other = new ProjectContract { ID = Guid.NewGuid() };
        var matching = Template("Match", ApplicationProfileTemplateCatalogScope.ProfileSpecific);
        matching.ApplicableProjectContractId = contract.ID;
        var hidden = Template("Other", ApplicationProfileTemplateCatalogScope.ProfileSpecific);
        hidden.ApplicableProjectContractId = other.ID;
        var app = App(profile, matching, hidden);
        app.ProjectContract = contract;

        var result = ApplicationProfileInstanceTemplateCompleteness.Evaluate(app, new[] { matching, hidden });

        Assert.Equal(1, result.Created);
        Assert.Equal(4, result.Expected);
        Assert.Equal("1/4 · 25%", result.Display);
    }

    [Fact]
    public void Via_ministry_project_filter_hides_other_project_files()
    {
        var profile = Profile("case");
        profile.ProgressRoute = ApplicationProfileInstanceProgressRouteKind.ViaMinistries;
        var contract = new ProjectContract { ID = Guid.NewGuid() };
        var other = new ProjectContract { ID = Guid.NewGuid() };
        var matching = Template("Match", ApplicationProfileTemplateCatalogScope.ProfileSpecific);
        matching.ApplicableProjectContractId = contract.ID;
        var hidden = Template("Other", ApplicationProfileTemplateCatalogScope.ProfileSpecific);
        hidden.ApplicableProjectContractId = other.ID;
        var app = App(profile, matching, hidden);
        app.ProjectContract = contract;

        var result = ApplicationProfileInstanceTemplateCompleteness.Evaluate(app, new[] { matching, hidden });

        Assert.Equal(1, result.Created);
        Assert.Equal(2, result.Expected);
    }

    private static ApplicationProfile Profile(string code) =>
        new()
        {
            ID = Guid.NewGuid(),
            Code = code,
            NestedTemplates = new ObservableCollection<ApplicationProfileTemplate>(),
        };

    private static ApplicationProfileInstance App(
        ApplicationProfile profile,
        params ApplicationProfileTemplate[] templates)
    {
        foreach (var template in templates)
        {
            template.ApplicationProfile = profile;
            profile.NestedTemplates.Add(template);
        }

        return new ApplicationProfileInstance { ApplicationProfile = profile };
    }

    private static ApplicationProfileTemplate Template(
        string name,
        ApplicationProfileTemplateCatalogScope scope) =>
        new()
        {
            TemplateName = name,
            TemplateKind = ApplicationProfileTemplateKind.Word,
            CatalogScope = scope,
        };

    private static ApplicationProfileTemplate Shared(string name) =>
        Template(name, ApplicationProfileTemplateCatalogScope.Global);
}