#nullable enable

using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using Visa2026.Module.Services.WordReports;
using Xunit;
using A = DocumentFormat.OpenXml.Drawing;
using DW = DocumentFormat.OpenXml.Drawing.Wordprocessing;
using PIC = DocumentFormat.OpenXml.Drawing.Pictures;

namespace Visa2026.Module.Tests.Services;

public class WordPerPersonDocumentMergerTests
{
    private static readonly byte[] RedPng = Convert.FromBase64String(
        "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg==");

    private static readonly byte[] BluePng = Convert.FromBase64String(
        "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNkYPhfDwAChwGA60e6kgAAAABJRU5ErkJggg==");

    [Fact]
    public void Merge_puts_each_person_on_a_new_page()
    {
        var merged = WordPerPersonDocumentMerger.Merge(
        [
            CreatePersonDocument("Aman Amanow", RedPng),
            CreatePersonDocument("Merjen Merjenowa", BluePng),
            CreatePersonDocument("Kerim Kerimow", RedPng),
        ]);

        using var document = WordprocessingDocument.Open(new MemoryStream(merged), false);
        var body = document.MainDocumentPart!.Document.Body!;
        var text = body.InnerText;

        Assert.Contains("Aman Amanow", text, StringComparison.Ordinal);
        Assert.Contains("Merjen Merjenowa", text, StringComparison.Ordinal);
        Assert.Contains("Kerim Kerimow", text, StringComparison.Ordinal);

        var nextPageBreaks = body.Descendants<SectionProperties>()
            .Count(section => section.GetFirstChild<SectionType>()?.Val?.Value == SectionMarkValues.NextPage);
        Assert.Equal(2, nextPageBreaks);
        Assert.Equal(3, document.MainDocumentPart.ImageParts.Count());
        var blips = body.Descendants<A.Blip>().Select(blip => blip.Embed?.Value).Where(id => !string.IsNullOrWhiteSpace(id)).ToList();
        Assert.Equal(3, blips.Count);
        Assert.Equal(3, blips.Distinct(StringComparer.Ordinal).Count());
        Assert.Empty(new DocumentFormat.OpenXml.Validation.OpenXmlValidator().Validate(document));
    }

    [Fact]
    public void CombineForOfficeOpen_returns_one_named_file_for_several_people()
    {
        var originals = new[]
        {
            WordFile("SAHSY_KAGYZ_Aman_Amanow.docx", CreatePersonDocument("Aman Amanow", RedPng)),
            WordFile("SAHSY_KAGYZ_Merjen_Merjenowa.docx", CreatePersonDocument("Merjen Merjenowa", BluePng)),
        };

        var combined = WordPerPersonDocumentMerger.CombineForOfficeOpen(
            originals,
            "SAHSY_KAGYZ_VISA2026_TEMPLATE.docx");

        var file = Assert.Single(combined);
        Assert.Equal("SAHSY_KAGYZ_VISA2026_TEMPLATE.docx", file.FileName);
        using var document = WordprocessingDocument.Open(new MemoryStream(file.Content), false);
        Assert.Contains("Aman Amanow", document.MainDocumentPart!.Document.Body!.InnerText, StringComparison.Ordinal);
        Assert.Contains("Merjen Merjenowa", document.MainDocumentPart.Document.Body.InnerText, StringComparison.Ordinal);
    }

    [Fact]
    public void CombineForOfficeOpen_leaves_one_file_and_excel_unchanged()
    {
        var one = new[] { WordFile("letter.docx", CreatePersonDocument("Aman Amanow", RedPng)) };
        Assert.Same(one, WordPerPersonDocumentMerger.CombineForOfficeOpen(one, "letter.docx"));

        var excel = new[]
        {
            new ApplicationWordReportGeneratedFile
            {
                FileName = "sanaw.xlsx",
                Content = [0x50, 0x4B, 0x03, 0x04],
                ContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            },
            new ApplicationWordReportGeneratedFile
            {
                FileName = "sanaw-2.xlsx",
                Content = [0x50, 0x4B, 0x03, 0x04],
                ContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            },
        };
        Assert.Same(excel, WordPerPersonDocumentMerger.CombineForOfficeOpen(excel, "sanaw.xlsx"));
    }

