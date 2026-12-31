using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using DevExpress.ExpressApp;
using Visa2026.Module.BusinessObjects;
using Visa2026.Module.Services;
using Visa2026.Module.Localization;
using Visa2026.Module.Services.ApplicationPersonRoster;
using Visa2026.Module.Services.OfficerShell;

namespace Visa2026.Module.Services.ApplicationWorkspace;

internal static class ApplicationWorkspaceCaseBuilder
{
    private static readonly string[] ProgressStepKeys = ["office", "ministry", "migration", "complete"];

    private static readonly string[] ProgressStepLabels =
    [
        "Office preparation",
        "Ministry review",
        "Migration service",
        "Complete",
    ];

    private static readonly string[] LinkedTones = ["blue", "purple", "green", "orange", "teal"];

    public static ApplicationWorkspaceCaseView Build(
        ApplicationProfileInstance application,
        ApplicationProfile? profile,
        IReadOnlyList<ApplicationWorkspaceTab> tabs,
        ApplicationProfileInstanceProgressSlaResult sla,
        ApplicationWorkspaceCaseChrome chrome,
        IObjectSpace? objectSpace = null,
        IReadOnlyList<ApplicationWorkspaceCaseProgressStep>? progressSteps = null,
        bool includeIssuedRows = true) =>
        BuildCore(application, profile, tabs, sla, chrome, objectSpace, progressSteps, includeIssuedRows);

    public static IReadOnlyList<ApplicationWorkspaceCaseIssuedTile> LoadIssuedTiles(
        ApplicationProfileInstance application,
        IObjectSpace? objectSpace,
        int rosterCount) =>
        BuildIssuedTiles(application, objectSpace, rosterCount, includeRows: true);

    public static ApplicationWorkspaceCaseView BuildFromSnapshot(ApplicationWorkspaceSnapshot snapshot)
    {
        var chrome = snapshot.CaseChrome;
        if (string.IsNullOrWhiteSpace(chrome.ProfileTemplateName))
        {
            chrome = new ApplicationWorkspaceCaseChrome
            {
                DisplayNumber = chrome.DisplayNumber,
                ProcessNumber = chrome.ProcessNumber,
                TemplateFamilyKey = chrome.TemplateFamilyKey,
                TemplateFamilyLabel = chrome.TemplateFamilyLabel,
                StartedOn = chrome.StartedOn,
                CurrentStep = chrome.CurrentStep,
                ProjectName = chrome.ProjectName,
                SlaDaysRemaining = chrome.SlaDaysRemaining,
                PeopleNames = chrome.PeopleNames,
                MergedFromCount = chrome.MergedFromCount,
                ShowProcessNumber = chrome.ShowProcessNumber,
                ProfileTemplateName = snapshot.Profile.Title,
                ResolvedLinksLocked = chrome.ResolvedLinksLocked,
                IsSpecialFollowUp = chrome.IsSpecialFollowUp,
            };
        }

        return BuildCore(null, null, snapshot.Tabs, default, chrome, null, null);
    }

    private static ApplicationWorkspaceCaseView BuildCore(
        ApplicationProfileInstance? application,
        ApplicationProfile? profile,
        IReadOnlyList<ApplicationWorkspaceTab> tabs,
        ApplicationProfileInstanceProgressSlaResult sla,
        ApplicationWorkspaceCaseChrome chrome,
        IObjectSpace? objectSpace,
        IReadOnlyList<ApplicationWorkspaceCaseProgressStep>? progressSteps,
        bool includeIssuedRows = true)
    {
        var tabMap = tabs.ToDictionary(t => t.Key, StringComparer.OrdinalIgnoreCase);
        var rosterPeople = application?.People?.OrderBy(p => p.LastName).ThenBy(p => p.FirstName).ToList() ?? [];
        var rosterLinks = application?.PersonResolvedLinks?.ToList() ?? [];
        var linkableCounts = ApplicationWorkspaceLinkableActiveCounts.Load(
            objectSpace,
            rosterPeople,
            application,
            includeNotYetStartedVisas: true);
        var people = BuildPeople(tabMap, chrome.PeopleNames, application, rosterPeople, rosterLinks, linkableCounts, chrome.ResolvedLinksLocked, objectSpace);
        if (application != null)
            ApplySeretmezlikExclusions(people, application, objectSpace);
        var linkedSummary = BuildLinkedSummary(application, rosterLinks, people);
        var resolvedProgressSteps = progressSteps
            ?? (application != null
                ? ApplicationWorkspaceProgressTimeline.Build(application, profile, sla, objectSpace)
                : BuildProgressStepsFromChrome(chrome));
        var slaDashboard = application != null
            ? ApplicationWorkspaceSlaDashboardBuilder.Build(application, profile, sla, chrome, resolvedProgressSteps)
            : BuildSlaFromChrome(chrome, resolvedProgressSteps);
        var syncedChrome = ApplicationWorkspaceSlaDashboardBuilder.WithHeaderRemaining(chrome, slaDashboard);

        var headerFields = application != null
            ? ApplicationWorkspaceCaseHeaderFieldsHelper.Build(application, profile, objectSpace)
            : Array.Empty<ApplicationWorkspaceCaseHeaderField>();

        // Required issued-result expected = active roster minus Seretmezlik and Rejection people.
        var activeRosterCount = application != null
            ? ApplicationWorkspaceIssuedResultOverview.RequiredResultRosterPersonIds(application, objectSpace).Count
            : people.Count(p => !p.IsExcluded);

        return new ApplicationWorkspaceCaseView
        {
            Chrome = syncedChrome,
            HeaderFields = headerFields,
            OrganizationLetterhead = ApplicationProfileInstanceOrganizationLetterheadHelper.Resolve(application, objectSpace),
            SummaryTiles = headerFields.Count > 0
                ? headerFields.Select(field => Tile(field.Label, field.DisplayValue, field.Tone, field.Glyph, field.FillState, field.Key)).ToList()
                : application != null
                    ? Array.Empty<ApplicationWorkspaceCaseSummaryTile>()
                    : BuildSummaryTilesFromChrome(chrome),
            LinkedRecordTiles = BuildLinkedTiles(application, rosterLinks, tabs, people),
            IssuedRecordTiles = BuildIssuedTiles(application, objectSpace, activeRosterCount, includeIssuedRows),
            ProgressSteps = resolvedProgressSteps,
            People = people,
            Activities = application != null
                ? BuildActivities(application, chrome)
                : BuildActivitiesFromChrome(chrome),
            PeopleSummary = BuildPeopleSummary(people),
            LinkedRecordsSummary = linkedSummary,
            Sla = slaDashboard,
            VisaPassportWait = VisaIssuePassportWait.TryLoad(objectSpace, application),
        };
    }

    private static IReadOnlyList<ApplicationWorkspaceCaseSummaryTile> BuildSummaryTilesFromChrome(
        ApplicationWorkspaceCaseChrome chrome) =>
    [
        Tile("Visa type", "WP", "blue", "🛂"),
        Tile("Category", "B", "purple", "◆"),
        Tile("Period", "6 months", "green", "📅"),
        Tile("Project / Contract", chrome.ProjectName, "orange", "💼"),
        Tile("Entry checkpoint", "Ashgabat", "blue", "📍"),
    ];

    private static IReadOnlyList<ApplicationWorkspaceCaseProgressStep> BuildProgressStepsFromChrome(
        ApplicationWorkspaceCaseChrome chrome)
    {
        var currentIndex = ResolveProgressIndex(chrome.CurrentStep);
        var steps = new List<ApplicationWorkspaceCaseProgressStep>();
        for (var i = 0; i < ProgressStepLabels.Length; i++)
        {
            var state = i < currentIndex ? "done" : i == currentIndex ? "current" : "pending";
            steps.Add(new ApplicationWorkspaceCaseProgressStep
            {
                Key = ProgressStepKeys[i],
                Label = ProgressStepLabels[i],
                Date = state != "pending" ? chrome.StartedOn : string.Empty,
                State = state,
                CurrentStateLabel = state == "current" ? chrome.CurrentStep : string.Empty,
                SlaDaysRemaining = state == "current" ? chrome.SlaDaysRemaining : null,
                SlaTargetDate = state == "current" ? "19 Aug 2026" : string.Empty,
                OutcomeKind = state == "done" ? "ok" : state == "current" ? "current" : "pending",
            });
        }

        return steps;
    }

    private static IReadOnlyList<ApplicationWorkspaceCaseActivity> BuildActivitiesFromChrome(
        ApplicationWorkspaceCaseChrome chrome)
    {
        var items = new List<ApplicationWorkspaceCaseActivity>();
        if (chrome.MergedFromCount is int merged && merged > 1)
        {
            items.Add(new ApplicationWorkspaceCaseActivity
            {
                Title = $"Merged {merged} profiles",
                Subtitle = chrome.StartedOn,
            });
        }

        if (!string.IsNullOrWhiteSpace(chrome.ProcessNumber))
        {
            items.Add(new ApplicationWorkspaceCaseActivity
            {
                Title = "Number assigned",
                Subtitle = chrome.ProcessNumber,
            });
        }

        items.Add(new ApplicationWorkspaceCaseActivity
        {
            Title = $"Progress: {chrome.CurrentStep}",
            Subtitle = chrome.StartedOn,
        });
        return items;
    }

