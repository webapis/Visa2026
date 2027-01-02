using System;
using System.Collections.ObjectModel;
using Visa2026.Module.BusinessObjects;
using Visa2026.Module.Services.WordReports;
using Xunit;

namespace Visa2026.Module.Tests.Services;

public class ApplicationProfileInstanceExpectedTemplateCountSyncTests
{
    [Fact]
    public void Matching_instances_share_one_visible_set_key()
    {
        var profile = Profile();
        var shared = Template("Shared letter");
        var first = App(profile, shared);
        var second = App(profile, shared);
        var templates = new[] { shared };

        Assert.Equal(
            ApplicationProfileInstanceExpectedTemplateCountSync.VisibleSetKey(first, templates),
            ApplicationProfileInstanceExpectedTemplateCountSync.VisibleSetKey(second, templates));
    }

    [Fact]
    public void Different_visible_templates_use_different_keys()
    {
        var profile = Profile();
        profile.ProgressRoute = ApplicationProfileInstanceProgressRouteKind.ViaMinistries;
        var contract = new ProjectContract { ID = Guid.NewGuid() };
        var other = new ProjectContract { ID = Guid.NewGuid() };
        var matching = Template("Match");
        matching.ApplicableProjectContractId = contract.ID;
        var hidden = Template("Other");
        hidden.ApplicableProjectContractId = other.ID;
        var first = App(profile, matching, hidden);
        first.ProjectContract = contract;
        first.CreationProgressRoute = ApplicationProfileInstanceProgressRouteKind.ViaMinistries;
        var second = App(profile, matching, hidden);
        second.ProjectContract = other;
        second.CreationProgressRoute = ApplicationProfileInstanceProgressRouteKind.ViaMinistries;
        var templates = new[] { matching, hidden };

        Assert.NotEqual(
            ApplicationProfileInstanceExpectedTemplateCountSync.VisibleSetKey(first, templates),
            ApplicationProfileInstanceExpectedTemplateCountSync.VisibleSetKey(second, templates));
    }

    [Fact]
    public void Missing_group_count_promotes_from_one_matching_instance()
    {
        var profile = Profile();
        profile.ExpectedTemplateCount = 8;
        var shared = Template("Shared letter");
        var first = App(profile, shared);
        first.ExpectedTemplateCount = 4;
        var second = App(profile, shared);
        var templates = new[] { shared };

        var expected = ApplicationProfileInstanceTemplateCompleteness.CountExpected(
            second,
            templates,
            siblings: new[] { first, second });

        Assert.Equal(4, expected);
        Assert.Null(second.ExpectedTemplateCount);
    }

    [Fact]
    public void Different_visible_set_does_not_take_another_instance_count()
    {
        var profile = Profile();
        profile.ProgressRoute = ApplicationProfileInstanceProgressRouteKind.ViaMinistries;
        profile.ExpectedTemplateCount = 8;
        var contract = new ProjectContract { ID = Guid.NewGuid() };
        var other = new ProjectContract { ID = Guid.NewGuid() };
        var matching = Template("Match");
        matching.ApplicableProjectContractId = contract.ID;
        var hidden = Template("Other");
        hidden.ApplicableProjectContractId = other.ID;
        var first = App(profile, matching, hidden);
        first.ProjectContract = contract;
        first.CreationProgressRoute = ApplicationProfileInstanceProgressRouteKind.ViaMinistries;
        first.ExpectedTemplateCount = 3;
        var second = App(profile, matching, hidden);
        second.ProjectContract = other;
        second.CreationProgressRoute = ApplicationProfileInstanceProgressRouteKind.ViaMinistries;
        var templates = new[] { matching, hidden };

        var expected = ApplicationProfileInstanceTemplateCompleteness.CountExpected(
            second,
            templates,
            siblings: new[] { first, second });

        Assert.Equal(8, expected);
    }

    private static ApplicationProfile Profile() =>
        new()
        {
            ID = Guid.NewGuid(),
            Code = "case",
            NestedTemplates = new ObservableCollection<ApplicationProfileTemplate>(),
        };

    private static ApplicationProfileInstance App(
        ApplicationProfile profile,
        params ApplicationProfileTemplate[] templates)
    {
        foreach (var template in templates)
        {
            template.ApplicationProfile = profile;
            if (!profile.NestedTemplates.Contains(template))
                profile.NestedTemplates.Add(template);
        }

        return new ApplicationProfileInstance
        {
            ID = Guid.NewGuid(),
            ApplicationProfile = profile,
        };
    }

    private static ApplicationProfileTemplate Template(string name) =>
        new()
        {
            ID = Guid.NewGuid(),
            TemplateName = name,
            TemplateKind = ApplicationProfileTemplateKind.Word,
            CatalogScope = ApplicationProfileTemplateCatalogScope.ProfileSpecific,
        };
}