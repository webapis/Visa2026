#nullable enable
using System;
using DevExpress.ExpressApp.Blazor.Components.Models;
using Microsoft.AspNetCore.Components;
using System.Collections.Generic;
using Visa2026.Module.Services;
using Visa2026.Module.Services.ApplicationPersonLink;
using Visa2026.Module.Services.ApplicationWorkspace;

namespace Visa2026.Blazor.Server.Editors;

public sealed class ApplicationWorkspaceModel : ComponentModelBase
{
    public override Type ComponentType => typeof(ApplicationWorkspaceComponent);

    public ApplicationWorkspaceSnapshot? Snapshot
    {
        get => GetPropertyValue<ApplicationWorkspaceSnapshot?>();
        set => SetPropertyValue(value);
    }

    public bool IsLoading
    {
        get => GetPropertyValue<bool>();
        set => SetPropertyValue(value);
    }

    public string LoadingMessage
    {
        get => GetPropertyValue<string>() ?? string.Empty;
        set => SetPropertyValue(value);
    }

    public int LoadingProgressPercent
    {
        get => GetPropertyValue<int>();
        set => SetPropertyValue(value);
    }

    public int IssuedDetailRevision
    {
        get => GetPropertyValue<int>();
        set => SetPropertyValue(value);
    }

    public EventCallback InitialLoadRequested
    {
        get => GetPropertyValue<EventCallback>();
        set => SetPropertyValue(value);
    }

    public bool CanLinkPerson
    {
        get => GetPropertyValue<bool>();
        set => SetPropertyValue(value);
    }

    /// <summary>
    /// Session-only unlock for a terminal (processed) case: officer clicked Baglanyşyklar gulply.
    /// Cleared when leaving or switching the case.
    /// </summary>
    public bool LinksLockBypassed
    {
        get => GetPropertyValue<bool>();
        set => SetPropertyValue(value);
    }

    public EventCallback<bool> LinksLockBypassedChanged
    {
        get => GetPropertyValue<EventCallback<bool>>();
        set => SetPropertyValue(value);
    }

    public bool CanUnlinkPerson
    {
        get => GetPropertyValue<bool>();
        set => SetPropertyValue(value);
    }

    public bool CanOpenPersonDetail
    {
        get => GetPropertyValue<bool>();
        set => SetPropertyValue(value);
    }

    public bool CanOpenDocumentCopies
    {
        get => GetPropertyValue<bool>();
        set => SetPropertyValue(value);
    }

    public int SelectedPersonRowIndex
    {
        get => GetPropertyValue<int>();
        set => SetPropertyValue(value);
    }

    public EventCallback LinkPersonRequested
    {
        get => GetPropertyValue<EventCallback>();
        set => SetPropertyValue(value);
    }

    public EventCallback<Guid> UnlinkPersonRequested
    {
        get => GetPropertyValue<EventCallback<Guid>>();
        set => SetPropertyValue(value);
    }

    public EventCallback OpenPersonDetailRequested
    {
        get => GetPropertyValue<EventCallback>();
        set => SetPropertyValue(value);
    }

    public EventCallback OpenDocumentCopiesRequested
    {
        get => GetPropertyValue<EventCallback>();
        set => SetPropertyValue(value);
    }

    public EventCallback<int> SelectPersonRowRequested
    {
        get => GetPropertyValue<EventCallback<int>>();
        set => SetPropertyValue(value);
    }

    public EventCallback<Guid> NewApplicationFromProfileRequested
    {
        get => GetPropertyValue<EventCallback<Guid>>();
        set => SetPropertyValue(value);
    }

    public EventCallback<Guid> OpenProfileConfigRequested
    {
        get => GetPropertyValue<EventCallback<Guid>>();
        set => SetPropertyValue(value);
    }

    public string CaseTab
    {
        get => GetPropertyValue<string>() ?? "overview";
        set => SetPropertyValue(value);
    }

    public string CaseWorkspaceLayout
    {
        get => GetPropertyValue<string>() ?? Visa2026.Module.Services.OfficerShell.CaseWorkspaceLayoutPreference.Section;
        set => SetPropertyValue(value);
    }