    private static ApplicationWorkspaceCaseSlaDashboard BuildSlaFromChrome(
        ApplicationWorkspaceCaseChrome chrome,
        IReadOnlyList<ApplicationWorkspaceCaseProgressStep> progressSteps)
    {
        var remaining = chrome.SlaDaysRemaining ?? 12;
        var current = progressSteps.FirstOrDefault(s => s.State == "current");
        return new ApplicationWorkspaceCaseSlaDashboard
        {
            IsTerminal = false,
            ProcessOutcome = "inprocess",
            CaseStatus = remaining <= 10 ? "Due soon" : "On track",
            CaseDaysRemaining = remaining,
            TotalSlaDays = 45,
            ElapsedDays = 33,
            CurrentStepDaysRemaining = current?.SlaDaysRemaining ?? remaining,
            CurrentStepDueDate = current?.SlaTargetDate ?? "22 Aug 2026",
            CurrentStepLabel = current?.Label ?? "Current step",
            StartedOn = chrome.StartedOn,
            MinistryDueDate = "22 Aug 2026",
            ExpectedCompletionDate = "15 Sep 2026",
            MigrationSlaLabel = "45 days",
            ProfileSlaSource = chrome.ProfileTemplateName,
            AlertMessage = "Ministry review deadline approaching. Due in 8 days on 22 Aug 2026. Ensure all reviews and required actions are completed on time.",
            Deadlines =
            [
                new() { Step = "ApplicationProfileInstance received", DueDate = chrome.StartedOn, DaysLeft = "—", Status = "completed" },
                new() { Step = "Document check", DueDate = "14 Aug 2026", DaysLeft = "2", Status = "completed" },
                new() { Step = "Ministry review", DueDate = "22 Aug 2026", DaysLeft = "8", Status = "inprogress", IsCurrent = true },
                new() { Step = "Decision", DueDate = "05 Sep 2026", DaysLeft = "22", Status = "pending" },
                new() { Step = "Finalization", DueDate = "15 Sep 2026", DaysLeft = "35", Status = "pending" },
            ],
        };
    }

    private static ApplicationWorkspaceCaseSummaryTile Tile(
        string label,
        string value,
        string tone,
        string glyph,
        ApplicationWorkspaceCaseSummaryFillState fillState = ApplicationWorkspaceCaseSummaryFillState.Default,
        string key = "") =>
        new()
        {
            Key = key,
            Label = label,
            Value = string.IsNullOrWhiteSpace(value) ? "—" : value,
            Tone = tone,
            Glyph = glyph,
            FillState = fillState,
        };

    private static IReadOnlyList<ApplicationWorkspaceCaseLinkedTile> BuildLinkedTiles(
        ApplicationProfileInstance? application,
        IReadOnlyList<ApplicationProfileInstancePersonResolvedLink> rosterLinks,
        IReadOnlyList<ApplicationWorkspaceTab> tabs,
        IReadOnlyList<ApplicationWorkspaceCasePerson> people)
    {
        if (application != null)
        {
            var tiles = new List<ApplicationWorkspaceCaseLinkedTile>();
            var toneIndex = 0;
            foreach (var def in ApplicationWorkspaceLinkedRecordsCatalog.Definitions)
            {
                if (!ApplicationWorkspaceLinkedRecordsCatalog.IsConfigured(application, def.Kind))
                    continue;

                // Invitation stay is Case Address 1/2 — omit Address from overview tiles (People & links keep it).
                if (def.Kind == ApplicationProfileInstancePersonLinkKind.AddressOfResidence
                    && ApplicationProfileInvitationAddressPolicy.CollectsInvitationStay(application.ApplicationProfile))
                    continue;

                var addressSlots = def.Kind == ApplicationProfileInstancePersonLinkKind.AddressOfResidence
                    && ApplicationProfilePersonAddressMaxCount.For(application) >= 2;
                var expected = people.Sum(p =>
                {
                    if (addressSlots)
                    {
                        var slot1 = p.Records.FirstOrDefault(r =>
                            string.Equals(r.Key, def.PersonRecordKey + ":1", StringComparison.OrdinalIgnoreCase));
                        return slot1 is { IsCaptionOnly: false } ? slot1.ExpectedCount : 0;
                    }

                    var record = p.Records.FirstOrDefault(r =>
                        string.Equals(r.Key, def.PersonRecordKey, StringComparison.OrdinalIgnoreCase));
                    if (record == null || record.IsCaptionOnly)
                        return 0;
                    return record.ExpectedCount;
                });
                if (expected == 0 && people.Count == 0)
                {
                    expected = Math.Max(
                        ApplicationProfilePersonLastCount.For(application, def.Kind),
                        1);
                }

                var count = people.Sum(p =>
                {
                    if (addressSlots)
                    {
                        var slot1 = p.Records.FirstOrDefault(r =>
                            string.Equals(r.Key, def.PersonRecordKey + ":1", StringComparison.OrdinalIgnoreCase));
                        return slot1 is { IsCaptionOnly: false } ? slot1.Count : 0;
                    }

                    var record = p.Records.FirstOrDefault(r =>
                        string.Equals(r.Key, def.PersonRecordKey, StringComparison.OrdinalIgnoreCase));
                    if (record == null || record.IsCaptionOnly)
                        return 0;
                    return record.Count;
                });
                tiles.Add(new ApplicationWorkspaceCaseLinkedTile
                {
                    TabKey = def.TabKey,
                    Label = def.Label,
                    Count = count,
                    ExpectedCount = expected,
                    Tone = LinkedTones[toneIndex % LinkedTones.Length],
                    Glyph = def.Glyph,
                });
                toneIndex++;
            

                if (def.Kind == ApplicationProfileInstancePersonLinkKind.WorkPermitItem
                    && ShowWorkPermitLocationOverviewTile(application))
                {
                    var locExpected = people.Sum(p =>
                    {
                        var record = p.Records.FirstOrDefault(r =>
                            string.Equals(r.Key, "wp-location", StringComparison.OrdinalIgnoreCase));
                        return record?.ExpectedCount ?? 0;
                    });
                    var locCount = people.Sum(p =>
                    {
                        var record = p.Records.FirstOrDefault(r =>
                            string.Equals(r.Key, "wp-location", StringComparison.OrdinalIgnoreCase));
                        return record?.Count ?? 0;
                    });
                    if (locExpected == 0 && people.Count == 0)
                        locExpected = 1;
                    tiles.Add(new ApplicationWorkspaceCaseLinkedTile
                    {
                        TabKey = "wp-location",
                        Label = "Work permit location",
                        Count = locCount,
                        ExpectedCount = locExpected,
                        Tone = LinkedTones[toneIndex % LinkedTones.Length],
                        Glyph = "📍",
                    });
                    toneIndex++;
                }
                if (def.Kind == ApplicationProfileInstancePersonLinkKind.BorderZoneItem
                    && CaseBorderZoneLocationCopy.ShowInLinkReview(application))
                {
                    var locExpected = people.Sum(p =>
                    {
                        var record = p.Records.FirstOrDefault(r =>
                            string.Equals(r.Key, "bz-location", StringComparison.OrdinalIgnoreCase));
                        return record?.ExpectedCount ?? 0;
                    });
                    var locCount = people.Sum(p =>
                    {
                        var record = p.Records.FirstOrDefault(r =>
                            string.Equals(r.Key, "bz-location", StringComparison.OrdinalIgnoreCase));
                        return record?.Count ?? 0;
                    });
                    if (locExpected == 0 && people.Count == 0)
                        locExpected = 1;
                    tiles.Add(new ApplicationWorkspaceCaseLinkedTile
                    {
                        TabKey = "bz-location",
                        Label = "Border zone location",
                        Count = locCount,
                        ExpectedCount = locExpected,
                        Tone = LinkedTones[toneIndex % LinkedTones.Length],
                        Glyph = "📍",
                    });
                    toneIndex++;
                }
            }

            if (ShowWorkPermitLocationOverviewTile(application)
                && !tiles.Any(t => string.Equals(t.TabKey, "wp-location", StringComparison.OrdinalIgnoreCase)))
            {
                var locExpected = people.Sum(p =>
                {
                    var record = p.Records.FirstOrDefault(r =>
                        string.Equals(r.Key, "wp-location", StringComparison.OrdinalIgnoreCase));
                    return record?.ExpectedCount ?? 0;
                });
                var locCount = people.Sum(p =>
                {
                    var record = p.Records.FirstOrDefault(r =>
                        string.Equals(r.Key, "wp-location", StringComparison.OrdinalIgnoreCase));
                    return record?.Count ?? 0;
                });
                if (locExpected == 0 && people.Count == 0)
                    locExpected = 1;
                tiles.Add(new ApplicationWorkspaceCaseLinkedTile
                {
                    TabKey = "wp-location",
                    Label = "Work permit location",
                    Count = locCount,
                    ExpectedCount = locExpected,
                    Tone = LinkedTones[toneIndex % LinkedTones.Length],
                    Glyph = "📍",
                });
                toneIndex++;
            }

            if (CaseVisaBorderZoneLocationCopy.ShowInLinkReview(application)
                && !tiles.Any(t => string.Equals(t.TabKey, "visa-bz-location", StringComparison.OrdinalIgnoreCase)))
            {
                var locExpected = people.Sum(p =>
                {
                    var record = p.Records.FirstOrDefault(r =>
                        string.Equals(r.Key, "visa-bz-location", StringComparison.OrdinalIgnoreCase));
                    return record?.ExpectedCount ?? 0;
                });
                var locCount = people.Sum(p =>
                {
                    var record = p.Records.FirstOrDefault(r =>
                        string.Equals(r.Key, "visa-bz-location", StringComparison.OrdinalIgnoreCase));
                    return record?.Count ?? 0;
                });
                if (locExpected == 0 && people.Count == 0)
                    locExpected = 1;
                tiles.Add(new ApplicationWorkspaceCaseLinkedTile
                {
                    TabKey = "visa-bz-location",
                    Label = "Border zone location",
                    Count = locCount,
                    ExpectedCount = locExpected,
                    Tone = LinkedTones[toneIndex % LinkedTones.Length],
                    Glyph = "📍",
                });
            }
            return tiles;
        }

        var fallback = new List<ApplicationWorkspaceCaseLinkedTile>();
        var fallbackTone = 0;
        foreach (var tab in tabs.Where(t => t.Visible && t.Key != "person"))
        {
            fallback.Add(new ApplicationWorkspaceCaseLinkedTile
            {
                TabKey = tab.Key,
                Label = tab.Label,
                Count = tab.Rows.Count,
                Tone = LinkedTones[fallbackTone % LinkedTones.Length],
                Glyph = ApplicationWorkspaceLinkedRecordsCatalog.GlyphForTabKey(tab.Key),
            });
            fallbackTone++;
        }

        return fallback;
    }

