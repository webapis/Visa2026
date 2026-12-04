using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Visa2026.Module.BusinessObjects;

namespace Visa2026.Module.Services.ApplicationWorkspace;

public sealed class ApplicationWorkspaceCaseView
{
    public ApplicationWorkspaceCaseChrome Chrome { get; init; } = new();

    public IReadOnlyList<ApplicationWorkspaceCaseSummaryTile> SummaryTiles { get; init; }
        = Array.Empty<ApplicationWorkspaceCaseSummaryTile>();

    public IReadOnlyList<ApplicationWorkspaceCaseHeaderField> HeaderFields { get; set; }
        = Array.Empty<ApplicationWorkspaceCaseHeaderField>();

    public ApplicationProfileInstanceOrganizationLetterhead OrganizationLetterhead { get; init; } = new();

    public IReadOnlyList<ApplicationWorkspaceCaseLinkedTile> LinkedRecordTiles { get; init; }
        = Array.Empty<ApplicationWorkspaceCaseLinkedTile>();

    public IReadOnlyList<ApplicationWorkspaceCaseIssuedTile> IssuedRecordTiles { get; set; }
        = Array.Empty<ApplicationWorkspaceCaseIssuedTile>();

    public IReadOnlyList<ApplicationWorkspaceCaseProgressStep> ProgressSteps { get; init; }
        = Array.Empty<ApplicationWorkspaceCaseProgressStep>();

    public IReadOnlyList<ApplicationWorkspaceCasePerson> People { get; init; }
        = Array.Empty<ApplicationWorkspaceCasePerson>();

    /// <summary>Roster people not excluded by a Seretmezlik letter (Resminamalar / Document copies scope).</summary>
    public IReadOnlyList<ApplicationWorkspaceCasePerson> ActivePeople =>
        People.Where(p => !p.IsExcluded).ToList();

    public int ExcludedPeopleCount => People.Count(p => p.IsExcluded);

    public IReadOnlyList<ApplicationWorkspaceCaseActivity> Activities { get; init; }
        = Array.Empty<ApplicationWorkspaceCaseActivity>();

    public ApplicationWorkspaceCasePeopleSummary PeopleSummary { get; init; } = new();

    public IReadOnlyDictionary<string, int> LinkedRecordsSummary { get; init; }
        = new Dictionary<string, int>();

    public ApplicationWorkspaceCaseSlaDashboard Sla { get; init; } = new();

    /// <summary>
    /// Visa-and-work-permit extension only, and only after every work permit is issued.
    /// Null on every other case.
    /// </summary>
    public VisaIssuePassportWait? VisaPassportWait { get; init; }
}

public enum ApplicationWorkspaceCaseSummaryFillState
{
    Empty = 0,
    Default = 1,
    Officer = 2,
}

public static class ApplicationWorkspaceCaseSummaryFill
{
    public static string CssToken(ApplicationWorkspaceCaseSummaryFillState state) => state switch
    {
        ApplicationWorkspaceCaseSummaryFillState.Empty => "empty",
        ApplicationWorkspaceCaseSummaryFillState.Default => "default",
        _ => "officer",
    };

    public static ApplicationWorkspaceCaseSummaryFillState Resolve(bool isEmpty, bool matchesDefault)
    {
        if (isEmpty)
            return ApplicationWorkspaceCaseSummaryFillState.Empty;
        return matchesDefault
            ? ApplicationWorkspaceCaseSummaryFillState.Default
            : ApplicationWorkspaceCaseSummaryFillState.Officer;
    }
}

public sealed class ApplicationWorkspaceCaseSummaryTile
{
    public string Key { get; init; } = string.Empty;

    public string Label { get; init; } = string.Empty;

    public string Value { get; init; } = string.Empty;

    public string Tone { get; init; } = "blue";

    public string Glyph { get; init; } = "•";

    public ApplicationWorkspaceCaseSummaryFillState FillState { get; init; }
}

public enum ApplicationWorkspaceCaseHeaderFieldKind
{
    Lookup = 0,
    Date = 1,
    Text = 2,
    CommaSeparatedMultiSelect = 3,
    ShortText = 4,
    /// <summary>Case summary Address 1/2 — display + pen/plus create-edit.</summary>
    AddressObject = 5,
}

public sealed class ApplicationWorkspaceLookupOption
{
    public Guid Id { get; init; }

    public string DisplayName { get; init; } = string.Empty;

    /// <summary>Secondary line (e.g. people full names on a target Application Profile Instance).</summary>
    public string Detail { get; init; } = string.Empty;

    /// <summary>
    /// Free-text index for client search dialogs (application number, profile name, people names,
    /// address diacritic haystack). When empty, UIs fall back to <see cref="DisplayName"/>.
    /// </summary>
    public string SearchText { get; init; } = string.Empty;
}

