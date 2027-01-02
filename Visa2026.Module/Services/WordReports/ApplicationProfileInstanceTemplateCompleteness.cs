#nullable enable

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using DevExpress.ExpressApp;
using Visa2026.Module.BusinessObjects;
using Visa2026.Module.Services.TemplateAuthoring;
using Visa2026.Module.Services.UserReports;

namespace Visa2026.Module.Services.WordReports;

/// <summary>
/// Created / expected Word and Excel templates for one Application Profile Instance.
/// Expected is the shared count for instances that see the same visible templates, otherwise the profile scalar, otherwise the prompt slots.
/// Created is every active file the case can use.
/// </summary>
public static class ApplicationProfileInstanceTemplateCompleteness
{
    public const string ToneNone = "miss";
    public const string ToneIncomplete = "warn";
    public const string ToneComplete = "ok";
    public const string ToneOver = "over";

    public sealed class Result
    {
        public int Created { get; init; }

        public int Expected { get; init; }

        public int Percent { get; init; }

        public string Display { get; init; } = "0/0 · 0%";

        public string Tone { get; init; } = ToneNone;
    }

    public static Result Evaluate(
        ApplicationProfileInstance? application,
        IObjectSpace? objectSpace = null)
    {
        var templates = LoadLiveTemplates(application, objectSpace);
        IReadOnlyDictionary<string, IReadOnlyList<UserReportTemplate>>? activeByName = null;
        if (objectSpace != null)
        {
            activeByName = ApplicationProfileNestedTemplateCatalogHelper.LoadActiveUserTemplatesByName(
                objectSpace,
                templates.Select(template => template.TemplateName));
        }

        return Evaluate(application, templates, activeByName, objectSpace);
    }

    /// <summary>Stamps list rows after nested templates for those profiles are loaded once.</summary>
    public static void ApplyTo(
        IObjectSpace objectSpace,
        IReadOnlyList<ApplicationProfileInstance> applications)
    {
        ArgumentNullException.ThrowIfNull(objectSpace);
        if (applications == null || applications.Count == 0)
            return;

        var profileIds = applications
            .Select(application => application.ApplicationProfile?.ID ?? Guid.Empty)
            .Where(id => id != Guid.Empty)
            .Distinct()
            .ToList();

        var templates = profileIds.Count == 0
            ? new List<ApplicationProfileTemplate>()
            : objectSpace.GetObjectsQuery<ApplicationProfileTemplate>()
                .Where(template => profileIds.Contains(template.ApplicationProfileId)
                    && template.TemplateKind != ApplicationProfileTemplateKind.PdfForm
                    && template.RecycledAtUtc == null)
                .ToList();

        var byProfile = templates
            .GroupBy(template => template.ApplicationProfileId)
            .ToDictionary(group => group.Key, group => (IReadOnlyList<ApplicationProfileTemplate>)group.ToList());

        var activeByName = ApplicationProfileNestedTemplateCatalogHelper.LoadActiveUserTemplatesByName(
            objectSpace,
            templates.Select(template => template.TemplateName));

        var siblings = profileIds.Count == 0
            ? new List<ApplicationProfileInstance>()
            : objectSpace.GetObjectsQuery<ApplicationProfileInstance>()
                .Where(instance => instance.ApplicationProfile != null
                    && profileIds.Contains(instance.ApplicationProfile.ID))
                .ToList();

        foreach (var application in applications)
        {
            var profileId = application.ApplicationProfile?.ID ?? Guid.Empty;
            byProfile.TryGetValue(profileId, out var profileTemplates);
            application.SetListViewTemplateCompleteness(
                Evaluate(
                    application,
                    profileTemplates ?? Array.Empty<ApplicationProfileTemplate>(),
                    activeByName,
                    objectSpace,
                    siblings));
        }
    }

    public static Result Evaluate(
        ApplicationProfileInstance? application,
        IReadOnlyList<ApplicationProfileTemplate>? templates,
        IReadOnlyDictionary<string, IReadOnlyList<UserReportTemplate>>? activeUserTemplatesByName = null,
        IObjectSpace? objectSpace = null,
        IReadOnlyList<ApplicationProfileInstance>? siblings = null)
    {
        var live = (templates ?? Array.Empty<ApplicationProfileTemplate>())
            .Where(template => template != null
                && template.RecycledAtUtc == null
                && template.TemplateKind != ApplicationProfileTemplateKind.PdfForm)
            .ToList();

        var expected = CountExpected(application, live, objectSpace, siblings);
        var created = CountCreated(application, live, activeUserTemplatesByName, objectSpace);
        var percent = expected <= 0
            ? 0
            : (int)Math.Round(100d * created / expected, MidpointRounding.AwayFromZero);

        return new Result
        {
            Created = created,
            Expected = expected,
            Percent = percent,
            Display = string.Format(
                CultureInfo.InvariantCulture,
                "{0}/{1} · {2}%",
                created,
                expected,
                percent),
            Tone = ResolveTone(created, expected),
        };
    }

