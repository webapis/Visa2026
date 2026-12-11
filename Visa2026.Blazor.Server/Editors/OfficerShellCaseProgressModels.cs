using Visa2026.Module.Services.PreviewSlot;

namespace Visa2026.Blazor.Server.Editors;

public sealed class OfficerShellCaseProgressAdvanceRequest
{
    public string? StateCode { get; init; }

    public string Notes { get; init; } = string.Empty;

    public DateTime Date { get; init; }

    public string? LetterFileName { get; init; }

    public byte[]? LetterContent { get; init; }

    public string? ProcessNumber { get; init; }

    public string? ResultNumber { get; init; }

    public string? SubmissionDocumentNumber { get; init; }

    public bool ExceptionalDate { get; init; }

    public IReadOnlyList<ProgressLetterInlineFile> AdditionalFiles { get; init; }
        = Array.Empty<ProgressLetterInlineFile>();
}

public sealed class OfficerShellCaseProgressStepCorrection
{
    public Guid ProgressId { get; init; }

    public DateTime Date { get; init; }

    public string? SubmissionDocumentNumber { get; init; }

    public string? ResultNumber { get; init; }

    public string? ProcessNumber { get; init; }

    public bool ExceptionalDate { get; init; }
}

public sealed class OfficerShellCaseProgressFileChange
{
    public Guid ProgressId { get; init; }

    public Guid? FileId { get; init; }

    public bool Remove { get; init; }

    public int Slot { get; init; }

    public string FileName { get; init; } = string.Empty;

    public byte[] Content { get; init; } = Array.Empty<byte>();
}

public sealed class OfficerShellCaseMigrationSubmissionRequest
{
    public DateTime Date { get; init; }

    public string? DocumentNumber { get; init; }

    public string? FileName { get; init; }

    public byte[]? FileContent { get; init; }
}

public sealed class OfficerShellCaseProgressRevertRequest
{
    public string? StepKey { get; init; }
}

/// <summary>
/// Pen-edit draft captured for the case ribbon. <see cref="Failed"/> means the
/// officer changed the step but the values cannot be stored yet.
/// </summary>
public sealed class ProgressStepDraftPrepare
{
    public bool Failed { get; init; }

    public OfficerShellCaseProgressStepCorrection? Request { get; init; }

    public IReadOnlyList<OfficerShellCaseProgressFileChange> Files { get; init; }
        = Array.Empty<OfficerShellCaseProgressFileChange>();

    public OfficerShellCaseMigrationSubmissionRequest? Submission { get; init; }

    public bool HasWork => Request != null || Files.Count > 0 || Submission != null;

    public static ProgressStepDraftPrepare None() => new();

    public static ProgressStepDraftPrepare Invalid() => new() { Failed = true };

    public static ProgressStepDraftPrepare Ready(OfficerShellCaseProgressStepCorrection request) =>
        new() { Request = request };
}

public sealed class OfficerShellCaseProgressFileUpload
{
    public string FileName { get; init; } = string.Empty;

    public byte[] Content { get; init; } = Array.Empty<byte>();

    public Guid? ProgressId { get; init; }
}