    public string? PeopleLinkedRecordFocusKey
    {
        get => GetPropertyValue<string?>();
        set => SetPropertyValue(value);
    }

    public EventCallback<string> CaseTabChanged
    {
        get => GetPropertyValue<EventCallback<string>>();
        set => SetPropertyValue(value);
    }

    public EventCallback<string> CaseWorkspaceLayoutChanged
    {
        get => GetPropertyValue<EventCallback<string>>();
        set => SetPropertyValue(value);
    }

    public EventCallback<string> LinkedRecordTileClicked
    {
        get => GetPropertyValue<EventCallback<string>>();
        set => SetPropertyValue(value);
    }

    public EventCallback<string> IssuedHeaderNewRequested
    {
        get => GetPropertyValue<EventCallback<string>>();
        set => SetPropertyValue(value);
    }

    public EventCallback<ApplicationWorkspaceIssuedHeaderOpenRequest> IssuedHeaderOpenRequested
    {
        get => GetPropertyValue<EventCallback<ApplicationWorkspaceIssuedHeaderOpenRequest>>();
        set => SetPropertyValue(value);
    }

    public EventCallback BackToListRequested
    {
        get => GetPropertyValue<EventCallback>();
        set => SetPropertyValue(value);
    }

    public EventCallback DeleteCaseRequested
    {
        get => GetPropertyValue<EventCallback>();
        set => SetPropertyValue(value);
    }

    public EventCallback<bool> SpecialFollowUpChanged
    {
        get => GetPropertyValue<EventCallback<bool>>();
        set => SetPropertyValue(value);
    }

    public string? DeleteCaseErrorMessage
    {
        get => GetPropertyValue<string?>();
        set => SetPropertyValue(value);
    }

    public EventCallback OpenResminamalarRequested
    {
        get => GetPropertyValue<EventCallback>();
        set => SetPropertyValue(value);
    }

    public EventCallback<int> OpenPersonDetailByIndexRequested
    {
        get => GetPropertyValue<EventCallback<int>>();
        set => SetPropertyValue(value);
    }

    public EventCallback<Guid> RelinkPersonRequested
    {
        get => GetPropertyValue<EventCallback<Guid>>();
        set => SetPropertyValue(value);
    }

    public string? ProgressStatusMessage
    {
        get => GetPropertyValue<string?>();
        set => SetPropertyValue(value);
    }

    public bool ProgressStatusIsError
    {
        get => GetPropertyValue<bool>();
        set => SetPropertyValue(value);
    }

    public int ProgressCorrectionRevision
    {
        get => GetPropertyValue<int>();
        set => SetPropertyValue(value);
    }

    public bool ShowProgressRevertToHere
    {
        get => GetPropertyValue<bool>();
        set => SetPropertyValue(value);
    }

    public EventCallback<string> SaveProgressNotesRequested
    {
        get => GetPropertyValue<EventCallback<string>>();
        set => SetPropertyValue(value);
    }

    public EventCallback<OfficerShellCaseProgressFileUpload> UploadMinistryLetterRequested
    {
        get => GetPropertyValue<EventCallback<OfficerShellCaseProgressFileUpload>>();
        set => SetPropertyValue(value);
    }

    public EventCallback<OfficerShellCaseProgressAdvanceRequest> AdvanceProgressRequested
    {
        get => GetPropertyValue<EventCallback<OfficerShellCaseProgressAdvanceRequest>>();
        set => SetPropertyValue(value);
    }

    public EventCallback<OfficerShellCaseMigrationSubmissionRequest> SaveMigrationSubmissionRequested
    {
        get => GetPropertyValue<EventCallback<OfficerShellCaseMigrationSubmissionRequest>>();
        set => SetPropertyValue(value);
    }

    public EventCallback<OfficerShellCaseProgressStepCorrection> SaveStepRequested
    {
        get => GetPropertyValue<EventCallback<OfficerShellCaseProgressStepCorrection>>();
        set => SetPropertyValue(value);
    }

