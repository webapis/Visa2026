using System;
using System.Collections.Generic;
using System.IO;
using PdfSharpCore.Drawing;
using PdfSharpCore.Pdf;

namespace Visa2026.Module.Services.ApplicationItemLinkedDocuments;

/// <summary>
/// A4 portrait sheet of person photos for Document copies. Default size is 3×4 cm (see <see cref="PersonPhotoSheetSize"/>).
/// Each person is repeated the chosen number of times, left to right. Default is one photo per person.
/// The dashed box is the scissors cut. The full name sits in the padding under the photo.
/// </summary>
public static class PersonPhotoSheetPdfBuilder
{
    public const int CopiesPerPerson = 1;

    public const int MaxCopiesPerPerson = 3;

    public static int ClampCopies(int copiesPerPerson) =>
        Math.Clamp(copiesPerPerson <= 0 ? CopiesPerPerson : copiesPerPerson, CopiesPerPerson, MaxCopiesPerPerson);

    private const double PageWidthMm = 210;
    private const double PageHeightMm = 297;
    private const double MarginLeftMm = 8;
    private const double MarginTopMm = 6;
    private const double MarginBottomMm = 5;
    private const double GapXMm = 3.2;
    private const double GapYMm = 1.4;
    private const double TileSidePadMm = 3;
    private const double PhotoTopPadMm = 2.4;
    private const double NameTopGapMm = 1.2;
    private const double NameAreaMm = 13.1;

    private readonly record struct Layout(
        double PhotoWidthMm,
        double PhotoHeightMm,
        double TileWidthMm,
        double TileHeightMm,
        int Columns,
        int RowsPerPage);

    private static Layout CreateLayout(PersonPhotoSheetSize size)
    {
        var sizeClamped = PersonPhotoSheetSize.From(size.WidthMm, size.HeightMm);
        var tileWidth = sizeClamped.WidthMm + 2 * TileSidePadMm;
        var tileHeight = PhotoTopPadMm + sizeClamped.HeightMm + NameAreaMm;
        var usableWidth = PageWidthMm - 2 * MarginLeftMm;
        var columns = Math.Max(1, (int)Math.Floor((usableWidth + GapXMm) / (tileWidth + GapXMm)));
        var usableHeight = PageHeightMm - MarginTopMm - MarginBottomMm;
        var rows = Math.Max(1, (int)Math.Floor((usableHeight + GapYMm) / (tileHeight + GapYMm)));
        return new Layout(sizeClamped.WidthMm, sizeClamped.HeightMm, tileWidth, tileHeight, columns, rows);
    }

    public static bool TryBuild(
        IReadOnlyList<PersonPhotoSheetPerson>? people,
        out byte[] pdf,
        int copiesPerPerson = CopiesPerPerson,
        PersonPhotoSheetSize size = default)
    {
        pdf = Array.Empty<byte>();
        var tiles = ExpandTiles(people, copiesPerPerson);
        if (tiles.Count == 0)
            return false;

        var layout = CreateLayout(size);
        var tilesPerPage = layout.Columns * layout.RowsPerPage;
        if (tilesPerPage <= 0)
            return false;

        using var document = new PdfDocument();
        var streams = new List<MemoryStream>();
        var images = new List<XImage>();
        try
        {
            for (var offset = 0; offset < tiles.Count; offset += tilesPerPage)
            {
                var page = document.AddPage();
                page.Width = XUnit.FromPoint(Mm(PageWidthMm));
                page.Height = XUnit.FromPoint(Mm(PageHeightMm));
                using var gfx = XGraphics.FromPdfPage(page);
                var count = Math.Min(tilesPerPage, tiles.Count - offset);
                for (var i = 0; i < count; i++)
                    DrawTile(gfx, layout, tiles[offset + i], i, streams, images);
            }

            using var output = new MemoryStream();
            document.Save(output, false);
            pdf = output.ToArray();
            return pdf.Length > 0;
        }
        finally
        {
            foreach (var image in images)
                image.Dispose();
            foreach (var stream in streams)
                stream.Dispose();
        }
    }

    public static int PageCount(
        int printablePeople,
        int copiesPerPerson = CopiesPerPerson,
        PersonPhotoSheetSize size = default)
    {
        if (printablePeople <= 0)
            return 0;

        var tiles = printablePeople * ClampCopies(copiesPerPerson);
        var layout = CreateLayout(size);
        var perPage = layout.Columns * layout.RowsPerPage;
        return (tiles + perPage - 1) / perPage;
    }

    private static List<PersonPhotoSheetPerson> ExpandTiles(
        IReadOnlyList<PersonPhotoSheetPerson>? people,
        int copiesPerPerson)
    {
        var tiles = new List<PersonPhotoSheetPerson>();
        if (people == null)
            return tiles;

        var copies = ClampCopies(copiesPerPerson);
        foreach (var person in people)
        {
            if (person?.PhotoBytes == null || person.PhotoBytes.Length == 0)
                continue;

            for (var copy = 0; copy < copies; copy++)
                tiles.Add(person);
        }

        return tiles;
    }

