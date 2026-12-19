using Visa2026.Module.BusinessObjects;
using Visa2026.Module.Services;
using Visa2026.Module.Services.ApplicationItemLinkedDocuments;
using Visa2026.Module.Services.HeaderLinkedDocuments;
using Visa2026.Module.Services.WordReports;

namespace Visa2026.Module.Services.PreviewSlot;

public enum VisaPreviewSlotMode
{
    Closed = 0,
    File = 1,
    Resminamalar = 2,
    DocumentCopies = 3,
    ProgressLetters = 4,
    PersonDocumentCopies = 5,
    HeaderDocumentCopies = 6,
    PlaceholderManual = 7,
    IssueIssuedHeader = 8,
    IssueIssuedVisa = 9,
    ApprovalLegCatalog = 10,
}

public sealed class ResminamalarSlotRequest
{
    public Guid ApplicationProfileInstanceId { get; init; }

    public WordReportPackageScope Scope { get; init; } = WordReportPackageScope.ApplicationProfileInstance;

    public IReadOnlyList<Guid> ApplicationItemIds { get; init; } = Array.Empty<Guid>();

    /// <summary>When set, catalog area shows this localized message instead of the report list.</summary>
    public string? EmptyCatalogMessage { get; init; }

    /// <summary>When set, the slot catalog auto-opens preview for this report entry key.</summary>
    public string? FocusEntryKey { get; init; }

    /// <summary>Display name for <see cref="FocusEntryKey"/> when <see cref="OpenPreviewOnly"/> is true.</summary>
    public string? FocusDisplayName { get; init; }

    /// <summary>
    /// When true, the slot shows only the report preview viewer (no catalog).
    /// Used when the catalog already lives in the officer case workspace tab.
    /// </summary>
    public bool OpenPreviewOnly { get; init; }

    /// <summary>Excel list preview floats above the case and does not resize it.</summary>
    public bool ExcelListPreview { get; init; }

    /// <summary>Initial PDF zoom. Letters use 100. Lists use 167.</summary>
    public int PreviewZoomPercent { get; init; } = 100;
}

public sealed class PlaceholderManualSlotRequest
{
    public UserReportBoType? FilterRootBoType { get; init; }
}

public sealed class VisaPreviewSlotTab
{
    public string Key { get; init; } = string.Empty;

    public string Title { get; init; } = string.Empty;

    public bool IsActive { get; init; }
}

/// <summary>One stacked occupant kept alive while inactive so compose drafts survive tab switches.</summary>
public sealed class VisaPreviewSlotOccupantSnapshot
{
    public string Key { get; init; } = string.Empty;

    public string Title { get; init; } = string.Empty;

    public bool IsActive { get; init; }

    public VisaPreviewSlotMode Mode { get; init; }

    public string? OwnerViewId { get; init; }

    public string? FileSourceType { get; init; }

    public Guid FileObjectId { get; init; }

    public ResminamalarSlotRequest? Resminamalar { get; init; }

    public DocumentCopiesSlotRequest? DocumentCopies { get; init; }

    public ProgressLettersSlotRequest? ProgressLetters { get; init; }

    public PersonDocumentCopiesSlotRequest? PersonDocumentCopies { get; init; }

    public HeaderDocumentCopiesSlotRequest? HeaderDocumentCopies { get; init; }

    public PlaceholderManualSlotRequest? PlaceholderManual { get; init; }

    public IssueIssuedHeaderSlotRequest? IssueIssuedHeader { get; init; }

    public IssueIssuedVisaSlotRequest? IssueIssuedVisa { get; init; }

    public ApprovalLegCatalogSlotRequest? ApprovalLegCatalog { get; init; }
}

public sealed class VisaPreviewSlotState
{
    public VisaPreviewSlotMode Mode { get; init; } = VisaPreviewSlotMode.Closed;

    /// <summary>Open occupants when more than one preview is stacked; empty when closed or single without strip.</summary>
    public IReadOnlyList<VisaPreviewSlotTab> Tabs { get; init; } = Array.Empty<VisaPreviewSlotTab>();

    /// <summary>All stacked occupants (active + hidden). Empty when closed.</summary>
    public IReadOnlyList<VisaPreviewSlotOccupantSnapshot> Occupants { get; init; } = Array.Empty<VisaPreviewSlotOccupantSnapshot>();

    /// <summary>Stable key for the current slot occupant (Resminamalar scope, file source, etc.).</summary>
    public string? OccupantKey { get; init; }