public sealed class ApplicationWorkspaceCaseHeaderField
{
    public string Key { get; init; } = string.Empty;

    public string Label { get; init; } = string.Empty;

    public ApplicationWorkspaceCaseHeaderFieldKind Kind { get; init; }

    public string Tone { get; init; } = "blue";

    public string Glyph { get; init; } = "•";

    public Guid? SelectedId { get; set; }

    public string Value { get; set; } = string.Empty;

    public string DisplayValue { get; set; } = "—";

    public bool ReadOnly { get; init; }

    public int? MaxLength { get; init; }

    public IReadOnlyList<ApplicationWorkspaceLookupOption> Options { get; set; }
        = Array.Empty<ApplicationWorkspaceLookupOption>();

    /// <summary>Catalog labels for <see cref="CommaSeparatedMultiSelect"/> fields (e.g. border zone names).</summary>
    public IReadOnlyList<string> MultiSelectOptions { get; init; } = Array.Empty<string>();

    public ApplicationWorkspaceCaseSummaryFillState FillState { get; init; }

    /// <summary>
    /// Calendar value for <see cref="ApplicationWorkspaceCaseHeaderFieldKind.Date"/>.
    /// <see cref="Value"/> stays <c>yyyy-MM-dd</c> so save parsing is unchanged.
    /// </summary>
    public DateTime? EditorDate =>
        Kind == ApplicationWorkspaceCaseHeaderFieldKind.Date
        && DateTime.TryParseExact(Value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
            ? date
            : null;

    public static string FormatEditorDate(DateTime? date) =>
        date.HasValue ? date.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) : string.Empty;
}

public sealed class ApplicationWorkspaceCaseHeaderFieldUpdate
{
    public string Key { get; init; } = string.Empty;

    public string? Value { get; init; }
}

/// <summary>A + New catalog row chosen on Case summary. It stays on screen until Done.</summary>
public sealed class ApplicationWorkspaceStagedHeaderSelection
{
    public int Token { get; init; }

    public string Key { get; init; } = string.Empty;

    public string Value { get; init; } = string.Empty;

    public string DisplayName { get; init; } = string.Empty;
}

public sealed class ApplicationWorkspaceOrganizationLetterheadUpdate
{
    public string Kind { get; init; } = string.Empty;

    public Guid? SelectedId { get; init; }

    public bool MakeDefault { get; init; }
}

public sealed class ApplicationWorkspaceCaseLinkedTile
{
    public string TabKey { get; init; } = string.Empty;

    public string Label { get; init; } = string.Empty;

    public int Count { get; init; }

    public int ExpectedCount { get; init; }

    public string Tone { get; init; } = "blue";

    public string Glyph { get; init; } = "•";
}

public sealed class ApplicationWorkspaceCaseIssuedTile
{
    public string Key { get; init; } = string.Empty;

    public string Label { get; init; } = string.Empty;

    public int Count { get; init; }

    /// <summary>People covered (InvitationItem / WorkPermitItem / RejectionItem / Visa). Overview uses this; <see cref="Count"/> stays header rows.</summary>
    public int CoverageCount { get; init; }

    public int ExpectedCount { get; init; }

    public bool IsOptional { get; init; }

    public string Tone { get; init; } = "blue";

    public string Glyph { get; init; } = "•";

    public string AddCaption { get; init; } = string.Empty;

    public string NewCaption { get; init; } = string.Empty;

    public string PanelTitle { get; init; } = string.Empty;

    public string EmptyHint { get; init; } = string.Empty;

    public IReadOnlyList<ApplicationWorkspaceCaseIssuedRow> Rows { get; init; }
        = Array.Empty<ApplicationWorkspaceCaseIssuedRow>();

    /// <summary>Localized message keys for table headers when rows have <see cref="ApplicationWorkspaceCaseIssuedRow.Cells"/>.</summary>
    public IReadOnlyList<string> ColumnKeys { get; init; } = Array.Empty<string>();
}

public sealed class ApplicationWorkspaceCaseIssuedRow
{
    public Guid Id { get; init; }

    public string Title { get; init; } = string.Empty;

    public string Subtitle { get; init; } = string.Empty;

    public IReadOnlyList<string> Cells { get; init; } = Array.Empty<string>();

    /// <summary>True when this header has at least one uploaded scan/PDF copy.</summary>
    public bool HasCopy { get; init; }

    /// <summary>People already on this work permit. Empty for other issued headers.</summary>
    public IReadOnlyList<ApplicationWorkspaceWorkPermitPersonLine> WorkPermitPeople { get; init; }
        = Array.Empty<ApplicationWorkspaceWorkPermitPersonLine>();
}

