using System;
using System.Collections.Generic;
using System.Linq;
using DevExpress.ExpressApp;
using DevExpress.Persistent.BaseImpl.EF;
using Visa2026.Module.BusinessObjects;
using Visa2026.Module.Services.ApplicationPersonRoster;

namespace Visa2026.Module.Services;

public static partial class PersonLinkReview
{
    /// <summary>
    /// Cancel Inv/WP/Visa: one multi-select row. Pre-selects all active resolve hits (unlimited).
    /// </summary>
    private static PersonLinkReviewLine CancelMultiSelectLine(
        IObjectSpace objectSpace,
        ApplicationProfileInstance application,
        Person person,
        ApplicationProfileInstancePersonLinkKind kind,
        string label)
    {
        var lastCount = ApplicationProfilePersonLastCount.For(application, kind);
        if (lastCount <= 0)
        {
            var empty = Line(objectSpace, application, kind, label, person);
            empty.UsesEntityMultiSelect = true;
            empty.SelectedObjectIds = new List<Guid>();
            return empty;
        }

        var entities = ResolveLastNEntities(objectSpace, application, person, kind, lastCount);
        var selectedIds = entities
            .Select(entity => entity switch
            {
                BaseObject bo => bo.ID,
                _ => Guid.Empty,
            })
            .Where(id => id != Guid.Empty)
            .Distinct()
            .ToList();

        var line = new PersonLinkReviewLine
        {
            Kind = kind,
            Label = label,
            UsesEntityMultiSelect = true,
            SelectedObjectIds = selectedIds,
            ObjectId = selectedIds.Count > 0 ? selectedIds[0] : Guid.Empty,
            SlotIndex = 0,
            SlotCount = 0,
        };
        Attach(line, ChoicesFor(objectSpace, kind, person.ID, application));
        line.Summary = selectedIds.Count == 0
            ? "—"
            : string.Join("; ", selectedIds.Select(id =>
            {
                var choice = line.Choices.FirstOrDefault(item => item.ObjectId == id);
                return string.IsNullOrWhiteSpace(choice?.Label) ? "—" : choice!.Label;
            }));
        if (selectedIds.Count == 1)
        {
            var only = line.Choices.FirstOrDefault(item => item.ObjectId == selectedIds[0]);
            if (only != null)
                line.Fields = only.Fields;
        }

        PersonLinkReviewDocumentCopy.Refresh(objectSpace, line);
        return line;
    }

    private static IReadOnlyList<PersonLinkReviewLine> LastNLines(
        IObjectSpace objectSpace,
        ApplicationProfileInstance application,
        Person person,
        ApplicationProfileInstancePersonLinkKind kind,
        string label)
    {
        var lastCount = ApplicationProfilePersonLastCount.For(application, kind);
        if (lastCount <= 0)
            return Array.Empty<PersonLinkReviewLine>();

        var entities = ResolveLastNEntities(objectSpace, application, person, kind, lastCount);
        var choices = ChoicesFor(objectSpace, kind, person.ID, application);

        // Active Last-N may be empty while history (expired / inactive) still exists in Choices.
        // Keep pick rows so Active-only-off can pin those records. Extra empty slots (up to Last-N)
        // appear when history outnumbers the active resolve set.
        int slotTotal;
        if (entities.Count == 0)
        {
            if (choices.Count == 0)
            {
                var empty = Line(objectSpace, application, kind, label, person);
                empty.SlotIndex = 0;
                empty.SlotCount = 0;
                return new[] { empty };
            }

            slotTotal = Math.Min(lastCount, Math.Max(1, choices.Count));
        }
        else if (entities.Count < lastCount && choices.Count > entities.Count)
        {
            slotTotal = Math.Min(lastCount, choices.Count);
        }
        else
        {
            slotTotal = entities.Count;
        }

        var rows = new List<PersonLinkReviewLine>(slotTotal);
        for (var i = 0; i < slotTotal; i++)
        {
            PersonLinkReviewLine line;
            if (i < entities.Count)
            {
                line = LineFromEntity(objectSpace, application, kind, label, person, entities[i]);
            }
            else
            {
                line = new PersonLinkReviewLine
                {
                    Kind = kind,
                    Label = label,
                    Summary = "—",
                    ObjectId = Guid.Empty,
                };
                Attach(line, choices);
            }

            if (slotTotal > 1)
            {
                line.SlotIndex = i + 1;
                line.SlotCount = slotTotal;
            }
            else
            {
                line.SlotIndex = 0;
                line.SlotCount = 0;
            }

            rows.Add(line);
        }

        return rows;
    }