    /// <summary>XAF <see cref="View.Id"/> that opened the current occupant; used for owner-aware auto-close.</summary>
    public string? OwnerViewId { get; init; }

    public string? FileSourceType { get; init; }

    public Guid FileObjectId { get; init; }

    public ResminamalarSlotRequest? Resminamalar { get; init; }

    public DocumentCopiesSlotRequest? DocumentCopies { get; init; }

    public ProgressLettersSlotRequest? ProgressLetters { get; init; }

    public PersonDocumentCopiesSlotRequest? PersonDocumentCopies { get; init; }

    public HeaderDocumentCopiesSlotRequest? HeaderDocumentCopies { get; init; }

    public PlaceholderManualSlotRequest? PlaceholderManual { get; init; }

    public IssueIssuedHeaderSlotRequest? IssueIssuedHeader { get; init; }

    public IssueIssuedVisaSlotRequest? IssueIssuedVisa { get; init; }

    public ApprovalLegCatalogSlotRequest? ApprovalLegCatalog { get; init; }

    public int Version { get; init; }
}

public sealed class ApprovalLegCatalogSlotRequest
{
    /// <summary>Open the slot on the blank + New form.</summary>
    public bool StartNew { get; init; }

    /// <summary>Open the slot editor for this shared chain.</summary>
    public Guid? FocusProfileId { get; init; }
}

public sealed class DocumentCopiesSlotRequest
{
    /// <summary>Person ids on this application (with <see cref="ApplicationProfileInstanceId"/>).</summary>
    public IReadOnlyList<Guid> ApplicationProfileInstancePersonIds { get; init; } = Array.Empty<Guid>();

    /// <summary>Parent application for the roster lines (application form PDF).</summary>
    public Guid ApplicationProfileInstanceId { get; init; }

    /// <summary>When set, the slot auto-opens preview for this document slot key.</summary>
    public string? FocusSlotKey { get; init; }

    /// <summary>Display name for <see cref="FocusSlotKey"/> when <see cref="OpenPreviewOnly"/> is true.</summary>
    public string? FocusDisplayName { get; init; }

    /// <summary>
    /// When true, the slot shows only the document preview viewer (no catalog).
    /// Used when the catalog already lives in the officer case workspace tab.
    /// </summary>
    public bool OpenPreviewOnly { get; init; }

    /// <summary>Which application form to fill when <see cref="FocusSlotKey"/> is the application form.</summary>
    public ApplicationFormVariant ApplicationFormVariant { get; init; }

    /// <summary>Document copies package options for this preview, including photos per person.</summary>
    public ApplicationItemDocumentPackageOptions PackageOptions { get; init; } =
        ApplicationItemDocumentPackageOptions.CreateDefaults();
}

public sealed class ProgressLettersSlotRequest
{
    public Guid ApplicationProfileInstanceId { get; init; }

    /// <summary>When set, the catalog opens and previews this progress row if it has a ministry letter file.</summary>
    public Guid? FocusProgressId { get; init; }

    /// <summary>Display name for <see cref="FocusProgressId"/> when <see cref="OpenPreviewOnly"/> is true.</summary>
    public string? FocusDisplayName { get; init; }

    /// <summary>One stored file on <see cref="FocusProgressId"/>. Empty previews the step's first file.</summary>
    public Guid? FocusFileId { get; init; }

    /// <summary>Merge every stored file on <see cref="FocusProgressId"/> into one preview.</summary>
    public bool PreviewAllFiles { get; init; }

    /// <summary>
    /// Merge ministry approval letters from every progress step of
    /// <see cref="ApplicationProfileInstanceId"/>, in process order.
    /// </summary>
    public bool PreviewAllMinistryLetters { get; init; }

    /// <summary>Files chosen on screen and not saved yet. When set, the preview does not read the database.</summary>
    public IReadOnlyList<ProgressLetterInlineFile> InlineFiles { get; init; }
        = Array.Empty<ProgressLetterInlineFile>();

    /// <summary>
    /// When true, the slot shows only the letter preview viewer (no catalog).
    /// Used when the officer clicks a filename already shown in the case workspace Progress tab.
    /// </summary>
    public bool OpenPreviewOnly { get; init; }
}

public sealed class ProgressLetterInlineFile
{
    public string FileName { get; init; } = string.Empty;

    public byte[] Content { get; init; } = Array.Empty<byte>();
}

public sealed class PersonDocumentCopiesSlotRequest
{
    public IReadOnlyList<Guid> PersonIds { get; init; } = Array.Empty<Guid>();

    /// <summary>When set, the slot auto-opens preview for this person-copies record key.</summary>
    public string? FocusRecordKey { get; init; }