public sealed class ApplicationWorkspaceWorkPermitPersonLine
{
    public string PersonName { get; init; } = string.Empty;

    public string ItemNumber { get; init; } = string.Empty;

    public string AsNumber { get; init; } = string.Empty;

    public string PassportNumber { get; init; } = string.Empty;

    public string Start { get; init; } = string.Empty;

    public string End { get; init; } = string.Empty;

    public string Locations { get; init; } = string.Empty;
}

public sealed class ApplicationWorkspaceIssuedHeaderOpenRequest
{
    public string Key { get; init; } = string.Empty;

    public Guid Id { get; init; }
}

public sealed class ApplicationWorkspaceCaseProgressStep
{
    public string Key { get; init; } = string.Empty;

    public string Label { get; init; } = string.Empty;

    public string Date { get; init; } = string.Empty;

    public string State { get; init; } = "pending";

    public string CurrentStateLabel { get; init; } = string.Empty;

    public string SlaTargetDate { get; init; } = string.Empty;

    public int? SlaDaysRemaining { get; init; }

    public Guid? ProgressId { get; init; }

    public string OfficerNotes { get; init; } = string.Empty;

    /// <summary>Ministry decision number stored on the Approved or Unapproved row for this leg.</summary>
    public string ResultNumber { get; init; } = string.Empty;

    /// <summary>CO (AS) process number once migration processing has started.</summary>
    public string ProcessNumber { get; init; } = string.Empty;

    /// <summary>Date, document copy, and document number for the migration hand-in step.</summary>
    public bool ShowMigrationSubmission { get; init; }

    /// <summary>Via ministry requires document number; Direct only Date + optional file.</summary>
    public bool RequireSubmissionDocumentNumber { get; init; }

    /// <summary>
    /// Direct final step (Issuance/Change): Process / AS number required on Advance to Issued.
    /// </summary>
    public bool RequireProcessNumberOnAdvance { get; init; }

    /// <summary>Direct final step: Cancelled offered as a separate control (no Result dropdown).</summary>
    public bool ShowCancelProgress { get; init; }

    public string CancelStateCode { get; init; } = string.Empty;

    public string SubmissionDocumentNumber { get; init; } = string.Empty;

    public string SubmissionDocumentFileName { get; init; } = string.Empty;

    public string MinistryLetterFileName { get; init; } = string.Empty;

    /// <summary>Every stored file on this step, primary first.</summary>
    public IReadOnlyList<ApplicationProfileInstanceProgressStoredFile> Files { get; init; }
        = Array.Empty<ApplicationProfileInstanceProgressStoredFile>();

    /// <summary>Progress row whose <see cref="DateValue"/> can be corrected without reverting later steps.</summary>
    public Guid? DateProgressId { get; init; }

    public DateTime? DateValue { get; init; }

    /// <summary>Saved override: this step's date may sit outside its neighbors. Order stays put.</summary>
    public bool ExceptionalDate { get; init; }

    public bool CanCorrectDate { get; set; }

    public DateTime? EarliestDate { get; set; }

    public DateTime? LatestDate { get; set; }

    /// <summary>Localized-ready English label of the timeline step that sets <see cref="EarliestDate"/>.</summary>
    public string PrecedingStepLabel { get; set; } = string.Empty;

    /// <summary>Localized-ready English label of the timeline step that sets <see cref="LatestDate"/>.</summary>
    public string FollowingStepLabel { get; set; } = string.Empty;

    /// <summary>Add, replace, and remove files on this finished step.</summary>
    public bool CanEditFiles { get; set; }

    public bool CanEditSubmissionNumber { get; set; }

    /// <summary>Edit ministry approval result number (Netije belgisi) on this finished step.</summary>
    public bool CanEditResultNumber { get; set; }

    /// <summary>Edit CO / process number on the migration AS step.</summary>
    public bool CanEditProcessNumber { get; set; }

    public int FileSlot { get; init; }

    public bool ShowMinistryLetterUpload { get; init; }

    /// <summary>
    /// Ministry Approved/Unapproved row exists and has no letter file. Cue only.
    /// </summary>
    public bool MissingMinistryLetter { get; init; }

    public Guid? DecisionProgressId { get; init; }

    /// <summary>
    /// Visual tone for the stepper: pending, current, ok, issued, rejected, cancelled.
    /// Terminal outcomes (issued / rejected / cancelled) win over slot current/done.
    /// </summary>
    public string OutcomeKind { get; init; } = "pending";

    public bool CanAdvance { get; init; }

    /// <summary>Undo the latest history row (this slot currently holds that row).</summary>
    public bool CanRevert { get; init; }

    /// <summary>Drop every history row after this slot, or all rows when this is office.</summary>
    public bool CanRevertToHere { get; init; }

    public string AdvanceBlockedReason { get; init; } = string.Empty;