    public static int CountExpected(
        ApplicationProfileInstance? application,
        IReadOnlyList<ApplicationProfileTemplate>? liveTemplates,
        IObjectSpace? objectSpace = null,
        IReadOnlyList<ApplicationProfileInstance>? siblings = null)
    {
        if (application != null)
        {
            var groupCount = ApplicationProfileInstanceExpectedTemplateCountSync.ResolveCount(
                application,
                liveTemplates,
                objectSpace,
                siblings);
            if (groupCount is int shared && shared > 0)
                return shared;
        }

        return CountExpected(application?.ApplicationProfile, liveTemplates);
    }

    public static int CountExpected(
        ApplicationProfile? profile,
        IReadOnlyList<ApplicationProfileTemplate>? liveTemplates)
    {
        if (profile == null)
            return 0;

        if (profile.ExpectedTemplateCount is int expectedCount && expectedCount > 0)
            return expectedCount;

        var expected = TemplateAuthorPromptCatalog.ForProfile(profile).Count
            + TemplateAuthorPromptCatalog.ClonableForProfile(profile).Count;

        foreach (var shape in TemplateAuthorPromptCatalog.Shared)
        {
            if (IncludesShared(liveTemplates, shape))
                expected++;
        }

        return expected;
    }

    public static string ResolveTone(int created, int expected)
    {
        if (created <= 0)
            return ToneNone;
        if (expected > 0 && created > expected)
            return ToneOver;
        if (expected > 0 && created == expected)
            return ToneComplete;
        return ToneIncomplete;
    }

    public static bool LooksLikeBorcnamaName(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return false;

        var folded = name.Replace('_', ' ').Replace('-', ' ');
        return folded.Contains("borcnama", StringComparison.OrdinalIgnoreCase)
            || folded.Contains("borçnama", StringComparison.OrdinalIgnoreCase)
            || folded.Contains("borc nama", StringComparison.OrdinalIgnoreCase);
    }

    private static int CountCreated(
        ApplicationProfileInstance? application,
        IReadOnlyList<ApplicationProfileTemplate> live,
        IReadOnlyDictionary<string, IReadOnlyList<UserReportTemplate>>? activeUserTemplatesByName,
        IObjectSpace? objectSpace)
    {
        var created = 0;
        foreach (var template in live)
        {
            if (!ApplicationProfileNestedTemplateCatalogHelper.IsVisibleForInstance(
                    template,
                    application,
                    objectSpace))
            {
                continue;
            }

            if (activeUserTemplatesByName != null && !HasActiveUserTemplate(template, activeUserTemplatesByName))
                continue;

            created++;
        }

        return created;
    }

    private static bool HasActiveUserTemplate(
        ApplicationProfileTemplate template,
        IReadOnlyDictionary<string, IReadOnlyList<UserReportTemplate>> activeUserTemplatesByName)
    {
        var name = template.TemplateName ?? string.Empty;
        activeUserTemplatesByName.TryGetValue(name, out var matches);
        return ApplicationProfileNestedTemplateCatalogHelper.PickMergeTemplate(
            matches,
            template.TemplateKind,
            allowUnmatchedFallback: false) != null;
    }

    private static bool IncludesShared(
        IReadOnlyList<ApplicationProfileTemplate>? liveTemplates,
        TemplateAuthorPromptShape shape)
    {
        if (liveTemplates == null)
            return false;

        foreach (var template in liveTemplates)
        {
            if (!ApplicationProfileWizardTemplateScopeHelper.IsShared(template.CatalogScope))
                continue;

            if (shape == TemplateAuthorPromptShape.Borcnama && LooksLikeBorcnamaName(template.TemplateName))
                return true;
            if (shape == TemplateAuthorPromptShape.SahsyKagyz
                && UserReportMergeDataHelper.LooksLikeSahsyKagyzName(template.TemplateName))
            {
                return true;
            }
        }

        return false;
    }

    private static IReadOnlyList<ApplicationProfileTemplate> LoadLiveTemplates(
        ApplicationProfileInstance? application,
        IObjectSpace? objectSpace)
    {
        var profileId = application?.ApplicationProfile?.ID ?? Guid.Empty;
        if (objectSpace != null && profileId != Guid.Empty)
            return ApplicationProfileNestedTemplateCatalogHelper.LoadMergeTemplates(objectSpace, profileId)
                .Where(template => template.RecycledAtUtc == null)
                .ToList();

        return application?.ApplicationProfile?.NestedTemplates
            ?.Where(template => template != null
                && template.RecycledAtUtc == null
                && template.TemplateKind != ApplicationProfileTemplateKind.PdfForm)
            .ToList()
            ?? (IReadOnlyList<ApplicationProfileTemplate>)Array.Empty<ApplicationProfileTemplate>();
    }
}