    public Func<ProgressStepDraftPrepare, Task<bool>>? TrySaveStep
    {
        get => GetPropertyValue<Func<ProgressStepDraftPrepare, Task<bool>>>();
        set => SetPropertyValue(value);
    }

    public EventCallback<OfficerShellCaseProgressFileChange> ChangeFileRequested
    {
        get => GetPropertyValue<EventCallback<OfficerShellCaseProgressFileChange>>();
        set => SetPropertyValue(value);
    }

    public EventCallback<OfficerShellCaseProgressRevertRequest> RevertProgressRequested
    {
        get => GetPropertyValue<EventCallback<OfficerShellCaseProgressRevertRequest>>();
        set => SetPropertyValue(value);
    }

    public bool ShowPersonLinkPicker
    {
        get => GetPropertyValue<bool>();
        set => SetPropertyValue(value);
    }

    public IReadOnlyList<ApplicationProfileInstancePersonLinkCandidateRow> PersonLinkCandidates
    {
        get => GetPropertyValue<IReadOnlyList<ApplicationProfileInstancePersonLinkCandidateRow>>()
            ?? Array.Empty<ApplicationProfileInstancePersonLinkCandidateRow>();
        set => SetPropertyValue(value);
    }

    public bool PersonLinkIsSearching
    {
        get => GetPropertyValue<bool>();
        set => SetPropertyValue(value);
    }

    public bool PersonLinkIsLinking
    {
        get => GetPropertyValue<bool>();
        set => SetPropertyValue(value);
    }

    public string? PersonLinkStatusMessage
    {
        get => GetPropertyValue<string?>();
        set => SetPropertyValue(value);
    }

    public bool PersonLinkStatusIsError
    {
        get => GetPropertyValue<bool>();
        set => SetPropertyValue(value);
    }

    public EventCallback<string> PersonLinkSearchRequested
    {
        get => GetPropertyValue<EventCallback<string>>();
        set => SetPropertyValue(value);
    }

    public EventCallback<Guid> LinkPersonFromPickerRequested
    {
        get => GetPropertyValue<EventCallback<Guid>>();
        set => SetPropertyValue(value);
    }

    public EventCallback ClosePersonLinkPickerRequested
    {
        get => GetPropertyValue<EventCallback>();
        set => SetPropertyValue(value);
    }

    public bool ShowPersonLinkReview
    {
        get => GetPropertyValue<bool>();
        set => SetPropertyValue(value);
    }

    /// <summary>Person just joined onto this case. The people table pins this row first.</summary>
    public Guid LastLinkedPersonId
    {
        get => GetPropertyValue<Guid>();
        set => SetPropertyValue(value);
    }

    public bool PersonLinkReviewExisting
    {
        get => GetPropertyValue<bool>();
        set => SetPropertyValue(value);
    }

    public EventCallback<Guid> OpenExistingPersonLinkReviewRequested
    {
        get => GetPropertyValue<EventCallback<Guid>>();
        set => SetPropertyValue(value);
    }

    public Guid PersonLinkReviewPersonId
    {
        get => GetPropertyValue<Guid>();
        set => SetPropertyValue(value);
    }

    public string? PersonLinkReviewPersonName
    {
        get => GetPropertyValue<string?>();
        set => SetPropertyValue(value);
    }

    public string? PersonLinkReviewPhotoDataUri
    {
        get => GetPropertyValue<string?>();
        set => SetPropertyValue(value);
    }

    public IReadOnlyList<PersonLinkReviewLine> PersonLinkReviewLines
    {
        get => GetPropertyValue<IReadOnlyList<PersonLinkReviewLine>>() ?? Array.Empty<PersonLinkReviewLine>();
        set => SetPropertyValue(value);
    }

    public bool PersonLinkReviewDeclineCaseSummaryAddress
    {
        get => GetPropertyValue<bool>();
        set => SetPropertyValue(value);
    }

    public Guid PersonLinkReviewEditedAddressId
    {
        get => GetPropertyValue<Guid>();
        set => SetPropertyValue(value);
    }