    /// <summary>
    /// Overview Linked Records: WP location tile only when the case produces a work permit or work location.
    /// Invitation-only profiles may still show the Case field / People row via ShowInLinkReview.
    /// </summary>
    private static bool ShowWorkPermitLocationOverviewTile(ApplicationProfileInstance? application)
    {
        var profile = application?.ApplicationProfile;
        if (profile == null || !CaseWorkPermitLocationCopy.ShowInLinkReview(application))
            return false;
        return profile.ProduceWorkPermit || profile.ProduceWorkLocation;
    }

    private static IReadOnlyList<ApplicationWorkspaceCaseIssuedTile> BuildIssuedTiles(
        ApplicationProfileInstance? application,
        IObjectSpace? objectSpace,
        int rosterCount,
        bool includeRows)
    {
        if (application == null)
            return Array.Empty<ApplicationWorkspaceCaseIssuedTile>();

        var tiles = new List<ApplicationWorkspaceCaseIssuedTile>();
        foreach (var def in ApplicationWorkspaceIssuedRecordsCatalog.Definitions)
        {
            if (!def.IsVisible(application))
                continue;

            var rows = includeRows
                ? LoadIssuedRows(application, objectSpace, def.Key)
                : Array.Empty<ApplicationWorkspaceCaseIssuedRow>();
            var headerCount = includeRows
                ? rows.Select(r => r.Id).Distinct().Count()
                : CountIssuedHeaders(objectSpace, application, def.Key);
            tiles.Add(new ApplicationWorkspaceCaseIssuedTile
            {
                Key = def.Key,
                Label = def.Label,
                Count = headerCount,
                CoverageCount = ApplicationWorkspaceIssuedResultOverview.CountCoveredPeople(
                    def.Key,
                    application,
                    objectSpace,
                    headerCount),
                ExpectedCount = ApplicationWorkspaceIssuedResultOverview.ExpectedFor(def.IsOptional, rosterCount),
                IsOptional = def.IsOptional,
                Tone = def.Tone,
                Glyph = def.Glyph,
                AddCaption = def.AddCaption,
                NewCaption = def.NewCaption,
                PanelTitle = def.PanelTitle,
                EmptyHint = def.EmptyHint,
                Rows = rows,
                ColumnKeys = IssuedColumnKeys(def.Key),
            });
        }

        return tiles;
    }

    private static int CountIssuedHeaders(
        IObjectSpace? objectSpace,
        ApplicationProfileInstance application,
        string key)
    {
        if (objectSpace == null || application.ID == Guid.Empty)
            return 0;

        var id = application.ID;
        if (string.Equals(key, ApplicationWorkspaceIssuedRecordsCatalog.Invitation, StringComparison.OrdinalIgnoreCase))
        {
            return objectSpace.GetObjectsQuery<Invitation>().Count(i =>
                i.ApplicationProfileInstance != null && i.ApplicationProfileInstance.ID == id);
        }

        if (string.Equals(key, ApplicationWorkspaceIssuedRecordsCatalog.WorkPermit, StringComparison.OrdinalIgnoreCase))
        {
            return objectSpace.GetObjectsQuery<WorkPermit>().Count(w =>
                w.ApplicationProfileInstance != null && w.ApplicationProfileInstance.ID == id);
        }

        if (string.Equals(key, ApplicationWorkspaceIssuedRecordsCatalog.BorderZone, StringComparison.OrdinalIgnoreCase))
        {
            return objectSpace.GetObjectsQuery<BorderZone>().Count(z =>
                z.ApplicationProfileInstance != null && z.ApplicationProfileInstance.ID == id);
        }

        if (string.Equals(key, ApplicationWorkspaceIssuedRecordsCatalog.WorkPermitLocationGrant, StringComparison.OrdinalIgnoreCase))
        {
            return objectSpace.GetObjectsQuery<WorkPermitLocationGrant>().Count(g =>
                g.ApplicationProfileInstance != null && g.ApplicationProfileInstance.ID == id);
        }

        if (string.Equals(key, ApplicationWorkspaceIssuedRecordsCatalog.Rejection, StringComparison.OrdinalIgnoreCase))
        {
            return objectSpace.GetObjectsQuery<Rejection>().Count(r =>
                r.ApplicationProfileInstance != null && r.ApplicationProfileInstance.ID == id);
        }

        if (string.Equals(key, ApplicationWorkspaceIssuedRecordsCatalog.IssuedVisa, StringComparison.OrdinalIgnoreCase))
        {
            return objectSpace.GetObjectsQuery<Visa>().Count(v =>
                v.IssuingApplicationProfileInstance != null && v.IssuingApplicationProfileInstance.ID == id);
        }

        return 0;
    }

