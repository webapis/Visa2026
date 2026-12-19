using System;
using System.IO;
using System.Text;
using Visa2026.Module.Services.ApplicationItemLinkedDocuments;
using Xunit;

namespace Visa2026.Module.Tests.Services;

public class PersonPhotoSheetPdfBuilderTests
{
    // 1×1 PNG.
    private static readonly byte[] TinyPng = Convert.FromBase64String(
        "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg==");

    [Fact]
    public void TryBuild_SkipsPeopleWithoutPhoto_AndDefaultsToOneCopy()
    {
        var built = PersonPhotoSheetPdfBuilder.TryBuild(
        [
            new PersonPhotoSheetPerson { FullName = "Hanyýew Sako Lenorýewiç", PhotoBytes = TinyPng },
            new PersonPhotoSheetPerson { FullName = "Annaýewa Gülnar Begenjowna", PhotoBytes = null },
        ],
        out var pdf);

        Assert.True(built);
        Assert.StartsWith("%PDF", Encoding.ASCII.GetString(pdf, 0, 4));
        Assert.Equal(1, PersonPhotoSheetPdfBuilder.PageCount(1));
        Assert.Equal(1, PersonPhotoSheetPdfBuilder.CopiesPerPerson);
        Assert.Equal(3, PersonPhotoSheetPdfBuilder.MaxCopiesPerPerson);
        Assert.Equal(1, PersonPhotoSheetPdfBuilder.ClampCopies(0));
        Assert.Equal(3, PersonPhotoSheetPdfBuilder.ClampCopies(4));
    }

    [Fact]
    public void TryBuild_OneCopy_IsSmallerThanThreeCopies()
    {
        var people = new[]
        {
            new PersonPhotoSheetPerson { FullName = "Hanyýew Sako Lenorýewiç", PhotoBytes = TinyPng },
        };

        Assert.True(PersonPhotoSheetPdfBuilder.TryBuild(people, out var oneCopy, copiesPerPerson: 1));
        Assert.True(PersonPhotoSheetPdfBuilder.TryBuild(people, out var threeCopies, copiesPerPerson: 3));
        Assert.True(oneCopy.Length < threeCopies.Length);
    }

    [Fact]
    public void TryBuild_ReturnsFalse_WhenNobodyHasPhoto()
    {
        var built = PersonPhotoSheetPdfBuilder.TryBuild(
        [
            new PersonPhotoSheetPerson { FullName = "No Photo", PhotoBytes = Array.Empty<byte>() },
        ],
        out var pdf);

        Assert.False(built);
        Assert.Empty(pdf);
    }

    [Fact]
    public void PageCount_TwentySixPeopleNeedTwoPages()
    {
        Assert.Equal(1, PersonPhotoSheetPdfBuilder.PageCount(25));
        Assert.Equal(2, PersonPhotoSheetPdfBuilder.PageCount(26));
    }

    [Fact]
    public void PhotosPreview_RecognizesFamilyAndSlotKeys()
    {
        Assert.True(ApplicationItemDocumentCopiesTypeCatalog.IsPhotosPreview("Photos"));
        Assert.True(ApplicationItemDocumentCopiesTypeCatalog.IsPhotosPreview("Family:Photos"));
        Assert.True(ApplicationItemDocumentCopiesTypeCatalog.IsPhotosPreview("Family:Photos", "Photos"));
        Assert.False(ApplicationItemDocumentCopiesTypeCatalog.IsPhotosPreview("Family:Passport"));
    }
}