    /// <summary>
    /// When set with <see cref="OpenPreviewOnly"/>, merge every file-bearing record in this
    /// catalog section for all <see cref="PersonIds"/> (e.g. Passports for checked people).
    /// </summary>
    public string? FocusSectionId { get; init; }

    /// <summary>Display name for <see cref="FocusRecordKey"/> / <see cref="FocusSectionId"/> when <see cref="OpenPreviewOnly"/> is true.</summary>
    public string? FocusDisplayName { get; init; }

    /// <summary>
    /// Files to preview instead of the saved catalog. Used by the person intake wizard, where a copy
    /// may be chosen on screen and not saved yet. When this has items and <see cref="OpenPreviewOnly"/>
    /// is true, the slot shows these bytes and does not read the database.
    /// </summary>
    public IReadOnlyList<ProgressLetterInlineFile> InlineFiles { get; init; }
        = Array.Empty<ProgressLetterInlineFile>();

    /// <summary>
    /// When true, the slot shows only the document preview viewer (no catalog).
    /// Used when the officer clicks Preview on a dossier row.
    /// </summary>
    public bool OpenPreviewOnly { get; init; }

    /// <summary>
    /// When true, the slot shows the multi-file upload UI for an existing linked BO
    /// (<see cref="UploadLinkKind"/> + <see cref="UploadSourceObjectId"/>) instead of catalog/preview.
    /// </summary>
    public bool OpenUpload { get; init; }

    /// <summary>Person whose linked BO receives the uploaded files.</summary>
    public Guid UploadPersonId { get; init; }

    /// <summary>Link kind for the existing document owner (Passport, Education, …).</summary>
    public ApplicationProfileInstancePersonLinkKind? UploadLinkKind { get; init; }

    /// <summary>Existing owner BO id (Passport.ID, Education.ID, …). Required when <see cref="OpenUpload"/>.</summary>
    public Guid UploadSourceObjectId { get; init; }

    /// <summary>
    /// When true, preview may switch into the same-slot file editor (People Nusga / No file).
    /// Submenu section preview leaves this false — missing copies become printable placeholder pages.
    /// </summary>
    public bool AllowEditFiles { get; init; }
}

public sealed class HeaderDocumentCopiesSlotRequest
{
    public HeaderDocumentCopiesFamily Family { get; init; }

    public Guid ParentId { get; init; }

    public Guid? ContextItemId { get; init; }

    /// <summary>When set, the slot auto-opens preview for this header document record key.</summary>
    public string? FocusRecordKey { get; init; }

    /// <summary>Display name for <see cref="FocusRecordKey"/> when <see cref="OpenPreviewOnly"/> is true.</summary>
    public string? FocusDisplayName { get; init; }

    /// <summary>
    /// When true, the slot shows only the document preview viewer (no catalog).
    /// Used when the officer clicks Preview on an issued-header row in the case workspace.
    /// </summary>
    public bool OpenPreviewOnly { get; init; }

    /// <summary>
    /// When true, every scan on this header is one PDF in the preview. The catalog stays closed.
    /// </summary>
    public bool PreviewAllCopies { get; init; }

    /// <summary>
    /// Invitation later life shown as a banner on the preview. Empty for other document families.
    /// </summary>
    public string? InvitationLifeKey { get; init; }

    /// <summary>When set, the banner is this person's state on the invitation.</summary>
    public Guid? PersonId { get; init; }

    /// <summary>
    /// Used invitation: after the letter, append the issued visa scan beside its passport scan.
    /// </summary>
    public bool AppendIssuedVisaBesidePassport { get; init; }
}

/// <summary>
/// Global right-side preview slot orchestrator (file preview + inline Resminamalar).
/// Implemented in the Blazor host; callable from XAF Module controllers via DI.
/// </summary>
public interface IVisaPreviewSlotService
{
    VisaPreviewSlotState State { get; }

    event Action? StateChanged;

    Task OpenResminamalarAsync(ResminamalarSlotRequest request, string? ownerViewId = null);

    Task OpenDocumentCopiesAsync(DocumentCopiesSlotRequest request, string? ownerViewId = null);

    Task OpenProgressLettersAsync(ProgressLettersSlotRequest request, string? ownerViewId = null);

    Task OpenPersonDocumentCopiesAsync(PersonDocumentCopiesSlotRequest request, string? ownerViewId = null, bool stackWithCurrent = false);

    Task OpenHeaderDocumentCopiesAsync(HeaderDocumentCopiesSlotRequest request, string? ownerViewId = null, bool stackWithCurrent = false);

