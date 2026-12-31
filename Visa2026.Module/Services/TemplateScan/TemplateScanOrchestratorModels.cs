#nullable enable

using Visa2026.Module.BusinessObjects;
using Visa2026.Module.Services.TemplateConvert;

namespace Visa2026.Module.Services.TemplateScan;

public sealed class TemplateScanAnalysis
{
    public required ScanNormalizedInput NormalizedInput { get; init; }

    public required ScanSuitabilityReport Suitability { get; init; }

    public required ScanFieldPlan FieldPlan { get; init; }

    public required ApplicationProfilePlaceholderSet PlaceholderSet { get; init; }

    public required ScanAuthoringPlaybook Playbook { get; init; }

    public required string TemplateName { get; init; }

    public ApplicationProfileTemplateDataScope DataScope { get; init; } = ApplicationProfileTemplateDataScope.ApplicationHeader;

    public ScanKind ScanKind { get; init; } = ScanKind.BlankForm;

    public IReadOnlyList<ScanOcrLine> OcrLines { get; init; } = Array.Empty<ScanOcrLine>();

    public IReadOnlyList<ScanValueHint> ValueHints { get; init; } = Array.Empty<ScanValueHint>();

    public bool CanGenerate =>
        Suitability.CanContinue && FieldPlan.HasMappedFields;
}

public sealed class ScanDraftDocxRequest
{
    public required ScanDocxLayoutProposal Layout { get; init; }

    public required ScanFieldPlan FieldPlan { get; init; }
}

public sealed class ScanDraftDocxResult
{
    public required byte[] Content { get; init; }

    public required IReadOnlyList<string> EmittedTokens { get; init; }
}

public sealed class TemplateScanOutcome
{
    public required byte[] Content { get; init; }

    public required TemplateDocumentOutline Outline { get; init; }

    public required TemplateValidationReport Validation { get; init; }

    public required IReadOnlyList<string> Errors { get; init; }

    public required IReadOnlyList<string> Warnings { get; init; }

    public required IReadOnlyList<ScanGap> Gaps { get; init; }

    public required IReadOnlyList<string> EmittedTokens { get; init; }

    public ApplicationProfileTemplateKind TemplateKind { get; init; } = ApplicationProfileTemplateKind.Word;

    public TemplateSourceFormat SourceFormat { get; init; } = TemplateSourceFormat.Docx;

    public bool HasErrors => Errors.Count > 0;

    public bool HasWarnings => Warnings.Count > 0;

    public bool CanApprove => Errors.Count == 0;
}

public sealed class TemplateScanSaveRequest
{
    public required DevExpress.ExpressApp.IObjectSpace ObjectSpace { get; init; }

    public required ApplicationProfile Profile { get; init; }

    public required string TemplateName { get; init; }

    public required ApplicationProfileTemplateDataScope DataScope { get; init; }

    public required ApplicationProfileTemplateCatalogScope CatalogScope { get; init; }

    public required byte[] Content { get; init; }

    public required string FileName { get; init; }

    /// <summary>Yellow-marked upload. Review placeholders / Remap unmarked reopen these bytes after Approve.</summary>
    public byte[]? SourceContent { get; init; }

    public string? SourceFileName { get; init; }

    public string? ReviewPlanJson { get; init; }

    public ApplicationProfileTemplateKind TemplateKind { get; init; } = ApplicationProfileTemplateKind.Word;

    public Guid? ApplicableProjectContractId { get; init; }

    public Guid? ApplicableDepartmentId { get; init; }

    public Guid? ApplicableMigrationServiceId { get; init; }

    public Guid? ApplicableTargetApplicationProfileId { get; init; }

    public Guid? ApplicableSubmitToApprovingMinistryId { get; init; }

    public Guid? ApplicableSubmitToMigrationServiceId { get; init; }

    public string? ApplicableContractorMinistry { get; init; }

    /// <summary>
    /// True for Review placeholders so the same Word/Excel catalog name is replaced.
    /// False for Create from yellow marks so a taken roster name becomes a new <c>_2</c> row.
    /// </summary>
    public bool AllowOverwriteByName { get; init; } = true;
}
