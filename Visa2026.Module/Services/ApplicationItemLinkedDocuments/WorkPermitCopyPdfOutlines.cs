using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DevExpress.ExpressApp;
using PdfSharpCore.Pdf;
using PdfSharpCore.Pdf.IO;
using Visa2026.Module.BusinessObjects;

namespace Visa2026.Module.Services.ApplicationItemLinkedDocuments;

/// <summary>
/// Grouped PDF bookmarks for a merged work-permit copy: the permit number, then each person on that permit.
/// A click jumps to the first page of that permit's copy.
/// </summary>
internal static class WorkPermitCopyPdfOutlines
{
    public static bool IsWorkPermitCopySlot(string? slotKey)
    {
        if (string.IsNullOrWhiteSpace(slotKey))
            return false;

        if (ApplicationItemDocumentCopiesTypeCatalog.IsApplicationFormPreview(slotKey))
            return false;

        return string.Equals(
            ApplicationItemDocumentCopiesTypeCatalog.FamilyKey(slotKey),
            "WorkPermit",
            StringComparison.Ordinal);
    }

    public static int CountPdfPages(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);
        long position = stream.CanSeek ? stream.Position : 0;
        try
        {
            if (stream.CanSeek)
                stream.Position = 0;
            using var doc = PdfReader.Open(stream, PdfDocumentOpenMode.Import);
            return doc.PageCount;
        }
        catch
        {
            return 0;
        }
        finally
        {
            if (stream.CanSeek)
                stream.Position = position;
        }
    }

    public static IReadOnlyList<WorkPermitCopyBookmarkGroup> BuildRosterGroups(
        IEnumerable<Person> people,
        IReadOnlyDictionary<Guid, ApplicationItemLinkedDocumentsSnapshot> snapshots,
        IReadOnlyList<ApplicationItemLinkedDocumentFileEntry> mergedEntries,
        IReadOnlyList<int> mergedPageCounts)
    {
        if (people == null
            || snapshots == null
            || mergedEntries == null
            || mergedPageCounts == null
            || mergedEntries.Count == 0
            || mergedEntries.Count != mergedPageCounts.Count)
        {
            return Array.Empty<WorkPermitCopyBookmarkGroup>();
        }

        var startPageByPermit = new Dictionary<Guid, int>();
        var permitOrder = new List<Guid>();
        var numberByPermit = new Dictionary<Guid, string>();
        int page = 0;
        for (int i = 0; i < mergedEntries.Count; i++)
        {
            int pages = mergedPageCounts[i];
            var entry = mergedEntries[i];
            if (pages > 0
                && entry?.File != null
                && snapshots.TryGetValue(entry.ApplicationItemId, out var snapshot)
                && TryFindWorkPermit(snapshot, entry.File.FileDataId, out Guid permitId, out string number)
                && !startPageByPermit.ContainsKey(permitId))
            {
                startPageByPermit[permitId] = page;
                permitOrder.Add(permitId);
                numberByPermit[permitId] = number;
            }

            if (pages > 0)
                page += pages;
        }

        if (permitOrder.Count == 0)
            return Array.Empty<WorkPermitCopyBookmarkGroup>();

        var groups = new List<WorkPermitCopyBookmarkGroup>(permitOrder.Count);
        foreach (var permitId in permitOrder)
        {
            var names = new List<string>();
            var seenPeople = new HashSet<Guid>();
            foreach (var person in people)
            {
                if (person == null || person.ID == Guid.Empty || !seenPeople.Add(person.ID))
                    continue;
                if (!snapshots.TryGetValue(person.ID, out var snapshot) || !PersonHasWorkPermit(snapshot, permitId))
                    continue;

                names.Add(ApplicationItemDocumentCopiesPersonCatalog.DisplayPersonName(person.FullName));
            }

            groups.Add(new WorkPermitCopyBookmarkGroup
            {
                WorkPermitNumber = numberByPermit[permitId],
                StartPageIndex = startPageByPermit[permitId],
                PersonFullNames = names,
            });
        }

        return groups;
    }

    public static byte[] Apply(byte[] pdfBytes, IReadOnlyList<WorkPermitCopyBookmarkGroup> groups)
    {
        if (pdfBytes == null || pdfBytes.Length == 0 || groups == null || groups.Count == 0)
            return pdfBytes ?? Array.Empty<byte>();

        try
        {
            using var input = new MemoryStream(pdfBytes, writable: false);
            using var doc = PdfReader.Open(input, PdfDocumentOpenMode.Modify);
            if (doc.PageCount == 0)
                return pdfBytes;

            foreach (var group in groups)
            {
                if (group == null)
                    continue;

                int pageIndex = group.StartPageIndex;
                if (pageIndex < 0)
                    pageIndex = 0;
                if (pageIndex >= doc.PageCount)
                    pageIndex = doc.PageCount - 1;

                PdfPage page = doc.Pages[pageIndex];
                string number = string.IsNullOrWhiteSpace(group.WorkPermitNumber)
                    ? "—"
                    : group.WorkPermitNumber.Trim();
                PdfOutline parent = doc.Outlines.Add(number, page, true);
                foreach (var name in group.PersonFullNames ?? Array.Empty<string>())
                {
                    if (string.IsNullOrWhiteSpace(name))
                        continue;
                    parent.Outlines.Add(name.Trim(), page, true);
                }
            }

            doc.PageMode = PdfPageMode.UseOutlines;
            using var output = new MemoryStream();
            doc.Save(output, false);
            return output.Length > 0 ? output.ToArray() : pdfBytes;
        }
        catch
        {
            return pdfBytes;
        }
    }

    public static WorkPermitCopyBookmarkGroup GroupFromWorkPermit(
        IObjectSpace? objectSpace,
        WorkPermit? workPermit,
        int startPageIndex,
        string? workPermitNumber = null)
    {
        string number = !string.IsNullOrWhiteSpace(workPermitNumber)
            ? workPermitNumber.Trim()
            : (string.IsNullOrWhiteSpace(workPermit?.WorkPermitNumber) ? "—" : workPermit!.WorkPermitNumber.Trim());

        return new WorkPermitCopyBookmarkGroup
        {
            WorkPermitNumber = number,
            StartPageIndex = startPageIndex,
            PersonFullNames = PersonNamesOnWorkPermit(objectSpace, workPermit),
        };
    }

    public static IReadOnlyList<string> PersonNamesOnWorkPermit(IObjectSpace? objectSpace, WorkPermit? workPermit)
    {
        if (workPermit == null || workPermit.ID == Guid.Empty)
            return Array.Empty<string>();

        IEnumerable<WorkPermitItem> items;
        if (objectSpace != null)
        {
            items = objectSpace.GetObjectsQuery<WorkPermitItem>()
                .Where(item => item.WorkPermit != null && item.WorkPermit.ID == workPermit.ID)
                .ToList();
        }
        else
        {
            items = workPermit.WorkPermitItems ?? Array.Empty<WorkPermitItem>();
        }

        var names = new List<string>();
        var seen = new HashSet<Guid>();
        foreach (var item in items)
        {
            var person = item?.Person;
            if (person == null || person.ID == Guid.Empty || !seen.Add(person.ID))
                continue;
            names.Add(ApplicationItemDocumentCopiesPersonCatalog.DisplayPersonName(person.FullName));
        }

        return names;
    }

    internal static bool TryFindWorkPermit(
        ApplicationItemLinkedDocumentsSnapshot? snapshot,
        Guid fileDataId,
        out Guid workPermitId,
        out string workPermitNumber)
    {
        workPermitId = Guid.Empty;
        workPermitNumber = "—";
        if (snapshot?.Groups == null || fileDataId == Guid.Empty)
            return false;

        foreach (var group in snapshot.Groups)
        {
            if (group?.SourceObjectType != typeof(WorkPermit)
                || group.SourceObjectId is not Guid id
                || id == Guid.Empty
                || group.Files == null
                || !group.Files.Any(file => file.FileDataId == fileDataId))
            {
                continue;
            }

            workPermitId = id;
            workPermitNumber = string.IsNullOrWhiteSpace(group.SourceCaption)
                ? "—"
                : group.SourceCaption.Trim();
            return true;
        }

        return false;
    }

    private static bool PersonHasWorkPermit(ApplicationItemLinkedDocumentsSnapshot snapshot, Guid workPermitId) =>
        snapshot.Groups != null
        && snapshot.Groups.Any(group =>
            group?.SourceObjectType == typeof(WorkPermit)
            && group.SourceObjectId == workPermitId);
}

internal sealed class WorkPermitCopyBookmarkGroup
{
    public string WorkPermitNumber { get; init; } = "—";

    public int StartPageIndex { get; init; }

    public IReadOnlyList<string> PersonFullNames { get; init; } = Array.Empty<string>();
}

/// <summary>
/// Collects grouped work-permit bookmarks while a ZIP batch merge appends current-permit slices.
/// </summary>
public sealed class WorkPermitCurrentCopyBookmarkSink
{
    private readonly HashSet<Guid> seenPermitIds = new();
    private int pageCursor;

    internal List<WorkPermitCopyBookmarkGroup> Groups { get; } = new();

    internal void NoteSlice(IObjectSpace objectSpace, Stream slice, WorkPermit workPermit)
    {
        if (slice == null || workPermit == null || workPermit.ID == Guid.Empty)
            return;

        int pages = WorkPermitCopyPdfOutlines.CountPdfPages(slice);
        if (pages > 0 && seenPermitIds.Add(workPermit.ID))
        {
            Groups.Add(WorkPermitCopyPdfOutlines.GroupFromWorkPermit(
                objectSpace,
                workPermit,
                pageCursor,
                workPermit.WorkPermitNumber));
        }

        if (pages > 0)
            pageCursor += pages;
    }
}