    Task OpenPlaceholderManualAsync(PlaceholderManualSlotRequest? request = null, string? ownerViewId = null);

    Task OpenIssueIssuedHeaderAsync(IssueIssuedHeaderSlotRequest request, string? ownerViewId = null);

    Task OpenIssueIssuedVisaAsync(IssueIssuedVisaSlotRequest request, string? ownerViewId = null);

    Task OpenApprovalLegCatalogAsync(ApprovalLegCatalogSlotRequest? request = null, string? ownerViewId = null);

    Task OpenFileAsync(string sourceType, Guid objectId, string? ownerViewId = null, bool stackWithCurrent = false);

    Task CloseAsync();

    Task ActivateTabAsync(string occupantKey);

    Task CloseTabAsync(string occupantKey);
}

public sealed class ReportPackagePreviewRequest
{
    public required Guid ApplicationProfileInstanceId { get; init; }

    public required string EntryKey { get; init; }

    public required string DisplayName { get; init; }

    public IReadOnlyList<Guid>? ApplicationItemIds { get; init; }

    /// <summary>Excel list preview opens the slot at 70% of the screen.</summary>
    public bool ExcelListPreview { get; init; }

    /// <summary>Initial PDF zoom. Letters use 100. Lists use 167.</summary>
    public int PreviewZoomPercent { get; init; } = 100;
}

public sealed class DocumentCopiesInlinePreviewRequest
{
    public required string SlotKey { get; init; }

    public required string DisplayName { get; init; }

    public ApplicationItemDocumentPackageOptions PackageOptions { get; init; } =
        ApplicationItemDocumentPackageOptions.CreateDefaults();

    /// <summary>
    /// When set, preview/merge uses only these roster person ids.
    /// Workspace person-grouped Preview passes the clicked person.
    /// </summary>
    public IReadOnlyList<Guid>? ApplicationProfileInstancePersonIds { get; init; }

    /// <summary>
    /// When set, preview merges every ready file of this family for the roster ids.
    /// <see cref="SlotKey"/> is <c>Family:{family}</c>.
    /// </summary>
    public string? FamilyKey { get; init; }

    /// <summary>Which application form to fill when <see cref="SlotKey"/> is the application form.</summary>
    public ApplicationFormVariant ApplicationFormVariant { get; init; }
}

public sealed class ProgressLettersInlinePreviewRequest
{
    public Guid ApplicationProfileInstanceId { get; init; }

    public Guid ProgressId { get; init; }

    public Guid? FileId { get; init; }

    public bool PreviewAllFiles { get; init; }

    /// <summary>Merge ministry approval letters from every progress step, in process order.</summary>
    public bool PreviewAllMinistryLetters { get; init; }

    public IReadOnlyList<ProgressLetterInlineFile> InlineFiles { get; init; }
        = Array.Empty<ProgressLetterInlineFile>();

    public required string DisplayName { get; init; }
}

public sealed class PersonDocumentCopiesInlinePreviewRequest
{
    /// <summary>Single-record preview (dossier / catalog row). Empty when <see cref="SectionId"/> is set.</summary>
    public string RecordKey { get; init; } = string.Empty;

    public required string DisplayName { get; init; }

    /// <summary>When set, merge that section for all <see cref="PersonIds"/> into one PDF.</summary>
    public string? SectionId { get; init; }

    public IReadOnlyList<Guid> PersonIds { get; init; } = Array.Empty<Guid>();

    /// <summary>When set, merge these bytes instead of loading <see cref="RecordKey"/> from the database.</summary>
    public IReadOnlyList<ProgressLetterInlineFile> InlineFiles { get; init; }
        = Array.Empty<ProgressLetterInlineFile>();
}

public sealed class HeaderDocumentCopiesInlinePreviewRequest
{
    public HeaderDocumentCopiesFamily Family { get; init; }

    public Guid ParentId { get; init; }

    public required string RecordKey { get; init; }

    public required string DisplayName { get; init; }

    /// <summary>Merge every scan on the header into the preview, in catalog order.</summary>
    public bool PreviewAllCopies { get; init; }

    /// <summary>Invitation later life shown above the copy. Empty for other families.</summary>
    public string? InvitationLifeKey { get; init; }

    /// <summary>When set, the banner is this person's state on the invitation.</summary>
    public Guid? PersonId { get; init; }

    /// <summary>
    /// Used invitation: after the letter, append the issued visa scan beside its passport scan.
    /// </summary>
    public bool AppendIssuedVisaBesidePassport { get; init; }
}
