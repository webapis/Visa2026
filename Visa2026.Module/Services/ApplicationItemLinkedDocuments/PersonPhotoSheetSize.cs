using System;
using System.Collections.Generic;
using System.Linq;

namespace Visa2026.Module.Services.ApplicationItemLinkedDocuments;

/// <summary>Photo sizes an officer can choose for the Document copies Photos sheet. Values are stored on the queued batch.</summary>
public enum PersonPhotoSheetSize
{
    Cm3x4 = 0,
    Cm35x45 = 1,
    Cm4x6 = 2,
    Cm2x3 = 3,
    Cm5x5 = 4,
    Cm5x7 = 5,
    Cm6x8 = 6,
    Cm9x13 = 7,
    Cm10x15 = 8,
}

public sealed record PersonPhotoSheetSizeInfo(
    PersonPhotoSheetSize Size,
    string Label,
    string FileKey,
    double WidthMm,
    double HeightMm);

public static class PersonPhotoSheetSizes
{
    public const PersonPhotoSheetSize Default = PersonPhotoSheetSize.Cm3x4;

    public static IReadOnlyList<PersonPhotoSheetSizeInfo> All { get; } =
    [
        new(PersonPhotoSheetSize.Cm2x3, "2×3 cm", "2x3", 20, 30),
        new(PersonPhotoSheetSize.Cm3x4, "3×4 cm", "3x4", 30, 40),
        new(PersonPhotoSheetSize.Cm35x45, "3.5×4.5 cm", "35x45", 35, 45),
        new(PersonPhotoSheetSize.Cm4x6, "4×6 cm", "4x6", 40, 60),
        new(PersonPhotoSheetSize.Cm5x5, "5×5 cm", "5x5", 50, 50),
        new(PersonPhotoSheetSize.Cm5x7, "5×7 cm", "5x7", 50, 70),
        new(PersonPhotoSheetSize.Cm6x8, "6×8 cm", "6x8", 60, 80),
        new(PersonPhotoSheetSize.Cm9x13, "9×13 cm", "9x13", 90, 130),
        new(PersonPhotoSheetSize.Cm10x15, "10×15 cm", "10x15", 100, 150),
    ];

    /// <summary>Maps a stored or posted code to a known size. Unknown codes fall back to 3×4 cm.</summary>
    public static PersonPhotoSheetSize Normalize(int code) =>
        Enum.IsDefined(typeof(PersonPhotoSheetSize), code) ? (PersonPhotoSheetSize)code : Default;

    public static PersonPhotoSheetSizeInfo Get(PersonPhotoSheetSize size)
    {
        foreach (var info in All)
        {
            if (info.Size == size)
                return info;
        }

        return All.First(info => info.Size == Default);
    }

    public static PersonPhotoSheetSizeInfo Get(int code) => Get(Normalize(code));
}