    private static void DrawTile(
        XGraphics gfx,
        Layout layout,
        PersonPhotoSheetPerson person,
        int indexOnPage,
        List<MemoryStream> streams,
        List<XImage> images)
    {
        var col = indexOnPage % layout.Columns;
        var row = indexOnPage / layout.Columns;
        var gridWidth = layout.Columns * layout.TileWidthMm + (layout.Columns - 1) * GapXMm;
        var originX = (PageWidthMm - gridWidth) / 2.0;
        var x = Mm(originX + col * (layout.TileWidthMm + GapXMm));
        var y = Mm(MarginTopMm + row * (layout.TileHeightMm + GapYMm));
        var tileW = Mm(layout.TileWidthMm);
        var tileH = Mm(layout.TileHeightMm);

        var cutPen = new XPen(XColors.Gray, 0.4) { DashStyle = XDashStyle.Dash };
        gfx.DrawRectangle(cutPen, x, y, tileW, tileH);

        var photoX = x + (tileW - Mm(layout.PhotoWidthMm)) / 2.0;
        var photoY = y + Mm(PhotoTopPadMm);
        var photoW = Mm(layout.PhotoWidthMm);
        var photoH = Mm(layout.PhotoHeightMm);

        try
        {
            var stream = new MemoryStream(person.PhotoBytes!, writable: false);
            streams.Add(stream);
            var image = XImage.FromStream(() => stream);
            images.Add(image);
            DrawImageCover(gfx, image, photoX, photoY, photoW, photoH);
        }
        catch
        {
            gfx.DrawRectangle(XPens.LightGray, photoX, photoY, photoW, photoH);
        }

        var name = string.IsNullOrWhiteSpace(person.FullName) ? string.Empty : person.FullName.Trim();
        if (name.Length == 0)
            return;

        var font = CreateNameFont();
        var nameRect = new XRect(
            photoX,
            photoY + photoH + Mm(NameTopGapMm),
            photoW,
            Mm(NameAreaMm - NameTopGapMm - 1.2));
        DrawWrappedName(gfx, name, font, nameRect);
    }

    /// <summary>
    /// Fills the box with the photo. Horizontal overflow is centered.
    /// Vertical overflow is cropped from the bottom so the top of the head stays visible.
    /// </summary>
    private static void DrawImageCover(XGraphics gfx, XImage image, double x, double y, double width, double height)
    {
        var imageWidth = (double)image.PixelWidth;
        var imageHeight = (double)image.PixelHeight;
        if (imageWidth <= 0 || imageHeight <= 0)
        {
            gfx.DrawImage(image, x, y, width, height);
            return;
        }

        var placed = CoverPlacement(imageWidth, imageHeight, x, y, width, height);
        if (Math.Abs(placed.Width - width) < 0.01 && Math.Abs(placed.Height - height) < 0.01)
        {
            gfx.DrawImage(image, x, y, width, height);
            return;
        }

        var state = gfx.Save();
        gfx.IntersectClip(new XRect(x, y, width, height));
        gfx.DrawImage(image, placed.X, placed.Y, placed.Width, placed.Height);
        gfx.Restore(state);
    }

    internal static (double X, double Y, double Width, double Height) CoverPlacement(
        double imageWidth,
        double imageHeight,
        double x,
        double y,
        double width,
        double height)
    {
        var scale = Math.Max(width / imageWidth, height / imageHeight);
        var drawW = imageWidth * scale;
        var drawH = imageHeight * scale;
        var drawX = x + (width - drawW) / 2.0;
        var drawY = y;
        return (drawX, drawY, drawW, drawH);
    }

    private static void DrawWrappedName(XGraphics gfx, string name, XFont font, XRect rect)
    {
        var words = name.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var lines = new List<string>();
        var current = string.Empty;
        foreach (var word in words)
        {
            var candidate = current.Length == 0 ? word : current + " " + word;
            if (gfx.MeasureString(candidate, font).Width <= rect.Width || current.Length == 0)
            {
                current = candidate;
                continue;
            }

            lines.Add(current);
            current = word;
            if (lines.Count == 2)
                break;
        }

        if (lines.Count < 2 && current.Length > 0)
            lines.Add(current);

        var lineHeight = font.GetHeight();
        var blockHeight = lines.Count * lineHeight;
        var top = rect.Y + Math.Max(0, (rect.Height - blockHeight) / 2.0);
        for (var i = 0; i < lines.Count && i < 2; i++)
        {
            gfx.DrawString(
                lines[i],
                font,
                XBrushes.Black,
                new XRect(rect.X, top + i * lineHeight, rect.Width, lineHeight),
                XStringFormats.TopCenter);
        }
    }

    private static XFont CreateNameFont()
    {
        try
        {
            return new XFont("Segoe UI", 6.2, XFontStyle.Bold);
        }
        catch
        {
            return new XFont("Arial", 6.2, XFontStyle.Bold);
        }
    }

    private static double Mm(double mm) => mm * 72.0 / 25.4;
}

public sealed class PersonPhotoSheetPerson
{
    public string FullName { get; init; } = string.Empty;

    public byte[]? PhotoBytes { get; init; }
}