    private static IReadOnlyList<ApplicationWorkspaceCaseIssuedRow> LoadIssuedRows(
        ApplicationProfileInstance application,
        IObjectSpace? objectSpace,
        string key)
    {
        switch (key)
        {
            case ApplicationWorkspaceIssuedRecordsCatalog.Invitation:
                var invitations = objectSpace != null
                    ? objectSpace.GetObjectsQuery<Invitation>()
                        .Where(i => i.ApplicationProfileInstance != null
                            && i.ApplicationProfileInstance.ID == application.ID)
                        .ToList()
                    : application.Invitations?.ToList() ?? [];
                if (invitations.Count == 0)
                    return [];
                var invitationCopyIds = HeaderIdsWithCopies(
                    objectSpace,
                    () => objectSpace!.GetObjectsQuery<InvitationDocument>()
                        .Where(d => d.Invitation != null
                            && d.Invitation.ApplicationProfileInstance != null
                            && d.Invitation.ApplicationProfileInstance.ID == application.ID
                            && d.File != null)
                        .Select(d => d.Invitation.ID)
                        .ToList(),
                    invitations.SelectMany(i => i.Documents ?? Array.Empty<InvitationDocument>()));
                return ExpandInvitationRows(application, objectSpace, invitations, invitationCopyIds);
            case ApplicationWorkspaceIssuedRecordsCatalog.WorkPermit:
                var permits = objectSpace != null
                    ? objectSpace.GetObjectsQuery<WorkPermit>()
                        .Where(w => w.ApplicationProfileInstance != null
                            && w.ApplicationProfileInstance.ID == application.ID)
                        .ToList()
                    : application.WorkPermits?.ToList() ?? [];
                if (permits.Count == 0)
                    return [];
                var permitCopyIds = HeaderIdsWithCopies(
                    objectSpace,
                    () => objectSpace!.GetObjectsQuery<WorkPermitDocument>()
                        .Where(d => d.WorkPermit != null
                            && d.WorkPermit.ApplicationProfileInstance != null
                            && d.WorkPermit.ApplicationProfileInstance.ID == application.ID
                            && d.File != null)
                        .Select(d => d.WorkPermit.ID)
                        .ToList(),
                    permits.SelectMany(w => w.Documents ?? Array.Empty<WorkPermitDocument>()));
                return ExpandWorkPermitRows(application, objectSpace, permits, permitCopyIds);
            case ApplicationWorkspaceIssuedRecordsCatalog.BorderZone:
                var zones = objectSpace != null
                    ? objectSpace.GetObjectsQuery<BorderZone>()
                        .Where(z => z.ApplicationProfileInstance != null
                            && z.ApplicationProfileInstance.ID == application.ID)
                        .ToList()
                    : application.BorderZones?.ToList() ?? [];
                if (zones.Count == 0)
                    return [];
                var zoneCopyIds = HeaderIdsWithCopies(
                    objectSpace,
                    () => objectSpace!.GetObjectsQuery<BorderZoneDocument>()
                        .Where(d => d.BorderZone != null
                            && d.BorderZone.ApplicationProfileInstance != null
                            && d.BorderZone.ApplicationProfileInstance.ID == application.ID
                            && d.File != null)
                        .Select(d => d.BorderZone.ID)
                        .ToList(),
                    zones.SelectMany(z => z.Documents ?? Array.Empty<BorderZoneDocument>()));
                return ExpandBorderZoneRows(application, objectSpace, zones, zoneCopyIds);
            case ApplicationWorkspaceIssuedRecordsCatalog.WorkPermitLocationGrant:
                var grants = objectSpace != null
                    ? objectSpace.GetObjectsQuery<WorkPermitLocationGrant>()
                        .Where(g => g.ApplicationProfileInstance != null
                            && g.ApplicationProfileInstance.ID == application.ID)
                        .ToList()
                    : application.WorkPermitLocationGrants?.ToList() ?? [];
                if (grants.Count == 0)
                    return [];
                var grantCopyIds = HeaderIdsWithCopies(
                    objectSpace,
                    () => objectSpace!.GetObjectsQuery<WorkPermitLocationGrantDocument>()
                        .Where(d => d.Grant != null
                            && d.Grant.ApplicationProfileInstance != null
                            && d.Grant.ApplicationProfileInstance.ID == application.ID
                            && d.File != null)
                        .Select(d => d.Grant.ID)
                        .ToList(),
                    grants.SelectMany(g => g.Documents ?? Array.Empty<WorkPermitLocationGrantDocument>()));
                return ExpandWorkPermitLocationGrantRows(application, objectSpace, grants, grantCopyIds);
            case ApplicationWorkspaceIssuedRecordsCatalog.Rejection:
                var rejections = objectSpace != null
                    ? objectSpace.GetObjectsQuery<Rejection>()
                        .Where(r => r.ApplicationProfileInstance != null
                            && r.ApplicationProfileInstance.ID == application.ID)
                        .ToList()
                    : application.Rejections?.ToList() ?? [];
                if (rejections.Count == 0)
                    return [];
                var rejectionCopyIds = HeaderIdsWithCopies(
                    objectSpace,
                    () => objectSpace!.GetObjectsQuery<RejectionDocument>()
                        .Where(d => d.Rejection != null
                            && d.Rejection.ApplicationProfileInstance != null
                            && d.Rejection.ApplicationProfileInstance.ID == application.ID
                            && d.File != null)
                        .Select(d => d.Rejection.ID)
                        .ToList(),
                    rejections.SelectMany(r => r.Documents ?? Array.Empty<RejectionDocument>()));
                return ExpandRejectionRows(application, objectSpace, rejections, rejectionCopyIds);
            case ApplicationWorkspaceIssuedRecordsCatalog.IssuedVisa:
                var visas = objectSpace != null
                    ? objectSpace.GetObjectsQuery<Visa>()
                        .Where(v => v.IssuingApplicationProfileInstance != null
                            && v.IssuingApplicationProfileInstance.ID == application.ID)
                        .ToList()
                    : application.IssuedVisas?.ToList() ?? [];
                if (visas.Count == 0)
                    return [];
                var visaCopyIds = HeaderIdsWithCopies(
                    objectSpace,
                    () => objectSpace!.GetObjectsQuery<VisaDocument>()
                        .Where(d => d.Visa != null
                            && d.Visa.IssuingApplicationProfileInstance != null
                            && d.Visa.IssuingApplicationProfileInstance.ID == application.ID
                            && d.File != null)
                        .Select(d => d.Visa.ID)
                        .ToList(),
                    visas.SelectMany(v => v.Documents ?? Array.Empty<VisaDocument>()));
                return visas
                    .OrderByDescending(v => v.IssueDate)
                    .Select(v =>
                    {
                        var person = v.Passport?.Person;
                        var personName = person?.FullName;
                        var passportNumber = v.Passport?.PassportNumber;
                        return Row(
                            v.ID,
                            v.VisaNumber,
                            JoinIssuedParts(personName, passportNumber, FormatIssuedDate(v.IssueDate)),
                            visaCopyIds.Contains(v.ID),
                            [
                                Cell(personName),
                                Cell(passportNumber),
                                Cell(v.VisaNumber),
                                Cell(v.VisaType?.LocalizedDisplayName),
                                Cell(v.VisaCategory?.LocalizedDisplayName),
                                Cell(FormatIssuedDate(v.IssueDate)),
                                Cell(FormatIssuedDate(v.StartDate)),
                                Cell(FormatIssuedDate(v.ExpirationDate)),
                                Cell(v.ProcessNumber),
                            ]);
                    })
                    .ToList();
            default:
                return Array.Empty<ApplicationWorkspaceCaseIssuedRow>();
        }
    }

    private static IReadOnlyList<string> IssuedColumnKeys(string key) => key switch
    {
        ApplicationWorkspaceIssuedRecordsCatalog.Invitation => IssuedInvitationColumnKeys,
        ApplicationWorkspaceIssuedRecordsCatalog.WorkPermit => IssuedWorkPermitColumnKeys,
        ApplicationWorkspaceIssuedRecordsCatalog.BorderZone => IssuedBorderZoneColumnKeys,
        ApplicationWorkspaceIssuedRecordsCatalog.WorkPermitLocationGrant => IssuedWorkPermitLocationGrantColumnKeys,
        ApplicationWorkspaceIssuedRecordsCatalog.Rejection => IssuedRejectionColumnKeys,
        ApplicationWorkspaceIssuedRecordsCatalog.IssuedVisa => IssuedVisaColumnKeys,
        _ => [],
    };

    private static readonly string[] IssuedInvitationColumnKeys =
    [
        "ApplicationProfileInstance.Issued.InvitationNumber",
        "ApplicationProfile.Field.VisaCategory",
        "ApplicationProfile.Field.VisaPeriod",
        "ApplicationProfileInstance.Issued.IssuedDate",
        "ApplicationProfileInstance.Issued.ExpirationDate",
        "ApplicationProfileInstance.Issued.PersonCount",
        "ApplicationProfileInstance.Issued.CopyAvailable",
    ];

    private static readonly string[] IssuedWorkPermitColumnKeys =
    [
        "ApplicationProfileInstance.Issued.WorkPermitNumber",
        "ApplicationProfileInstance.Issued.IssuedDate",
        "ApplicationProfileInstance.Issued.PersonCount",
        "ApplicationProfileInstance.Issued.CopyAvailable",
    ];

    private static readonly string[] IssuedBorderZoneColumnKeys =
    [
        "ApplicationProfileInstance.Issued.BorderZoneNumber",
        "ApplicationProfileInstance.Issued.Start",
        "ApplicationProfileInstance.Issued.Expiration",
        "ApplicationProfileInstance.Issued.PersonCount",
        "ApplicationProfileInstance.Issued.CopyAvailable",
    ];
    private static readonly string[] IssuedWorkPermitLocationGrantColumnKeys =
    [
        "ApplicationProfileInstance.Issued.GrantNumber",
        "ApplicationProfileInstance.Issued.IssuedDate",
        "ApplicationProfileInstance.Issued.SourceWorkPermit",
        "ApplicationProfileInstance.Issued.PersonCount",
        "ApplicationProfileInstance.Issued.CopyAvailable",
    ];

    private static readonly string[] IssuedRejectionColumnKeys =
    [
        "ApplicationProfileInstance.Issued.RejectedDocumentNumber",
        "ApplicationProfileInstance.Issued.IssuedDate",
        "ApplicationProfileInstance.Issued.Reason",
        "ApplicationProfileInstance.Issued.PersonCount",
        "ApplicationProfileInstance.Issued.CopyAvailable",
    ];

    private static readonly string[] IssuedVisaColumnKeys =
    [
        "ApplicationProfileInstance.Issued.Person",
        "ApplicationProfile.Person.Passport",
        "ApplicationProfileInstance.Issued.VisaNumber",
        "ApplicationProfile.Field.VisaType",
        "ApplicationProfile.Field.VisaCategory",
        "ApplicationProfileInstance.Issued.IssuedDate",
        "ApplicationProfileInstance.Issued.Start",
        "ApplicationProfileInstance.Issued.Expiration",
        "ApplicationProfile.Field.ProcessNumber",
    ];

    private static IReadOnlyList<ApplicationWorkspaceCaseIssuedRow> ExpandInvitationRows(
        ApplicationProfileInstance application,
        IObjectSpace? objectSpace,
        IReadOnlyList<Invitation> invitations,
        HashSet<Guid> copyIds)
    {
        var peopleByHeader = CountPeopleByHeader(
            objectSpace != null && application.ID != Guid.Empty
                ? objectSpace.GetObjectsQuery<InvitationItem>()
                    .Where(i => i.Invitation != null
                        && i.Invitation.ApplicationProfileInstance != null
                        && i.Invitation.ApplicationProfileInstance.ID == application.ID)
                    .Select(i => new { HeaderId = i.Invitation!.ID, PersonId = i.Person != null ? i.Person.ID : Guid.Empty })
                    .ToList()
                    .Select(x => (x.HeaderId, x.PersonId))
                : invitations.SelectMany(h => (h.InvitationItems ?? Array.Empty<InvitationItem>())
                    .Select(i => (h.ID, i.Person?.ID ?? Guid.Empty))));

        return invitations
            .OrderByDescending(i => i.IssuedDate)
            .Select(i =>
            {
                var hasCopy = copyIds.Contains(i.ID);
                var people = peopleByHeader.GetValueOrDefault(i.ID);
                return Row(
                    i.ID,
                    i.InvitationNumber,
                    FormatIssuedDate(i.IssuedDate),
                    hasCopy,
                    [
                        Cell(i.InvitationNumber),
                        Cell(i.VisaCategory?.LocalizedDisplayName),
                        Cell(i.VisaPeriod?.LocalizedDisplayName),
                        Cell(FormatIssuedDate(i.IssuedDate)),
                        Cell(FormatIssuedDate(i.ExpirationDate)),
                        people.ToString(CultureInfo.CurrentUICulture),
                        CopyAvailableCell(hasCopy),
                    ]);
            })
            .ToList();
    }

