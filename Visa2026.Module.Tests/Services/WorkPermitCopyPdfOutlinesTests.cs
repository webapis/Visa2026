using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Extensions.Logging.Abstractions;
using PdfSharpCore.Pdf.IO;
using Visa2026.Module.BusinessObjects;
using Visa2026.Module.Services;
using Visa2026.Module.Services.ApplicationItemLinkedDocuments;
using Xunit;

namespace Visa2026.Module.Tests.Services;

public class WorkPermitCopyPdfOutlinesTests
{
    [Fact]
    public void IsWorkPermitCopySlot_AcceptsCopyKeys_RejectsApplicationForm()
    {
        Assert.True(WorkPermitCopyPdfOutlines.IsWorkPermitCopySlot("WorkPermit."));
        Assert.True(WorkPermitCopyPdfOutlines.IsWorkPermitCopySlot("WorkPermit.Current"));
        Assert.True(WorkPermitCopyPdfOutlines.IsWorkPermitCopySlot("WorkPermit." + Guid.NewGuid().ToString("N")));
        Assert.False(WorkPermitCopyPdfOutlines.IsWorkPermitCopySlot("ApplicationFormWorkPermit"));
        Assert.False(WorkPermitCopyPdfOutlines.IsWorkPermitCopySlot("Passport.Current"));
    }

    [Fact]
    public void BuildRosterGroups_SharedPermit_ListsBothPeopleOnFirstCopyPage()
    {
        var first = Person("Sadowski", "Jan");
        var second = Person("Rydzewski", "Piotr");
        var permitId = Guid.NewGuid();
        var fileId = Guid.NewGuid();
        var snapshots = new Dictionary<Guid, ApplicationItemLinkedDocumentsSnapshot>
        {
            [first.ID] = Snapshot(first.ID, permitId, "1620", fileId),
            [second.ID] = Snapshot(second.ID, permitId, "1620", fileId),
        };
        var entries = new[]
        {
            Entry(first.ID, fileId),
        };

        var groups = WorkPermitCopyPdfOutlines.BuildRosterGroups(
            new[] { first, second },
            snapshots,
            entries,
            new[] { 2 });

        var group = Assert.Single(groups);
        Assert.Equal("1620", group.WorkPermitNumber);
        Assert.Equal(0, group.StartPageIndex);
        Assert.Equal(new[] { "Jan Sadowski", "Piotr Rydzewski" }, group.PersonFullNames);
    }

    [Fact]
    public void BuildRosterGroups_SecondPermit_StartsAfterFirstPermitPages()
    {
        var first = Person("Aganel", "Ali");
        var second = Person("Wu", "Mei");
        var permitA = Guid.NewGuid();
        var permitB = Guid.NewGuid();
        var fileA = Guid.NewGuid();
        var fileB = Guid.NewGuid();
        var snapshots = new Dictionary<Guid, ApplicationItemLinkedDocumentsSnapshot>
        {
            [first.ID] = Snapshot(first.ID, permitA, "1620", fileA),
            [second.ID] = Snapshot(second.ID, permitB, "1621", fileB),
        };

        var groups = WorkPermitCopyPdfOutlines.BuildRosterGroups(
            new[] { first, second },
            snapshots,
            new[] { Entry(first.ID, fileA), Entry(second.ID, fileB) },
            new[] { 2, 1 });

        Assert.Equal(2, groups.Count);
        Assert.Equal("1620", groups[0].WorkPermitNumber);
        Assert.Equal(0, groups[0].StartPageIndex);
        Assert.Equal(new[] { "Ali Aganel" }, groups[0].PersonFullNames);
        Assert.Equal("1621", groups[1].WorkPermitNumber);
        Assert.Equal(2, groups[1].StartPageIndex);
        Assert.Equal(new[] { "Mei Wu" }, groups[1].PersonFullNames);
    }

