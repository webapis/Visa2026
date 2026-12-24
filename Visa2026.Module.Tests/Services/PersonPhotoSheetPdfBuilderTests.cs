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
    public void Sizes_DefaultIsThreeByFour_AndUnknownCodeFallsBack()
    {
        Assert.Equal(new PersonPhotoSheetSize(30, 40), PersonPhotoSheetSize.Default);
        Assert.Equal(PersonPhotoSheetSize.Default, PersonPhotoSheetSize.FromLegacyCode(99));
        Assert.Equal(new PersonPhotoSheetSize(30, 40), PersonPhotoSheetSize.From(0, 0));
        Assert.Equal("3×4 cm", PersonPhotoSheetSize.Default.Label);
        Assert.Equal(new PersonPhotoSheetSize(31, 40), PersonPhotoSheetSize.Default.WithWidthStep(1));
        Assert.Equal(new PersonPhotoSheetSize(30, 39), PersonPhotoSheetSize.Default.WithHeightStep(-1));
        Assert.Equal(PersonPhotoSheetSize.MinWidthMm, new PersonPhotoSheetSize(PersonPhotoSheetSize.MinWidthMm, 40).WithWidthStep(-1).WidthMm);
    }

    [Fact]
    public void TryBuild_EverySize_ProducesPdf()
    {
        var people = new[]
        {
            new PersonPhotoSheetPerson { FullName = "Hanyýew Sako Lenorýewiç", PhotoBytes = TinyPng },
        };

        foreach (var size in PersonPhotoSheetSize.Presets)
        {
            Assert.True(PersonPhotoSheetPdfBuilder.TryBuild(people, out var pdf, 1, size), size.Label);
            Assert.StartsWith("%PDF", Encoding.ASCII.GetString(pdf, 0, 4));
        }

        Assert.True(PersonPhotoSheetPdfBuilder.TryBuild(people, out var custom, 1, new PersonPhotoSheetSize(32, 41)));
        Assert.StartsWith("%PDF", Encoding.ASCII.GetString(custom, 0, 4));
    }

    [Fact]
    public void PageCount_LargerPhotosNeedMorePages()
    {
        var small = PersonPhotoSheetPdfBuilder.PageCount(20, 1, new PersonPhotoSheetSize(20, 30));
        var standard = PersonPhotoSheetPdfBuilder.PageCount(20, 1, PersonPhotoSheetSize.Default);
        var large = PersonPhotoSheetPdfBuilder.PageCount(20, 1, new PersonPhotoSheetSize(50, 50));
        Assert.Equal(1, standard);
        Assert.True(small <= standard);
        Assert.True(large > standard);
    }

    [Fact]
    public void CoverPlacement_KeepsTheTopOfATallerPhoto()
    {
        var placed = PersonPhotoSheetPdfBuilder.CoverPlacement(30, 40, 10, 20, 62, 70);
        Assert.Equal(20, placed.Y);
        Assert.True(placed.Height > 70);
        Assert.Equal(10 + (62 - placed.Width) / 2.0, placed.X, 3);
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