    private static IReadOnlyList<ApplicationWorkspaceCaseIssuedRow> ExpandWorkPermitRows(
        ApplicationProfileInstance application,
        IObjectSpace? objectSpace,
        IReadOnlyList<WorkPermit> permits,
        HashSet<Guid> copyIds)
    {
        var peopleLines = LoadWorkPermitPeople(application, objectSpace, permits);
        var peopleByHeader = CountPeopleByHeader(peopleLines.Select(line => (line.HeaderId, line.PersonId)));

        return permits
            .OrderByDescending(w => w.IssuedDate)
            .Select(w =>
            {
                var hasCopy = copyIds.Contains(w.ID);
                var people = peopleByHeader.GetValueOrDefault(w.ID);
                return Row(
                    w.ID,
                    w.WorkPermitNumber,
                    FormatIssuedDate(w.IssuedDate),
                    hasCopy,
                    [
                        Cell(w.WorkPermitNumber),
                        Cell(FormatIssuedDate(w.IssuedDate)),
                        people.ToString(CultureInfo.CurrentUICulture),
                        CopyAvailableCell(hasCopy),
                    ],
                    peopleLines
                        .Where(line => line.HeaderId == w.ID)
                        .OrderBy(line => line.PersonName, StringComparer.CurrentCultureIgnoreCase)
                        .Select(line => new ApplicationWorkspaceWorkPermitPersonLine
                        {
                            PersonName = Cell(line.PersonName),
                            ItemNumber = Cell(line.ItemNumber),
                            AsNumber = Cell(line.AsNumber),
                            PassportNumber = Cell(line.PassportNumber),
                            Start = Cell(line.Start),
                            End = Cell(line.End),
                            Locations = Cell(line.Locations),
                        })
                        .ToList());
            })
            .ToList();
    }

    private readonly record struct WorkPermitPersonSource(
        Guid HeaderId,
        Guid PersonId,
        string PersonName,
        string ItemNumber,
        string AsNumber,
        string PassportNumber,
        string Start,
        string End,
        string Locations);

    private static List<WorkPermitPersonSource> LoadWorkPermitPeople(
        ApplicationProfileInstance application,
        IObjectSpace? objectSpace,
        IReadOnlyList<WorkPermit> permits)
    {
        if (objectSpace != null && application.ID != Guid.Empty)
        {
            return objectSpace.GetObjectsQuery<WorkPermitItem>()
                .Where(i => i.WorkPermit != null
                    && i.WorkPermit.ApplicationProfileInstance != null
                    && i.WorkPermit.ApplicationProfileInstance.ID == application.ID)
                .Select(i => new
                {
                    HeaderId = i.WorkPermit!.ID,
                    PersonId = i.Person != null ? i.Person.ID : Guid.Empty,
                    First = i.Person != null ? i.Person.FirstName : null,
                    Middle = i.Person != null ? i.Person.MiddleName : null,
                    Last = i.Person != null ? i.Person.LastName : null,
                    ItemNumber = i.WorkPermitNumber,
                    AsNumber = i.ASNumber,
                    Passport = i.Passport != null ? i.Passport.PassportNumber : null,
                    Start = i.StartDate,
                    End = i.ExpirationDate,
                    Locations = i.WorkPermittedLocations,
                })
                .ToList()
                .Select(i => new WorkPermitPersonSource(
                    i.HeaderId,
                    i.PersonId,
                    JoinIssuedParts(i.First, i.Middle, i.Last),
                    i.ItemNumber ?? string.Empty,
                    i.AsNumber ?? string.Empty,
                    i.Passport ?? string.Empty,
                    FormatIssuedDate(i.Start),
                    FormatIssuedDate(i.End),
                    i.Locations ?? string.Empty))
                .ToList();
        }

        return permits
            .SelectMany(permit => (permit.WorkPermitItems ?? Array.Empty<WorkPermitItem>())
                .Select(item => new WorkPermitPersonSource(
                    permit.ID,
                    item.Person?.ID ?? Guid.Empty,
                    item.Person?.FullName ?? string.Empty,
                    item.WorkPermitNumber ?? string.Empty,
                    item.ASNumber ?? string.Empty,
                    item.Passport?.PassportNumber ?? string.Empty,
                    FormatIssuedDate(item.StartDate),
                    FormatIssuedDate(item.ExpirationDate),
                    item.WorkPermittedLocations ?? string.Empty)))
            .ToList();
    }

    
    private static IReadOnlyList<ApplicationWorkspaceCaseIssuedRow> ExpandWorkPermitLocationGrantRows(
        ApplicationProfileInstance application,
        IObjectSpace? objectSpace,
        IReadOnlyList<WorkPermitLocationGrant> grants,
        HashSet<Guid> copyIds)
    {
        var peopleByHeader = CountPeopleByHeader(
            objectSpace != null && application.ID != Guid.Empty
                ? objectSpace.GetObjectsQuery<WorkPermitLocationGrantItem>()
                    .Where(i => i.Grant != null
                        && i.Grant.ApplicationProfileInstance != null
                        && i.Grant.ApplicationProfileInstance.ID == application.ID)
                    .Select(i => new { HeaderId = i.Grant!.ID, PersonId = i.Person != null ? i.Person.ID : Guid.Empty })
                    .ToList()
                    .Select(x => (x.HeaderId, x.PersonId))
                : grants.SelectMany(h => (h.Items ?? Array.Empty<WorkPermitLocationGrantItem>())
                    .Select(i => (h.ID, i.Person?.ID ?? Guid.Empty))));

        return grants
            .OrderByDescending(g => g.IssuedDate)
            .ThenBy(g => g.GrantNumber)
            .Select(g =>
            {
                var hasCopy = copyIds.Contains(g.ID);
                var people = peopleByHeader.GetValueOrDefault(g.ID);
                var sourceWp = g.SourceWorkPermit?.WorkPermitNumber?.Trim() ?? string.Empty;
                return Row(
                    g.ID,
                    g.GrantNumber,
                    FormatIssuedDate(g.IssuedDate),
                    hasCopy,
                    [
                        Cell(g.GrantNumber),
                        Cell(FormatIssuedDate(g.IssuedDate)),
                        Cell(string.IsNullOrWhiteSpace(sourceWp) ? "—" : sourceWp),
                        people.ToString(CultureInfo.CurrentUICulture),
                        CopyAvailableCell(hasCopy),
                    ]);
            })
            .ToList();
    }private static IReadOnlyList<ApplicationWorkspaceCaseIssuedRow> ExpandBorderZoneRows(
        ApplicationProfileInstance application,
        IObjectSpace? objectSpace,
        IReadOnlyList<BorderZone> zones,
        HashSet<Guid> copyIds)
    {
        var peopleByHeader = CountPeopleByHeader(
            objectSpace != null && application.ID != Guid.Empty
                ? objectSpace.GetObjectsQuery<BorderZoneItem>()
                    .Where(i => i.BorderZone != null
                        && i.BorderZone.ApplicationProfileInstance != null
                        && i.BorderZone.ApplicationProfileInstance.ID == application.ID)
                    .Select(i => new { HeaderId = i.BorderZone!.ID, PersonId = i.Person != null ? i.Person.ID : Guid.Empty })
                    .ToList()
                    .Select(x => (x.HeaderId, x.PersonId))
                : zones.SelectMany(h => (h.BorderZoneItems ?? Array.Empty<BorderZoneItem>())
                    .Select(i => (h.ID, i.Person?.ID ?? Guid.Empty))));

        return zones
            .OrderByDescending(z => z.StartDate)
            .Select(z =>
            {
                var hasCopy = copyIds.Contains(z.ID);
                var people = peopleByHeader.GetValueOrDefault(z.ID);
                return Row(
                    z.ID,
                    z.BorderZoneNumber,
                    FormatIssuedDate(z.StartDate),
                    hasCopy,
                    [
                        Cell(z.BorderZoneNumber),
                        Cell(FormatIssuedDate(z.StartDate)),
                        Cell(FormatIssuedDate(z.ExpirationDate)),
                        people.ToString(CultureInfo.CurrentUICulture),
                        CopyAvailableCell(hasCopy),
                    ]);
            })
            .ToList();
    }