    [Fact]
    public void Merge_keeps_each_person_photo_bytes()
    {
        var merged = WordPerPersonDocumentMerger.Merge(
        [
            CreatePersonDocument("Aman Amanow", RedPng),
            CreatePersonDocument("Merjen Merjenowa", BluePng),
        ]);

        using var document = WordprocessingDocument.Open(new MemoryStream(merged), false);
        var images = document.MainDocumentPart!.ImageParts
            .Select(part =>
            {
                using var stream = part.GetStream(FileMode.Open, FileAccess.Read);
                using var copy = new MemoryStream();
                stream.CopyTo(copy);
                return copy.ToArray();
            })
            .ToList();

        Assert.Equal(2, images.Count);
        Assert.Contains(images, bytes => bytes.SequenceEqual(RedPng));
        Assert.Contains(images, bytes => bytes.SequenceEqual(BluePng));
    }

    private static ApplicationWordReportGeneratedFile WordFile(string fileName, byte[] content) =>
        new()
        {
            FileName = fileName,
            Content = content,
            ContentType = "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
        };

    private static byte[] CreatePersonDocument(string personName, byte[] png)
    {
        using var stream = new MemoryStream();
        using (var document = WordprocessingDocument.Create(stream, WordprocessingDocumentType.Document))
        {
            var main = document.AddMainDocumentPart();
            main.Document = new Document(new Body());
            var imagePart = main.AddImagePart(ImagePartType.Png);
            using (var pngStream = new MemoryStream(png, writable: false))
                imagePart.FeedData(pngStream);
            var imageId = main.GetIdOfPart(imagePart);

            var body = main.Document.Body!;
            body.AppendChild(new Paragraph(new Run(new Text(personName))));
            body.AppendChild(new Paragraph(new Run(CreateDrawing(imageId))));
            body.AppendChild(new SectionProperties(
                new PageSize { Width = 11906, Height = 16838 },
                new PageMargin
                {
                    Top = 1134,
                    Right = 567,
                    Bottom = 1134,
                    Left = 1701,
                    Header = 567,
                    Footer = 567,
                    Gutter = 0,
                }));
            main.Document.Save();
        }

        return stream.ToArray();
    }

    private static Drawing CreateDrawing(string relationshipId)
    {
        const long cx = 914400;
        const long cy = 914400;
        return new Drawing(
            new DW.Inline(
                new DW.Extent { Cx = cx, Cy = cy },
                new DW.EffectExtent { LeftEdge = 0, TopEdge = 0, RightEdge = 0, BottomEdge = 0 },
                new DW.DocProperties { Id = 1U, Name = "Photo" },
                new DW.NonVisualGraphicFrameDrawingProperties(new A.GraphicFrameLocks { NoChangeAspect = true }),
                new A.Graphic(
                    new A.GraphicData(
                        new PIC.Picture(
                            new PIC.NonVisualPictureProperties(
                                new PIC.NonVisualDrawingProperties { Id = 1U, Name = "Photo.png" },
                                new PIC.NonVisualPictureDrawingProperties()),
                            new PIC.BlipFill(
                                new A.Blip { Embed = relationshipId },
                                new A.Stretch(new A.FillRectangle())),
                            new PIC.ShapeProperties(
                                new A.Transform2D(
                                    new A.Offset { X = 0, Y = 0 },
                                    new A.Extents { Cx = cx, Cy = cy }),
                                new A.PresetGeometry(new A.AdjustValueList())
                                {
                                    Preset = A.ShapeTypeValues.Rectangle,
                                })))
                    {
                        Uri = "http://schemas.openxmlformats.org/drawingml/2006/picture",
                    }))
            {
                DistanceFromTop = 0,
                DistanceFromBottom = 0,
                DistanceFromLeft = 0,
                DistanceFromRight = 0,
            });
    }
}