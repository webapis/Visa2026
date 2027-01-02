#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using DevExpress.ExpressApp;
using Visa2026.Module.BusinessObjects;

namespace Visa2026.Module.Services.WordReports;

/// <summary>
/// Şablon Garaşylýan is stored once per profile and visible-template set.
/// Instances that currently see those same templates read that one row.
/// </summary>
public static class ApplicationProfileInstanceExpectedTemplateCountSync
{
    public static string VisibleSetKey(
        ApplicationProfileInstance? application,
        IReadOnlyList<ApplicationProfileTemplate>? templates,
        IObjectSpace? objectSpace = null)
    {
        if (application == null)
            return string.Empty;

        var ids = (templates ?? Array.Empty<ApplicationProfileTemplate>())
            .Where(template => template != null
                && template.RecycledAtUtc == null
                && template.TemplateKind != ApplicationProfileTemplateKind.PdfForm
                && ApplicationProfileNestedTemplateCatalogHelper.IsVisibleForInstance(
                    template,
                    application,
                    objectSpace))
            .Select(template => template.ID)
            .Distinct()
            .OrderBy(id => id)
            .Select(id => id.ToString("N"));

        return string.Join(",", ids);
    }

    public static bool TryReadStoredCount(
        IObjectSpace objectSpace,
        ApplicationProfileInstance application,
        IReadOnlyList<ApplicationProfileTemplate>? templates,
        out int? stored)
    {
        stored = null;
        var row = FindRow(objectSpace, application, templates);
        if (row == null)
            return false;

        stored = row.ExpectedTemplateCount is int count && count > 0 ? count : null;
        return true;
    }

    public static int? PromoteFromInstanceCounts(
        ApplicationProfileInstance? application,
        IReadOnlyList<ApplicationProfileInstance>? siblings,
        IReadOnlyList<ApplicationProfileTemplate>? templates,
        IObjectSpace? objectSpace = null)
    {
        if (application?.ExpectedTemplateCount is int own && own > 0)
            return own;

        if (application == null || siblings == null)
            return null;

        var key = VisibleSetKey(application, templates, objectSpace);
        int? found = null;
        foreach (var sibling in siblings)
        {
            if (sibling?.ExpectedTemplateCount is not int count || count <= 0)
                continue;
            if (!SameProfile(application, sibling))
                continue;
            if (!string.Equals(VisibleSetKey(sibling, templates, objectSpace), key, StringComparison.Ordinal))
                continue;
            if (found == null || count > found)
                found = count;
        }

        return found;
    }

    public static int? ResolveCount(
        ApplicationProfileInstance? application,
        IReadOnlyList<ApplicationProfileTemplate>? templates,
        IObjectSpace? objectSpace = null,
        IReadOnlyList<ApplicationProfileInstance>? siblings = null)
    {
        if (application == null)
            return null;

        if (objectSpace != null
            && TryReadStoredCount(objectSpace, application, templates, out var stored))
            return stored;

        var loadedSiblings = siblings;
        if (loadedSiblings == null && objectSpace != null)
            loadedSiblings = LoadProfileInstances(objectSpace, application);

        return PromoteFromInstanceCounts(application, loadedSiblings, templates, objectSpace);
    }

    public static void Apply(
        IObjectSpace objectSpace,
        ApplicationProfileInstance source,
        int? value)
    {
        ArgumentNullException.ThrowIfNull(objectSpace);
        ArgumentNullException.ThrowIfNull(source);

        var profile = source.ApplicationProfile;
        if (profile == null || profile.ID == Guid.Empty)
            return;

        var templates = ApplicationProfileNestedTemplateCatalogHelper.LoadMergeTemplates(objectSpace, profile.ID)
            .Where(template => template.RecycledAtUtc == null)
            .ToList();
        var key = VisibleSetKey(source, templates, objectSpace);
        var stored = value is int count && count > 0 ? count : (int?)null;
        var row = FindRow(objectSpace, profile.ID, key);
        if (row == null)
        {
            row = objectSpace.CreateObject<ApplicationProfileVisibleTemplateExpectedCount>();
            row.ApplicationProfile = objectSpace.GetObjectByKey<ApplicationProfile>(profile.ID) ?? profile;
            row.ApplicationProfileId = profile.ID;
            row.VisibleSetKey = key;
        }

        row.ExpectedTemplateCount = stored;
    }

    public static bool PromoteIfMissing(
        IObjectSpace objectSpace,
        ApplicationProfileInstance application,
        IReadOnlyList<ApplicationProfileTemplate>? templates)
    {
        ArgumentNullException.ThrowIfNull(objectSpace);
        ArgumentNullException.ThrowIfNull(application);

        if (TryReadStoredCount(objectSpace, application, templates, out _))
            return false;

        var promoted = PromoteFromInstanceCounts(
            application,
            LoadProfileInstances(objectSpace, application),
            templates,
            objectSpace);
        if (promoted is not int count || count <= 0)
            return false;

        Apply(objectSpace, application, count);
        return true;
    }

    public static IReadOnlyList<ApplicationProfileInstance> LoadProfileInstances(
        IObjectSpace objectSpace,
        ApplicationProfileInstance application)
    {
        var profileId = application.ApplicationProfile?.ID ?? Guid.Empty;
        if (profileId == Guid.Empty)
            return new[] { application };

        var rows = objectSpace.GetObjectsQuery<ApplicationProfileInstance>()
            .Where(instance => instance.ApplicationProfile != null && instance.ApplicationProfile.ID == profileId)
            .ToList();

        if (rows.All(instance => instance.ID != application.ID))
            rows.Add(application);

        return rows;
    }

    private static ApplicationProfileVisibleTemplateExpectedCount? FindRow(
        IObjectSpace objectSpace,
        ApplicationProfileInstance application,
        IReadOnlyList<ApplicationProfileTemplate>? templates)
    {
        var profileId = application.ApplicationProfile?.ID ?? Guid.Empty;
        if (profileId == Guid.Empty)
            return null;

        return FindRow(objectSpace, profileId, VisibleSetKey(application, templates, objectSpace));
    }

    private static ApplicationProfileVisibleTemplateExpectedCount? FindRow(
        IObjectSpace objectSpace,
        Guid profileId,
        string key)
        => objectSpace.GetObjectsQuery<ApplicationProfileVisibleTemplateExpectedCount>()
            .FirstOrDefault(row => row.ApplicationProfileId == profileId && row.VisibleSetKey == key);

    private static bool SameProfile(ApplicationProfileInstance left, ApplicationProfileInstance right)
    {
        var leftId = left.ApplicationProfile?.ID ?? Guid.Empty;
        var rightId = right.ApplicationProfile?.ID ?? Guid.Empty;
        return leftId != Guid.Empty && leftId == rightId;
    }
}