    private static IReadOnlyList<ApplicationWorkspaceCaseIssuedRow> ExpandRejectionRows(
        ApplicationProfileInstance application,
        IObjectSpace? objectSpace,
        IReadOnlyList<Rejection> rejections,
        HashSet<Guid> copyIds)
    {
        var peopleByHeader = CountPeopleByHeader(
            objectSpace != null && application.ID != Guid.Empty
                ? objectSpace.GetObjectsQuery<RejectionItem>()
                    .Where(i => i.Rejection != null
                        && i.Rejection.ApplicationProfileInstance != null
                        && i.Rejection.ApplicationProfileInstance.ID == application.ID)
                    .Select(i => new { HeaderId = i.Rejection!.ID, PersonId = i.Person != null ? i.Person.ID : Guid.Empty })
                    .ToList()
                    .Select(x => (x.HeaderId, x.PersonId))
                : rejections.SelectMany(h => (h.RejectionItems ?? Array.Empty<RejectionItem>())
                    .Select(i => (h.ID, i.Person?.ID ?? Guid.Empty))));

        return rejections
            .OrderByDescending(r => r.Date)
            .Select(r =>
            {
                var hasCopy = copyIds.Contains(r.ID);
                var people = peopleByHeader.GetValueOrDefault(r.ID);
                return Row(
                    r.ID,
                    r.RejectedDocNumber,
                    FormatIssuedDate(r.Date),
                    hasCopy,
                    [
                        Cell(r.RejectedDocNumber),
                        Cell(FormatIssuedDate(r.Date)),
                        Cell(r.Reason),
                        people.ToString(CultureInfo.CurrentUICulture),
                        CopyAvailableCell(hasCopy),
                    ]);
            })
            .ToList();
    }

    private static Dictionary<Guid, int> CountPeopleByHeader(IEnumerable<(Guid HeaderId, Guid PersonId)> lines)
    {
        var counts = new Dictionary<Guid, int>();
        foreach (var group in lines.Where(x => x.HeaderId != Guid.Empty).GroupBy(x => x.HeaderId))
        {
            counts[group.Key] = group
                .Select(x => x.PersonId)
                .Where(id => id != Guid.Empty)
                .Distinct()
                .Count();
        }

        return counts;
    }

    private static string CopyAvailableCell(bool hasCopy) =>
        hasCopy
            ? VisaUiMessages.Get("ApplicationProfile.Overview.Yes")
            : VisaUiMessages.Get("ApplicationProfileInstance.Issued.None");

    private static ApplicationWorkspaceCaseIssuedRow Row(
        Guid id,
        string? title,
        string subtitle,
        bool hasCopy = false,
        IReadOnlyList<string>? cells = null,
        IReadOnlyList<ApplicationWorkspaceWorkPermitPersonLine>? workPermitPeople = null) =>
        new()
        {
            Id = id,
            Title = string.IsNullOrWhiteSpace(title) ? "—" : title.Trim(),
            Subtitle = subtitle,
            HasCopy = hasCopy,
            Cells = cells ?? [],
            WorkPermitPeople = workPermitPeople ?? Array.Empty<ApplicationWorkspaceWorkPermitPersonLine>(),
        };

    private static string Cell(string? value) =>
        string.IsNullOrWhiteSpace(value) ? "—" : value.Trim();

    private static string JoinIssuedParts(params string?[] parts) =>
        string.Join(" · ", parts.Where(p => !string.IsNullOrWhiteSpace(p)));

    private static HashSet<Guid> HeaderIdsWithCopies(
        IObjectSpace? objectSpace,
        Func<IEnumerable<Guid>> queryWhenObjectSpace,
        IEnumerable<DocumentBase> fallbackDocuments)
    {
        if (objectSpace != null)
            return queryWhenObjectSpace().ToHashSet();

        return fallbackDocuments
            .Where(d => d?.File != null && d.File.Size > 0)
            .Select(d => d switch
            {
                InvitationDocument inv => inv.Invitation?.ID ?? Guid.Empty,
                WorkPermitDocument wp => wp.WorkPermit?.ID ?? Guid.Empty,
                RejectionDocument rj => rj.Rejection?.ID ?? Guid.Empty,
                BorderZoneDocument bz => bz.BorderZone?.ID ?? Guid.Empty,
                VisaDocument visa => visa.Visa?.ID ?? Guid.Empty,
                _ => Guid.Empty,
            })
            .Where(id => id != Guid.Empty)
            .ToHashSet();
    }

    private static string FormatIssuedDate(DateTime date) =>
        date == default
            ? string.Empty
            : date.ToString("dd MMM yyyy", CultureInfo.CurrentUICulture);

    private static string FormatIssuedDate(DateTime? date) =>
        date is { } value ? FormatIssuedDate(value) : string.Empty;

    private static void ApplySeretmezlikExclusions(
        IReadOnlyList<ApplicationWorkspaceCasePerson> people,
        ApplicationProfileInstance application,
        IObjectSpace? objectSpace)
    {
        Dictionary<Guid, ApplicationProfileInstanceExcludedPerson>? byPerson = null;
        if (objectSpace != null && application.ID != Guid.Empty)
            byPerson = ApplicationProfileInstanceExclusionQueries.GetExcludedPeople(objectSpace, application.ID);

        if (byPerson == null || byPerson.Count == 0)
        {
            byPerson = new Dictionary<Guid, ApplicationProfileInstanceExcludedPerson>();
            if (application.Exclusions != null)
            {
                foreach (var exclusion in application.Exclusions.OrderBy(e => e.LetterDate))
                {
                    if (exclusion?.People == null)
                        continue;
                    foreach (var row in exclusion.People)
                    {
                        var personId = row.PersonId != Guid.Empty
                            ? row.PersonId
                            : row.Person?.ID ?? Guid.Empty;
                        if (personId == Guid.Empty || byPerson.ContainsKey(personId))
                            continue;
                        byPerson[personId] = new ApplicationProfileInstanceExcludedPerson(
                            exclusion.ID,
                            exclusion.LetterNumber,
                            exclusion.LetterDate);
                    }
                }
            }
        }

        foreach (var person in people)
        {
            if (!byPerson.TryGetValue(person.PersonId, out var ex))
                continue;
            person.ExcludedLetterNumber = ex.LetterNumber;
            person.ExcludedLetterDate = ex.LetterDate;
            person.ExcludedMoreLetters = ex.MoreLetters;
            // Target People & links: keep master-data tiles; strip Inv / Visa / WP / BZ / Rejection.
            if (person.Records is { Count: > 0 })
            {
                person.Records = person.Records
                    .Where(r => !ApplicationWorkspaceLinkedRecordsCatalog.IsIssuanceTileHiddenWhenExcluded(r.Key))
                    .ToList();
            }
        }
    }

    private static IReadOnlyList<ApplicationWorkspaceCasePerson> BuildPeople(
        IReadOnlyDictionary<string, ApplicationWorkspaceTab> tabs,
        IReadOnlyList<string> peopleNames,
        ApplicationProfileInstance? application,
        IReadOnlyList<Person> rosterPeople,
        IReadOnlyList<ApplicationProfileInstancePersonResolvedLink> rosterLinks,
        ApplicationWorkspaceLinkableActiveCounts linkableCounts,
        bool linksLocked,
        IObjectSpace? objectSpace = null)
    {
        if (!tabs.TryGetValue("person", out var personTab) || personTab.Rows.Count == 0)
            return Array.Empty<ApplicationWorkspaceCasePerson>();


        var addressMax = application != null
            ? ApplicationProfilePersonAddressMaxCount.For(application)
            : 0;
        var address1Notes = application != null && objectSpace != null && addressMax >= 1
            ? CasePersonAddress2Note.LoadAddress1ForApplication(objectSpace, application)
            : new Dictionary<Guid, string>();
        var address2Notes = application != null && objectSpace != null && addressMax >= 2
            ? CasePersonAddress2Note.LoadForApplication(objectSpace, application)
            : new Dictionary<Guid, string>();

        var people = new List<ApplicationWorkspaceCasePerson>();
        for (var i = 0; i < personTab.Rows.Count; i++)
        {
            var row = personTab.Rows[i];
            var name = row.Count > 0 ? row[0] : "—";
            var role = row.Count > 1 ? row[1] : "—";
            var personId = i < personTab.RowPersonIds.Count ? personTab.RowPersonIds[i] : Guid.Empty;
            people.Add(new ApplicationWorkspaceCasePerson
            {
                Index = i,
                PersonId = personId,
                ApplicationProfileInstancePersonId = i < personTab.RowApplicationProfileInstancePersonIds.Count
                    ? personTab.RowApplicationProfileInstancePersonIds[i]
                    : Guid.Empty,
                Name = name,
                RoleLabel = FormatRoleLabel(role),
                PassportNumber = JoinCellsForPerson(tabs, "passport", name, 1),
                VisaNumber = JoinCellsForPerson(tabs, "visa", name, 1),
                WorkPermitNumber = JoinCellsForPerson(tabs, "wp", name, 1),
                Records = BuildPersonRecords(
                    application, rosterPeople, rosterLinks, tabs, name, personId, linkableCounts, linksLocked, address1Notes, address2Notes),
            });
        }

        if (people.Count == 0 && peopleNames.Count > 0)
        {
            for (var i = 0; i < peopleNames.Count; i++)
            {
                var name = peopleNames[i];
                var personId = i < rosterPeople.Count ? rosterPeople[i].ID : Guid.Empty;
                people.Add(new ApplicationWorkspaceCasePerson
                {
                    Index = i,
                    PersonId = personId,
                    Name = name,
                    RoleLabel = i == 0 ? "Primary applicant" : "Dependent",
                    Records = BuildPersonRecords(
                        application, rosterPeople, rosterLinks, tabs, name, personId, linkableCounts, linksLocked, address1Notes, address2Notes),
                });
            }
        }

        return people;
    }