    private static IReadOnlyList<object> ResolveLastNEntities(
        IObjectSpace objectSpace,
        ApplicationProfileInstance application,
        Person person,
        ApplicationProfileInstancePersonLinkKind kind,
        int lastCount) => kind switch
    {
        ApplicationProfileInstancePersonLinkKind.Passport =>
            ApplicationProfileInstancePersonValidItems.ResolvePassports(objectSpace, person, lastCount).Cast<object>().ToList(),
        ApplicationProfileInstancePersonLinkKind.Visa =>
            ApplicationProfileInstancePersonValidItems.ResolveVisas(
                objectSpace,
                person,
                lastCount,
                includeExpired: ApplicationProfileInstancePersonValidItems.LinksLastIssuedVisaIncludingExpired(application)).Cast<object>().ToList(),
        ApplicationProfileInstancePersonLinkKind.InvitationItem =>
            ApplicationProfileInstancePersonValidItems.ResolveInvitationItems(
                objectSpace,
                person,
                lastCount,
                allowChangedAsSource: ApplicationProfileInstancePersonValidItems.AllowsChangedInvitationAsLinkSource(application)).Cast<object>().ToList(),
        ApplicationProfileInstancePersonLinkKind.WorkPermitItem =>
            ApplicationProfileInstancePersonValidItems.ResolveWorkPermitItems(objectSpace, person, lastCount).Cast<object>().ToList(),
        ApplicationProfileInstancePersonLinkKind.BorderZoneItem =>
            ApplicationProfileInstancePersonValidItems.ResolveBorderZoneItems(objectSpace, person, lastCount).Cast<object>().ToList(),
        _ => Array.Empty<object>(),
    };

    private static PersonLinkReviewLine LineFromEntity(
        IObjectSpace objectSpace,
        ApplicationProfileInstance application,
        ApplicationProfileInstancePersonLinkKind kind,
        string label,
        Person person,
        object entity)
    {
        var (summary, id) = entity switch
        {
            Passport passport => PassportSummary(passport),
            Visa visa => VisaSummary(visa),
            InvitationItem invitation => InvitationSummary(invitation),
            WorkPermitItem workPermit => WorkPermitSummary(workPermit),
            BorderZoneItem borderZone => TextId(borderZone.Passport?.PassportNumber, borderZone.ID),
            _ => ("—", (Guid?)Guid.Empty),
        };

        var line = new PersonLinkReviewLine
        {
            Kind = kind,
            Label = label,
            Summary = string.IsNullOrWhiteSpace(summary) ? "—" : summary,
            ObjectId = id ?? Guid.Empty,
        };
        Attach(line, ChoicesFor(objectSpace, kind, person.ID, application));
        return line;
    }

    private static (string Summary, Guid? Id) WorkPermitSummary(WorkPermitItem? item) =>
        (JoinParts(item?.WorkPermitNumber, DateText(item?.StartDate), DateText(item?.ExpirationDate)), item?.ID);

    private static IReadOnlyList<Guid> OrderPinnedLikeResolve(
        IObjectSpace objectSpace,
        ApplicationProfileInstance application,
        Person person,
        ApplicationProfileInstancePersonLinkKind kind,
        IReadOnlyList<Guid> pinnedIds)
    {
        var lastCount = ApplicationProfilePersonLastCount.For(application, kind);
        var resolvedOrder = ResolveLastNEntities(objectSpace, application, person, kind, Math.Max(lastCount, pinnedIds.Count))
            .Select(entity => entity switch
            {
                BaseObject bo => bo.ID,
                _ => Guid.Empty,
            })
            .Where(id => id != Guid.Empty)
            .ToList();

        var ordered = resolvedOrder.Where(pinnedIds.Contains).ToList();
        foreach (var id in pinnedIds)
        {
            if (!ordered.Contains(id))
                ordered.Add(id);
        }

        return ordered;
    }
}