    [Fact]
    public void Apply_WritesGroupedOutlines_ThatJumpToThePermitCopy()
    {
        byte[] first = OnePagePdf();
        byte[] second = OnePagePdf();
        using var merged = new MemoryStream();
        SupportingDocumentsPdfSharpHelper.MergePdfStreams(
            new[] { new MemoryStream(first), new MemoryStream(second) },
            merged);

        byte[] bookmarked = WorkPermitCopyPdfOutlines.Apply(
            merged.ToArray(),
            new[]
            {
                new WorkPermitCopyBookmarkGroup
                {
                    WorkPermitNumber = "1620",
                    StartPageIndex = 0,
                    PersonFullNames = new[] { "Jan Sadowski", "Piotr Rydzewski" },
                },
                new WorkPermitCopyBookmarkGroup
                {
                    WorkPermitNumber = "1621",
                    StartPageIndex = 1,
                    PersonFullNames = new[] { "Mei Wu" },
                },
            });

        using var input = new MemoryStream(bookmarked, writable: false);
        using var doc = PdfReader.Open(input, PdfDocumentOpenMode.Import);
        Assert.Equal(2, doc.PageCount);
        Assert.Equal(2, doc.Outlines.Count);
        Assert.Equal("1620", doc.Outlines[0].Title);
        Assert.Equal(doc.Pages[0], doc.Outlines[0].DestinationPage);
        Assert.Equal(2, doc.Outlines[0].Outlines.Count);
        Assert.Equal("Jan Sadowski", doc.Outlines[0].Outlines[0].Title);
        Assert.Equal(doc.Pages[0], doc.Outlines[0].Outlines[0].DestinationPage);
        Assert.Equal("Piotr Rydzewski", doc.Outlines[0].Outlines[1].Title);
        Assert.Equal("1621", doc.Outlines[1].Title);
        Assert.Equal(doc.Pages[1], doc.Outlines[1].DestinationPage);
        Assert.Equal("Mei Wu", doc.Outlines[1].Outlines[0].Title);
        Assert.Equal(doc.Pages[1], doc.Outlines[1].Outlines[0].DestinationPage);
    }

    private static Person Person(string lastName, string firstName) => new()
    {
        ID = Guid.NewGuid(),
        FirstName = firstName,
        LastName = lastName,
    };

    private static ApplicationItemLinkedDocumentsSnapshot Snapshot(
        Guid personId,
        Guid workPermitId,
        string number,
        Guid fileId) =>
        new()
        {
            ApplicationItemId = personId,
            Groups = new[]
            {
                new ApplicationItemLinkedDocumentGroup
                {
                    SlotKey = "WorkPermit." + workPermitId.ToString("N"),
                    SourceObjectType = typeof(WorkPermit),
                    SourceObjectId = workPermitId,
                    SourceCaption = number,
                    Files = new[]
                    {
                        new ApplicationItemLinkedDocumentFile
                        {
                            FileDataId = fileId,
                            HasContent = true,
                        },
                    },
                },
            },
        };

    private static ApplicationItemLinkedDocumentFileEntry Entry(Guid personId, Guid fileId) => new()
    {
        ApplicationItemId = personId,
        File = new ApplicationItemLinkedDocumentFile
        {
            FileDataId = fileId,
            HasContent = true,
        },
    };

    private static byte[] OnePagePdf()
    {
        using var output = new MemoryStream();
        Assert.True(SupportingDocumentsPdfSharpHelper.TryWriteSlice(
            TinyBmp(20, 28),
            output,
            NullLogger.Instance,
            DocumentCopyPrintLayout.FitA4));
        return output.ToArray();
    }

    private static byte[] TinyBmp(int width, int height)
    {
        int rowStride = ((width * 3 + 3) / 4) * 4;
        int pixelBytes = rowStride * height;
        int fileSize = 54 + pixelBytes;
        var bytes = new byte[fileSize];
        bytes[0] = (byte)'B';
        bytes[1] = (byte)'M';
        BitConverter.GetBytes(fileSize).CopyTo(bytes, 2);
        BitConverter.GetBytes(54).CopyTo(bytes, 10);
        BitConverter.GetBytes(40).CopyTo(bytes, 14);
        BitConverter.GetBytes(width).CopyTo(bytes, 18);
        BitConverter.GetBytes(height).CopyTo(bytes, 22);
        bytes[26] = 1;
        bytes[28] = 24;
        BitConverter.GetBytes(pixelBytes).CopyTo(bytes, 34);
        return bytes;
    }
}