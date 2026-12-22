using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Visa2026.Module.Services.ApplicationItemLinkedDocuments;

/// <summary>
/// Photo size (millimetres) the officer chose for the Document copies Photos sheet.
/// Presets cover common sizes. Plus and minus steppers can set any width and height within the limits.
/// </summary>
public readonly record struct PersonPhotoSheetSize(int WidthMm, int HeightMm)
{
    public const int MinWidthMm = 15;
    public const int MaxWidthMm = 150;
    public const int MinHeightMm = 20;
    public const int MaxHeightMm = 200;

    /// <summary>One step of the plus and minus buttons.</summary>
    public const int StepMm = 1;

    public static PersonPhotoSheetSize Default { get; } = new(30, 40);

    public static IReadOnlyList<PersonPhotoSheetSize> Presets { get; } =
    [
        new(20, 30),
        new(30, 40),
        new(35, 45),
        new(40, 60),
        new(50, 50),
        new(50, 70),
        new(60, 80),
        new(90, 130),
        new(100, 150),
    ];

    /// <summary>Builds a size from stored values. Missing width or height falls back to the preset code, then 3×4 cm.</summary>
    public static PersonPhotoSheetSize From(int widthMm, int heightMm, int legacyCode = 0)
    {
        if (widthMm > 0 && heightMm > 0)
            return new PersonPhotoSheetSize(widthMm, heightMm).Clamp();

        return FromLegacyCode(legacyCode);
    }

    /// <summary>Maps the older stored size code to a preset. Unknown codes fall back to 3×4 cm.</summary>
    public static PersonPhotoSheetSize FromLegacyCode(int code) => code switch
    {
        1 => new(35, 45),
        2 => new(40, 60),
        3 => new(20, 30),
        4 => new(50, 50),
        5 => new(50, 70),
        6 => new(60, 80),
        7 => new(90, 130),
        8 => new(100, 150),
        _ => Default,
    };

    /// <summary>Preset code kept on older batch rows. Custom sizes store <c>0</c>.</summary>
    public int LegacyCode
    {
        get
        {
            for (var code = 0; code <= 8; code++)
            {
                if (FromLegacyCode(code) == this)
                    return code;
            }

            return 0;
        }
    }

    public PersonPhotoSheetSize Clamp() =>
        new(Math.Clamp(WidthMm, MinWidthMm, MaxWidthMm), Math.Clamp(HeightMm, MinHeightMm, MaxHeightMm));

    public PersonPhotoSheetSize WithWidthStep(int steps) => (this with { WidthMm = WidthMm + steps * StepMm }).Clamp();

    public PersonPhotoSheetSize WithHeightStep(int steps) => (this with { HeightMm = HeightMm + steps * StepMm }).Clamp();

    public bool IsPreset => Presets.Contains(this);

    /// <summary>Text such as <c>3×4 cm</c> or <c>3.5×4.5 cm</c>.</summary>
    public string Label => $"{Cm(WidthMm)}×{Cm(HeightMm)} cm";

    /// <summary>File-name part such as <c>3x4</c> or <c>3.5x4.5</c>.</summary>
    public string FileKey => $"{Cm(WidthMm)}x{Cm(HeightMm)}";

    public static string Cm(int mm) => (mm / 10.0).ToString("0.#", CultureInfo.InvariantCulture);
}