    public IReadOnlyList<ApplicationWorkspaceCaseProgressAdvanceOption> AdvanceOptions { get; init; }
        = Array.Empty<ApplicationWorkspaceCaseProgressAdvanceOption>();

    /// <summary>Approved / Disapproved / Issued / … for this node only — not the following ministry.</summary>
    public IReadOnlyList<ApplicationWorkspaceCaseProgressAdvanceOption> ResultOptions { get; init; }
        = Array.Empty<ApplicationWorkspaceCaseProgressAdvanceOption>();
}

public sealed class ApplicationWorkspaceCaseProgressAdvanceOption
{
    public string StateCode { get; init; } = string.Empty;

    public string Label { get; init; } = string.Empty;
}

public sealed class ApplicationWorkspaceCasePerson
{
    public int Index { get; init; }

    public Guid PersonId { get; init; }

    public Guid ApplicationProfileInstancePersonId { get; init; }

    public string Name { get; init; } = string.Empty;

    public string RoleLabel { get; init; } = string.Empty;

    public string PassportNumber { get; init; } = string.Empty;

    public string VisaNumber { get; init; } = string.Empty;

    public string WorkPermitNumber { get; init; } = string.Empty;

    /// <summary>May be rewritten when Seretmezlik exclusion strips Inv/Visa/WP tiles.</summary>
    public IReadOnlyList<ApplicationWorkspaceCasePersonRecord> Records { get; set; }
        = Array.Empty<ApplicationWorkspaceCasePersonRecord>();

    /// <summary>Seretmezlik letter that excluded this person (null = still active on the case).</summary>
    public string? ExcludedLetterNumber { get; set; }

    public DateTime? ExcludedLetterDate { get; set; }

    /// <summary>Additional Seretmezlik letters when the person is on more than one case for this target.</summary>
    public IReadOnlyList<(string LetterNumber, DateTime LetterDate)>? ExcludedMoreLetters { get; set; }

    public int ExcludedLetterCount =>
        ExcludedLetterDate.HasValue
            ? 1 + (ExcludedMoreLetters?.Count ?? 0)
            : 0;

    public bool IsExcluded => ExcludedLetterDate.HasValue;
}

public sealed class ApplicationWorkspaceCasePersonRecord
{
    public string Key { get; init; } = string.Empty;

    public string Label { get; init; } = string.Empty;

    public int Count { get; init; }

    public int ExpectedCount { get; init; }

    public string State { get; init; } = "empty";

    public string Glyph { get; init; } = "•";

    public string Tone { get; init; } = "blue";

    /// <summary>Read-only sponsor Wezipesi on dependents; not a Position Relink tile.</summary>
    public bool IsCaptionOnly { get; init; }

    public string Caption { get; init; } = string.Empty;
}

public sealed class ApplicationWorkspaceCaseActivity
{
    public string Title { get; init; } = string.Empty;

    public string Subtitle { get; init; } = string.Empty;
}

public sealed class ApplicationWorkspaceCasePeopleSummary
{
    public int Total { get; init; }

    public int Primary { get; init; }

    public int Dependents { get; init; }

    public int Sponsors { get; init; }
}

public sealed class ApplicationWorkspaceCaseSlaDashboard
{
    /// <summary>Issued / rejected / cancelled — hide remaining clocks.</summary>
    public bool IsTerminal { get; init; }

    public string ProcessOutcome { get; init; } = string.Empty;

    public string CaseStatus { get; init; } = string.Empty;

    public int? CaseDaysRemaining { get; init; }

    public int TotalSlaDays { get; init; }

    public int ElapsedDays { get; init; }

    public int? CurrentStepDaysRemaining { get; init; }

    public string CurrentStepDueDate { get; init; } = string.Empty;

    public string CurrentStepLabel { get; init; } = string.Empty;

    public string StartedOn { get; init; } = string.Empty;

    public string MinistryDueDate { get; init; } = string.Empty;

    public string ExpectedCompletionDate { get; init; } = string.Empty;

    public string MigrationSlaLabel { get; init; } = string.Empty;

    public string ProfileSlaSource { get; init; } = string.Empty;

    public string AlertMessage { get; init; } = string.Empty;

    public IReadOnlyList<ApplicationWorkspaceCaseSlaDeadline> Deadlines { get; init; }
        = Array.Empty<ApplicationWorkspaceCaseSlaDeadline>();
}

public sealed class ApplicationWorkspaceCaseSlaDeadline
{
    public string Step { get; init; } = string.Empty;

    public string DueDate { get; init; } = string.Empty;

    public string DaysLeft { get; init; } = string.Empty;

    public int? DaysLeftNumber { get; init; }

    public string Status { get; init; } = "pending";

    public bool IsCurrent { get; init; }
}
