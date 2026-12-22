using Visa2026.Module.BusinessObjects;
using Visa2026.Module.Services.ApplicationItemLinkedDocuments;

namespace Visa2026.Module.Services;

/// <summary>Package ZIP options for Document copies (mirrors <see cref="PdfBatchEnqueueOptions"/>).</summary>
public sealed class ApplicationItemDocumentPackageOptions
{
    public bool IncludeDiplomaFiles { get; set; } = true;

    public PdfBatchDiplomaScope DiplomaScope { get; set; } = PdfBatchDiplomaScope.AllEducations;

    public PdfSupportingZipMergeOption SupportingZipMergeOption { get; set; } =
        PdfSupportingZipMergeOption.IndividualFilesAndMergedPdfs;

    public bool IncludeMergedDiplomaPdf { get; set; }

    public bool IncludePassportCopies { get; set; } = true;

    public bool IncludeVisaCopies { get; set; } = true;

    public bool IncludeMedicalRecordCopies { get; set; } = true;

    public bool IncludeAddressOfResidenceCopies { get; set; } = true;

    public bool IncludeWorkPermitCopies { get; set; } = true;

    public bool IncludeInvitationCopies { get; set; } = true;

    public bool IncludeFamilyRelationshipCopies { get; set; } = true;

    /// <summary>3×4 photos printed for each person on this Document copies screen. Default 1, maximum 3.</summary>
    public int PhotoCopiesPerPerson { get; set; } = PersonPhotoSheetPdfBuilder.CopiesPerPerson;

    /// <summary>Photo width on the Photos sheet, in millimetres. Default 30 (3 cm).</summary>
    public int PhotoWidthMm { get; set; } = PersonPhotoSheetSize.Default.WidthMm;

    /// <summary>Photo height on the Photos sheet, in millimetres. Default 40 (4 cm).</summary>
    public int PhotoHeightMm { get; set; } = PersonPhotoSheetSize.Default.HeightMm;

    public PersonPhotoSheetSize PhotoSize => PersonPhotoSheetSize.From(PhotoWidthMm, PhotoHeightMm);

    public void SetPhotoSize(PersonPhotoSheetSize size)
    {
        var clamped = size.Clamp();
        PhotoWidthMm = clamped.WidthMm;
        PhotoHeightMm = clamped.HeightMm;
    }

    public bool ShowMergedDiplomaOption =>
        IncludeDiplomaFiles
        && SupportingZipMergeOption != PdfSupportingZipMergeOption.IndividualFilesOnly;

    public static ApplicationItemDocumentPackageOptions CreateDefaults() => new();

    public void ResetToDefaults()
    {
        IncludeDiplomaFiles = true;
        DiplomaScope = PdfBatchDiplomaScope.AllEducations;
        SupportingZipMergeOption = PdfSupportingZipMergeOption.IndividualFilesAndMergedPdfs;
        IncludeMergedDiplomaPdf = false;
        IncludePassportCopies = true;
        IncludeVisaCopies = true;
        IncludeMedicalRecordCopies = true;
        IncludeAddressOfResidenceCopies = true;
        IncludeWorkPermitCopies = true;
        IncludeInvitationCopies = true;
        IncludeFamilyRelationshipCopies = true;
        PhotoCopiesPerPerson = PersonPhotoSheetPdfBuilder.CopiesPerPerson;
        PhotoWidthMm = PersonPhotoSheetSize.Default.WidthMm;
        PhotoHeightMm = PersonPhotoSheetSize.Default.HeightMm;
    }

    public void ApplyTo(PdfBatchEnqueueOptions target)
    {
        target.IncludeDiplomaFiles = IncludeDiplomaFiles;
        target.DiplomaScope = DiplomaScope;
        target.SupportingZipMergeOption = SupportingZipMergeOption;
        target.IncludeMergedDiplomaPdf = ShowMergedDiplomaOption && IncludeMergedDiplomaPdf;
        target.IncludePassportCopies = IncludePassportCopies;
        target.IncludeVisaCopies = IncludeVisaCopies;
        target.IncludeMedicalRecordCopies = IncludeMedicalRecordCopies;
        target.IncludeAddressOfResidenceCopies = IncludeAddressOfResidenceCopies;
        target.IncludeWorkPermitCopies = IncludeWorkPermitCopies;
        target.IncludeInvitationCopies = IncludeInvitationCopies;
        target.IncludeFamilyRelationshipCopies = IncludeFamilyRelationshipCopies;
        target.PhotoCopiesPerPerson = PersonPhotoSheetPdfBuilder.ClampCopies(PhotoCopiesPerPerson);
        var photoSize = PhotoSize;
        target.PhotoWidthMm = photoSize.WidthMm;
        target.PhotoHeightMm = photoSize.HeightMm;
        target.PhotoSizeCode = photoSize.LegacyCode;
    }
}
