using System;
using System.Collections.Generic;
using System.IO;
using PdfSharpCore.Drawing;
using PdfSharpCore.Pdf;

namespace Visa2026.Module.Services.ApplicationItemLinkedDocuments;

/// <summary>
/// A4 portrait sheet of 3×4 cm person photos for Document copies.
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
    private const double TileWidthMm = 36;
    private const double TileHeightMm = 55.5;
    private const double GapXMm = 3.2;
    private const double GapYMm = 1.4;
    private const double PhotoWidthMm = 30;
    private const double PhotoHeightMm = 40;
    private const double PhotoTopPadMm = 2.4;
    private const double NameTopGapMm = 1.2;
    private const int Columns = 5;

    public static bool TryBuild(
        IReadOnlyList<PersonPhotoSheetPerson>? people,
        out byte[] pdf,
        int copiesPerPerson = CopiesPerPerson)
    {
        pdf = Array.Empty<byte>();
        var tiles = ExpandTiles(people, copiesPerPerson);
        if (tiles.Count == 0)
            return false;

        var rowsPerPage = RowsPerPage();
        var tilesPerPage = Columns * rowsPerPage;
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
                    DrawTile(gfx, tiles[offset + i], i, streams, images);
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

    public static int PageCount(int printablePeople)
    {
        if (printablePeople <= 0)
            return 0;

        var tiles = printablePeople * CopiesPerPerson;
        var perPage = Columns * RowsPerPage();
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

    private static int RowsPerPage()
    {
        var usable = PageHeightMm - MarginTopMm - MarginBottomMm;
        var stride = TileHeightMm + GapYMm;
        return Math.Max(1, (int)Math.Floor((usable + GapYMm) / stride));
    }

    private static void DrawTile(
        XGraphics gfx,
        PersonPhotoSheetPerson person,
        int indexOnPage,
        List<MemoryStream> streams,
        List<XImage> images)
    {
        var col = indexOnPage % Columns;
        var row = indexOnPage / Columns;
        var gridWidth = Columns * TileWidthMm + (Columns - 1) * GapXMm;
        var originX = (PageWidthMm - gridWidth) / 2.0;
        var x = Mm(originX + col * (TileWidthMm + GapXMm));
        var y = Mm(MarginTopMm + row * (TileHeightMm + GapYMm));
        var tileW = Mm(TileWidthMm);
        var tileH = Mm(TileHeightMm);

        var cutPen = new XPen(XColors.Gray, 0.4) { DashStyle = XDashStyle.Dash };
        gfx.DrawRectangle(cutPen, x, y, tileW, tileH);

        var photoX = x + (tileW - Mm(PhotoWidthMm)) / 2.0;
        var photoY = y + Mm(PhotoTopPadMm);
        var photoW = Mm(PhotoWidthMm);
        var photoH = Mm(PhotoHeightMm);

        try
        {
            var stream = new MemoryStream(person.PhotoBytes!, writable: false);
            streams.Add(stream);
            var image = XImage.FromStream(() => stream);
            images.Add(image);
            gfx.DrawImage(image, photoX, photoY, photoW, photoH);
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
            Mm(TileHeightMm - PhotoTopPadMm - PhotoHeightMm - NameTopGapMm - 1.2));
        DrawWrappedName(gfx, name, font, nameRect);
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