    public EventCallback JoinPersonLinkReviewRequested
    {
        get => GetPropertyValue<EventCallback>();
        set => SetPropertyValue(value);
    }

    public EventCallback CancelPersonLinkReviewRequested
    {
        get => GetPropertyValue<EventCallback>();
        set => SetPropertyValue(value);
    }

    public EventCallback<PersonLinkReviewLine> EditPersonLinkReviewRequested
    {
        get => GetPropertyValue<EventCallback<PersonLinkReviewLine>>();
        set => SetPropertyValue(value);
    }

    public EventCallback<PersonLinkReviewChoiceRequest> SelectPersonLinkReviewRequested
    {
        get => GetPropertyValue<EventCallback<PersonLinkReviewChoiceRequest>>();
        set => SetPropertyValue(value);
    }

    public EventCallback<PersonLinkReviewLine> CreatePersonLinkReviewRequested
    {
        get => GetPropertyValue<EventCallback<PersonLinkReviewLine>>();
        set => SetPropertyValue(value);
    }

    public PersonLinkReviewCreateForm? PersonLinkReviewCreateForm
    {
        get => GetPropertyValue<PersonLinkReviewCreateForm?>();
        set => SetPropertyValue(value);
    }

    public EventCallback<PersonLinkReviewCreateForm> SavePersonLinkReviewCreateRequested
    {
        get => GetPropertyValue<EventCallback<PersonLinkReviewCreateForm>>();
        set => SetPropertyValue(value);
    }

    public EventCallback<string?> ApplyPersonLinkWorkDutyTextRequested
    {
        get => GetPropertyValue<EventCallback<string?>>();
        set => SetPropertyValue(value);
    }

    public string? HeaderFieldStatusMessage
    {
        get => GetPropertyValue<string?>();
        set => SetPropertyValue(value);
    }

    public bool HeaderFieldStatusIsError
    {
        get => GetPropertyValue<bool>();
        set => SetPropertyValue(value);
    }

    public EventCallback<ApplicationWorkspaceCaseHeaderFieldUpdate> HeaderFieldChanged
    {
        get => GetPropertyValue<EventCallback<ApplicationWorkspaceCaseHeaderFieldUpdate>>();
        set => SetPropertyValue(value);
    }

    public EventCallback<IReadOnlyList<ApplicationWorkspaceCaseHeaderFieldUpdate>> HeaderFieldsSaved
    {
        get => GetPropertyValue<EventCallback<IReadOnlyList<ApplicationWorkspaceCaseHeaderFieldUpdate>>>();
        set => SetPropertyValue(value);
    }

    public EventCallback<bool> UnsavedChanged
    {
        get => GetPropertyValue<EventCallback<bool>>();
        set => SetPropertyValue(value);
    }

    public ApplicationWorkspaceStagedHeaderSelection? StagedHeaderSelection
    {
        get => GetPropertyValue<ApplicationWorkspaceStagedHeaderSelection?>();
        set => SetPropertyValue(value);
    }

    public EventCallback AlternativeAddressCreateRequested
    {
        get => GetPropertyValue<EventCallback>();
        set => SetPropertyValue(value);
    }

    public EventCallback<string> InvitationSiteCreateRequested
    {
        get => GetPropertyValue<EventCallback<string>>();
        set => SetPropertyValue(value);
    }

    public string? OrganizationStatusMessage
    {
        get => GetPropertyValue<string?>();
        set => SetPropertyValue(value);
    }

    public bool OrganizationStatusIsError
    {
        get => GetPropertyValue<bool>();
        set => SetPropertyValue(value);
    }

    public EventCallback<ApplicationWorkspaceOrganizationLetterheadUpdate> OrganizationLetterheadChanged
    {
        get => GetPropertyValue<EventCallback<ApplicationWorkspaceOrganizationLetterheadUpdate>>();
        set => SetPropertyValue(value);
    }

    public EventCallback<(string Kind, Guid Id)> OrganizationCatalogEditorRequested
    {
        get => GetPropertyValue<EventCallback<(string Kind, Guid Id)>>();
        set => SetPropertyValue(value);
    }
}