    private static bool PersonHasResolvedAddress(
        ApplicationProfileInstance? application,
        Person? person,
        int slot)
    {
        if (application == null)
            return false;
        if (slot >= 2)
            return false;
        if (person == null || person.ID == Guid.Empty)
            return ApplicationProfileInstanceAddressResolver.GetInstanceSummaryAddress(application, slot) != null;

        return ApplicationProfileInstanceAddressResolver.ResolveAddressSlot(application, person, slot) != null;
    }

    private static bool PersonHasAddressNote(
        Guid personId,
        IReadOnlyDictionary<Guid, string> notes)
    {
        if (personId == Guid.Empty || notes == null || notes.Count == 0)
            return false;
        return notes.TryGetValue(personId, out var text)
            && !string.IsNullOrWhiteSpace(text)
            && !string.Equals(text.Trim(), "—", StringComparison.Ordinal);
    }

    private static bool PersonHasAddress2Note(
        Guid personId,
        IReadOnlyDictionary<Guid, string> address2Notes) =>
        PersonHasAddressNote(personId, address2Notes);

    private static string FormatRoleLabel(string role)
    {
        if (string.IsNullOrWhiteSpace(role) || role == "—")
            return "—";

        return role.Contains("Employee", StringComparison.OrdinalIgnoreCase)
            || role.Contains("Primary", StringComparison.OrdinalIgnoreCase)
            ? "Primary applicant"
            : role.Contains("Family", StringComparison.OrdinalIgnoreCase)
                || role.Contains("Dependent", StringComparison.OrdinalIgnoreCase)
                ? "Dependent"
                : role;
    }

    private static string FirstCellForPerson(
        IReadOnlyDictionary<string, ApplicationWorkspaceTab> tabs,
        string tabKey,
        string personName,
        int columnIndex)
    {
        var joined = JoinCellsForPerson(tabs, tabKey, personName, columnIndex);
        var first = joined.Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
        return string.IsNullOrWhiteSpace(first) ? "—" : first;
    }

    /// <summary>All linked values for a person on a tab (newline-separated for stacked cells).</summary>
    private static string JoinCellsForPerson(
        IReadOnlyDictionary<string, ApplicationWorkspaceTab> tabs,
        string tabKey,
        string personName,
        int columnIndex)
    {
        if (!tabs.TryGetValue(tabKey, out var tab))
            return "—";

        var values = tab.Rows
            .Where(r => r.Count > columnIndex && string.Equals(r[0], personName, StringComparison.Ordinal))
            .Select(r => r[columnIndex]?.Trim())
            .Where(v => !string.IsNullOrWhiteSpace(v) && v != "—")
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        return values.Count == 0 ? "—" : string.Join("\n", values);
    }

    private static IReadOnlyList<ApplicationWorkspaceCasePersonRecord> BuildPersonRecords(
        ApplicationProfileInstance? application,
        IReadOnlyList<Person> rosterPeople,
        IReadOnlyList<ApplicationProfileInstancePersonResolvedLink> rosterLinks,
        IReadOnlyDictionary<string, ApplicationWorkspaceTab> tabs,
        string personName,
        Guid personId,
        ApplicationWorkspaceLinkableActiveCounts linkableCounts,
        bool linksLocked,
        IReadOnlyDictionary<Guid, string>? address1Notes = null,
        IReadOnlyDictionary<Guid, string>? address2Notes = null)
    {
        var records = new List<ApplicationWorkspaceCasePersonRecord>();
        var toneIndex = 0;

        foreach (var def in ApplicationWorkspaceLinkedRecordsCatalog.Definitions)
        {
            if (application != null && !ApplicationWorkspaceLinkedRecordsCatalog.IsConfigured(application, def.Kind))
                continue;

            if (application == null
                && (!tabs.TryGetValue(def.TabKey, out var hiddenTab) || !hiddenTab.Visible))
            {
                continue;
            }

            var lastN = ApplicationProfilePersonLastCount.For(application, def.Kind);
            var rosterPerson = personId != Guid.Empty
                ? rosterPeople.FirstOrDefault(p => p.ID == personId)
                : null;
            if (def.Kind == ApplicationProfileInstancePersonLinkKind.Position
                && FamilyMemberSponsorPositionCaption.UsesSponsorPosition(rosterPerson))
            {
                FamilyMemberSponsorPositionCaption.TouchSponsorGraph(rosterPerson);
                var caption = FamilyMemberSponsorPositionCaption.FormatTm(rosterPerson);
                var complete = FamilyMemberSponsorPositionCaption.IsComplete(rosterPerson);
                records.Add(new ApplicationWorkspaceCasePersonRecord
                {
                    Key = def.PersonRecordKey,
                    Label = def.Label,
                    Count = complete ? 1 : 0,
                    ExpectedCount = 1,
                    State = complete ? "valid" : "empty",
                    Glyph = def.Glyph,
                    Tone = LinkedTones[toneIndex % LinkedTones.Length],
                    IsCaptionOnly = true,
                    Caption = string.IsNullOrWhiteSpace(caption) ? "—" : caption,
                });
                toneIndex++;
                continue;
            }

            if (def.Kind == ApplicationProfileInstancePersonLinkKind.Education
                && ChildDependentEducationCaption.Applies(rosterPerson))
            {
                var linkedCount = personId != Guid.Empty
                    ? ApplicationWorkspaceLinkedRecordsCatalog.CountResolvedForPerson(rosterLinks, personId, def.Kind)
                    : 0;
                if (linkedCount <= 0)
                {
                    records.Add(new ApplicationWorkspaceCasePersonRecord
                    {
                        Key = def.PersonRecordKey,
                        Label = def.Label,
                        Count = 1,
                        ExpectedCount = 1,
                        State = "valid",
                        Glyph = def.Glyph,
                        Tone = LinkedTones[toneIndex % LinkedTones.Length],
                        IsCaptionOnly = true,
                        Caption = ChildDependentEducationCaption.Text,
                    });
                    toneIndex++;
                    continue;
                }
            }

            int count;
            if (def.Kind == ApplicationProfileInstancePersonLinkKind.AddressOfResidence)
            {
                var maxSlots = Math.Max(1, ApplicationProfilePersonAddressMaxCount.For(application));
                if (maxSlots >= 2)
                {
                    var slot1Has = PersonHasAddressNote(personId, address1Notes ?? new Dictionary<Guid, string>())
                        || PersonHasResolvedAddress(application, rosterPerson, 1);
                    var slot2Has = PersonHasAddress2Note(personId, address2Notes ?? new Dictionary<Guid, string>());
                    count = (slot1Has ? 1 : 0) + (slot2Has ? 1 : 0);
                    records.Add(new ApplicationWorkspaceCasePersonRecord
                    {
                        Key = def.PersonRecordKey + ":1",
                        Label = "Address 1",
                        Count = slot1Has ? 1 : 0,
                        ExpectedCount = 1,
                        State = slot1Has ? "valid" : "empty",
                        Glyph = def.Glyph,
                        Tone = LinkedTones[toneIndex % LinkedTones.Length],
                    });
                    toneIndex++;
                    records.Add(new ApplicationWorkspaceCasePersonRecord
                    {
                        Key = def.PersonRecordKey + ":2",
                        Label = "Address 2",
                        Count = slot2Has ? 1 : 0,
                        ExpectedCount = 0,
                        State = slot2Has ? "valid" : "empty",
                        Glyph = def.Glyph,
                        Tone = LinkedTones[toneIndex % LinkedTones.Length],
                    });
                    toneIndex++;
                }
                else
                {
                    var hasAddress = PersonHasAddressNote(personId, address1Notes ?? new Dictionary<Guid, string>()) || PersonHasResolvedAddress(application, rosterPerson, 1);
                    count = hasAddress ? 1 : 0;
                    records.Add(new ApplicationWorkspaceCasePersonRecord
                    {
                        Key = def.PersonRecordKey,
                        Label = def.Label,
                        Count = count,
                        ExpectedCount = 1,
                        State = hasAddress ? "valid" : "empty",
                        Glyph = def.Glyph,
                        Tone = LinkedTones[toneIndex % LinkedTones.Length],
                    });
                    toneIndex++;
                }
            }
            else
            {
                var available = personId != Guid.Empty
                    ? linkableCounts.Get(personId, def.Kind)
                    : 0;
                var expected = ApplicationWorkspaceLastNExpected.Resolve(
                    def.Kind,
                    lastN,
                    available,
                    linksLocked,
                    importedManualEntry: application?.IsManualEntry == true);
                if (def.Kind == ApplicationProfileInstancePersonLinkKind.Visa
                    && PersonLinkReview.IsVisaLinkOptional(application))
                {
                    expected = 0;
                }
                count = personId != Guid.Empty
                    ? ApplicationWorkspaceLinkedRecordsCatalog.CountResolvedForPerson(rosterLinks, personId, def.Kind)
                    : tabs.TryGetValue(def.TabKey, out var tab)
                        ? tab.Rows.Count(r => r.Count > 0 && string.Equals(r[0], personName, StringComparison.Ordinal))
                        : 0;

                records.Add(new ApplicationWorkspaceCasePersonRecord
                {
                    Key = def.PersonRecordKey,
                    Label = def.Label,
                    Count = count,
                    ExpectedCount = expected,
                    State = count >= expected ? "valid" : "empty",
                    Glyph = def.Glyph,
                    Tone = LinkedTones[toneIndex % LinkedTones.Length],
                });
                toneIndex++;
            }

            if (def.Kind == ApplicationProfileInstancePersonLinkKind.WorkPermitItem
                && CaseWorkPermitLocationCopy.ShowInLinkReview(application))
            {
                var locationText = FirstCellForPerson(tabs, "wp-location", personName, 1);
                var hasLocation = !string.IsNullOrWhiteSpace(locationText)
                    && !string.Equals(locationText, "—", StringComparison.Ordinal);
                var locationExpected = count > 0 ? 1 : 0;
                records.Add(new ApplicationWorkspaceCasePersonRecord
                {
                    Key = "wp-location",
                    Label = "Work permit location",
                    Count = hasLocation ? 1 : 0,
                    ExpectedCount = locationExpected,
                    State = locationExpected == 0 || hasLocation ? "valid" : "empty",
                    Glyph = "📍",
                    Tone = LinkedTones[toneIndex % LinkedTones.Length],
                });
                toneIndex++;
            }
            if (def.Kind == ApplicationProfileInstancePersonLinkKind.BorderZoneItem
                && CaseBorderZoneLocationCopy.ShowInLinkReview(application))
            {
                var locationText = FirstCellForPerson(tabs, "bz-location", personName, 1);
                var hasLocation = !string.IsNullOrWhiteSpace(locationText)
                    && !string.Equals(locationText, "—", StringComparison.Ordinal);
                var locationExpected = count > 0 ? 1 : 0;
                records.Add(new ApplicationWorkspaceCasePersonRecord
                {
                    Key = "bz-location",
                    Label = "Border zone location",
                    Count = hasLocation ? 1 : 0,
                    ExpectedCount = locationExpected,
                    State = locationExpected == 0 || hasLocation ? "valid" : "empty",
                    Glyph = "📍",
                    Tone = LinkedTones[toneIndex % LinkedTones.Length],
                });
                toneIndex++;
            }

        }

        // Requested WP location follows Case Results even when the profile has no Work permit item tile.
        if (CaseWorkPermitLocationCopy.ShowInLinkReview(application)
            && !records.Any(r => string.Equals(r.Key, "wp-location", StringComparison.OrdinalIgnoreCase)))
        {
            var locationText = FirstCellForPerson(tabs, "wp-location", personName, 1);
            var hasLocation = !string.IsNullOrWhiteSpace(locationText)
                && !string.Equals(locationText, "—", StringComparison.Ordinal);
            records.Add(new ApplicationWorkspaceCasePersonRecord
            {
                Key = "wp-location",
                Label = "Work permit location",
                Count = hasLocation ? 1 : 0,
                ExpectedCount = 1,
                State = hasLocation ? "valid" : "empty",
                Glyph = "📍",
                Tone = LinkedTones[toneIndex % LinkedTones.Length],
            });
            toneIndex++;
        }

        if (CaseVisaBorderZoneLocationCopy.ShowInLinkReview(application)
            && !records.Any(r => string.Equals(r.Key, "visa-bz-location", StringComparison.OrdinalIgnoreCase)))
        {
            var locationText = FirstCellForPerson(tabs, "visa-bz-location", personName, 1);
            if (string.IsNullOrWhiteSpace(locationText) || string.Equals(locationText, "—", StringComparison.Ordinal))
                locationText = FirstCellForPerson(tabs, "visa", personName, 3);
            var hasLocation = !string.IsNullOrWhiteSpace(locationText)
                && !string.Equals(locationText, "—", StringComparison.Ordinal);
            var visaCount = personId != Guid.Empty
                ? ApplicationWorkspaceLinkedRecordsCatalog.CountResolvedForPerson(rosterLinks, personId, ApplicationProfileInstancePersonLinkKind.Visa)
                : 0;
            var locationExpected = visaCount > 0
                || (ApplicationProfileConfigurationResolver.PersonFillsRequestedBorderZone(application.ApplicationProfile)
                    && string.Equals(application.ApplicationProfile?.Code?.Trim(), "change_invitation", StringComparison.OrdinalIgnoreCase))
                ? 1
                : 0;
            records.Add(new ApplicationWorkspaceCasePersonRecord
            {
                Key = "visa-bz-location",
                Label = "Border zone location",
                Count = hasLocation ? 1 : 0,
                ExpectedCount = locationExpected,
                State = locationExpected == 0 || hasLocation ? "valid" : "empty",
                Glyph = "📍",
                Tone = LinkedTones[toneIndex % LinkedTones.Length],
            });
        }

        return records;
    }

