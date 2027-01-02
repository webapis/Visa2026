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