    private static ApplicationWorkspaceCasePeopleSummary BuildPeopleSummary(
        IReadOnlyList<ApplicationWorkspaceCasePerson> people)
    {
        var primary = people.Count(p =>
            p.RoleLabel.Contains("Primary", StringComparison.OrdinalIgnoreCase)
            || p.RoleLabel.Contains("Employee", StringComparison.OrdinalIgnoreCase));
        var dependents = people.Count - primary;
        return new ApplicationWorkspaceCasePeopleSummary
        {
            Total = people.Count,
            Primary = Math.Max(primary, people.Count > 0 ? 1 : 0),
            Dependents = Math.Max(0, dependents),
            Sponsors = 0,
        };
    }

    private static Dictionary<string, int> BuildLinkedSummary(
        ApplicationProfileInstance? application,
        IReadOnlyList<ApplicationProfileInstancePersonResolvedLink> rosterLinks,
        IReadOnlyList<ApplicationWorkspaceCasePerson> people)
    {
        if (application != null && rosterLinks.Count > 0)
        {
            var totals = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (var def in ApplicationWorkspaceLinkedRecordsCatalog.Definitions)
            {
                if (!ApplicationWorkspaceLinkedRecordsCatalog.IsConfigured(application, def.Kind))
                    continue;

                var count = people.Count > 0
                    ? people.Sum(p =>
                    {
                        var record = p.Records.FirstOrDefault(r =>
                            string.Equals(r.Key, def.PersonRecordKey, StringComparison.OrdinalIgnoreCase));
                        if (record == null || record.IsCaptionOnly)
                            return 0;
                        return record.Count;
                    })
                    : ApplicationWorkspaceLinkedRecordsCatalog.CountResolved(rosterLinks, def.Kind);
                if (count > 0)
                    totals[def.Label] = count;
            }

            return totals;
        }

        var fallback = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var person in people)
        {
            foreach (var record in person.Records.Where(r => r.State == "valid" && !r.IsCaptionOnly))
            {
                fallback[record.Label] = fallback.GetValueOrDefault(record.Label) + Math.Max(record.Count, 1);
            }
        }

        return fallback;
    }

    private static int ResolveProgressIndex(string? stepLabel)
    {
        var step = stepLabel?.ToLowerInvariant() ?? string.Empty;
        if (step.Contains("office")) return 0;
        if (step.Contains("ministry") || step.Contains("review") || step.Contains("awaiting")) return 1;
        if (step.Contains("migration")) return 2;
        if (step.Contains("complete") || step.Contains("issued")) return 3;
        return 1;
    }

    private static IReadOnlyList<ApplicationWorkspaceCaseActivity> BuildActivities(
        ApplicationProfileInstance application,
        ApplicationWorkspaceCaseChrome chrome)
    {
        var items = new List<ApplicationWorkspaceCaseActivity>();
        if (chrome.MergedFromCount is int merged && merged > 1)
        {
            items.Add(new ApplicationWorkspaceCaseActivity
            {
                Title = $"Merged {merged} profiles",
                Subtitle = chrome.StartedOn,
            });
        }

        if (!string.IsNullOrWhiteSpace(chrome.ProcessNumber))
        {
            items.Add(new ApplicationWorkspaceCaseActivity
            {
                Title = "Number assigned",
                Subtitle = chrome.ProcessNumber,
            });
        }

        var history = application.ProgressHistory?
            .OrderByDescending(p => p.Order)
            .ThenByDescending(p => p.Date)
            .ThenByDescending(p => p.ID)
            .ToList() ?? [];

        foreach (var row in history)
        {
            var label = ApplicationWorkspaceProgressTimeline.FormatProfileStateLabel(row.State?.Code);
            if (string.IsNullOrWhiteSpace(label))
                label = row.State?.Code ?? "—";

            items.Add(new ApplicationWorkspaceCaseActivity
            {
                Title = label,
                Subtitle = FormatActivityDate(row.Date),
            });
        }

        if (items.Count == 0)
        {
            items.Add(new ApplicationWorkspaceCaseActivity
            {
                Title = chrome.CurrentStep,
                Subtitle = "Latest progress",
            });
        }

        return items;
    }

    private static string FormatActivityDate(DateTime date)
    {
        if (date == default)
            return string.Empty;

        return date.TimeOfDay == TimeSpan.Zero
            ? date.ToString("dd MMM yyyy", CultureInfo.InvariantCulture)
            : date.ToString("dd MMM yyyy HH:mm", CultureInfo.InvariantCulture);
    }
}
