#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DevExpress.ExpressApp;
using DevExpress.ExpressApp.Blazor.Components.Models;
using DevExpress.ExpressApp.Blazor.Editors;
using DevExpress.ExpressApp.Blazor.Services;
using DevExpress.ExpressApp.Editors;
using DevExpress.ExpressApp.Model;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Visa2026.Module;
using Visa2026.Module.BusinessObjects;
using Visa2026.Module.BusinessObjects.ApplicationWorkspace;
using Visa2026.Module.Editors;
using Visa2026.Module.Localization;
using Visa2026.Module.Services;
using Visa2026.Module.Services.ApplicationPersonLink;
using Visa2026.Module.Services.ApplicationPersonRoster;
using Visa2026.Module.Services.ApplicationWorkspace;
using Visa2026.Module.Services.OfficerShell;
using Visa2026.Module.Services.PersonIntake;
using Visa2026.Module.Services.RuntimeLogging;
using Visa2026.Blazor.Server.Services;
using Visa2026.Module.Services.OrganizationCatalogs;
using Visa2026.Module.Services.PreviewSlot;

namespace Visa2026.Blazor.Server.Editors;

[PropertyEditor(typeof(string), ApplicationWorkspaceEditorAliases.Workspace, false)]
public class ApplicationWorkspacePropertyEditor : BlazorPropertyEditorBase, IComplexViewItem
{
    private XafApplication? _application;
    private IApplicationWorkspaceQueryService? _queryService;
    private IApplicationWorkspacePersonUiActions? _personUiActions;
    private IOfficerShellCaseProgressService? _caseProgressService;
    private IApplicationErrorReporter? _errorReporter;
    private IApplicationProfileInstancePersonLinkQueryService? _personLinkQueryService;
    private bool _advanceInFlight;
    private int _loadGeneration;

    public ApplicationWorkspacePropertyEditor(Type objectType, IModelMemberViewItem model)
        : base(objectType, model) { }

    public override ApplicationWorkspaceModel ComponentModel => (ApplicationWorkspaceModel)base.ComponentModel;

    void IComplexViewItem.Setup(IObjectSpace objectSpace, XafApplication application)
    {
        _application = application;
        _queryService = application.ServiceProvider?.GetService<IApplicationWorkspaceQueryService>();
        _personUiActions = application.ServiceProvider?.GetService<IApplicationWorkspacePersonUiActions>();
        _caseProgressService = application.ServiceProvider?.GetService<IOfficerShellCaseProgressService>();
        _errorReporter = application.ServiceProvider?.GetService<IApplicationErrorReporter>();
        _personLinkQueryService = application.ServiceProvider?.GetService<IApplicationProfileInstancePersonLinkQueryService>();
        if (_personUiActions != null)
            _personUiActions.WorkspaceRefreshAsync += OnWorkspaceChangedAsync;
    }

    protected override IComponentModel CreateComponentModel() => new ApplicationWorkspaceModel
    {
        IsLoading = true,
        LoadingProgressPercent = -1,
        LoadingMessage = VisaUiMessages.Get("ApplicationProfileInstance.Workspace.Opening"),
        InitialLoadRequested = EventCallback.Factory.Create(this, () => LoadAsync()),
        LinkPersonRequested = EventCallback.Factory.Create(this, LinkPersonAsync),
        UnlinkPersonRequested = EventCallback.Factory.Create<Guid>(this, UnlinkPersonAsync),
        OpenPersonDetailRequested = EventCallback.Factory.Create(this, OpenPersonDetailAsync),
        SelectPersonRowRequested = EventCallback.Factory.Create<int>(this, SelectPersonRow),
        OpenDocumentCopiesRequested = EventCallback.Factory.Create(this, OpenDocumentCopiesAsync),
        NewApplicationFromProfileRequested = EventCallback.Factory.Create<Guid>(this, NewApplicationFromProfileAsync),
        OpenProfileConfigRequested = EventCallback.Factory.Create<Guid>(this, OpenProfileConfigAsync),
        CaseTab = "overview",
        CaseTabChanged = EventCallback.Factory.Create<string>(this, OnCaseTabChanged),
        CaseWorkspaceLayout = CaseWorkspaceLayoutPreference.Section,
        CaseWorkspaceLayoutChanged = EventCallback.Factory.Create<string>(this, OnCaseWorkspaceLayoutChanged),
        LinkedRecordTileClicked = EventCallback.Factory.Create<string>(this, OnLinkedRecordTileClicked),
        IssuedHeaderNewRequested = EventCallback.Factory.Create<string>(this, OnIssuedHeaderNewRequested),
        IssuedHeaderOpenRequested = EventCallback.Factory.Create<ApplicationWorkspaceIssuedHeaderOpenRequest>(this, OnIssuedHeaderOpenRequested),
        BackToListRequested = EventCallback.Factory.Create(this, BackToListAsync),
        DeleteCaseRequested = EventCallback.Factory.Create(this, DeleteCaseAsync),
        SpecialFollowUpChanged = EventCallback.Factory.Create<bool>(this, SetSpecialFollowUpAsync),
        LinksLockBypassedChanged = EventCallback.Factory.Create<bool>(this, SetLinksLockBypassedAsync),
        OpenResminamalarRequested = EventCallback.Factory.Create(this, OpenResminamalarAsync),
        OpenPersonDetailByIndexRequested = EventCallback.Factory.Create<int>(this, OpenPersonDetailByIndexAsync),
        RelinkPersonRequested = EventCallback.Factory.Create<Guid>(this, RelinkPersonAsync),
        SaveProgressNotesRequested = EventCallback.Factory.Create<string>(this, SaveProgressNotesAsync),
        UploadMinistryLetterRequested = EventCallback.Factory.Create<OfficerShellCaseProgressFileUpload>(this, UploadMinistryLetterAsync),
        AdvanceProgressRequested = EventCallback.Factory.Create<OfficerShellCaseProgressAdvanceRequest>(this, AdvanceCaseProgressAsync),
        SaveMigrationSubmissionRequested = EventCallback.Factory.Create<OfficerShellCaseMigrationSubmissionRequest>(this, SaveMigrationSubmissionAsync),
        RevertProgressRequested = EventCallback.Factory.Create<OfficerShellCaseProgressRevertRequest>(this, RevertCaseProgressAsync),
        SaveStepRequested = EventCallback.Factory.Create<OfficerShellCaseProgressStepCorrection>(this, SaveStepAsync),
        TrySaveStep = SaveStepDraftAsync,
        ChangeFileRequested = EventCallback.Factory.Create<OfficerShellCaseProgressFileChange>(this, ChangeFileAsync),
        PersonLinkSearchRequested = EventCallback.Factory.Create<string>(this, SearchPersonLinkCandidatesAsync),
        LinkPersonFromPickerRequested = EventCallback.Factory.Create<Guid>(this, LinkPersonFromPickerAsync),
        OpenExistingPersonLinkReviewRequested = EventCallback.Factory.Create<Guid>(this, OpenExistingPersonLinkReviewAsync),
        ClosePersonLinkPickerRequested = EventCallback.Factory.Create(this, ClosePersonLinkPickerAsync),
        JoinPersonLinkReviewRequested = EventCallback.Factory.Create(this, JoinPersonLinkReviewAsync),
        CancelPersonLinkReviewRequested = EventCallback.Factory.Create(this, CancelPersonLinkReviewAsync),
        EditPersonLinkReviewRequested = EventCallback.Factory.Create<PersonLinkReviewLine>(this, EditPersonLinkReviewAsync),
        SelectPersonLinkReviewRequested = EventCallback.Factory.Create<PersonLinkReviewChoiceRequest>(this, SelectPersonLinkReviewAsync),
        CreatePersonLinkReviewRequested = EventCallback.Factory.Create<PersonLinkReviewLine>(this, CreatePersonLinkReviewAsync),
        SavePersonLinkReviewCreateRequested = EventCallback.Factory.Create<PersonLinkReviewCreateForm>(this, SavePersonLinkReviewCreateAsync),
        ApplyPersonLinkWorkDutyTextRequested = EventCallback.Factory.Create<string?>(this, ApplyPersonLinkWorkDutyTextAsync),
        HeaderFieldChanged = EventCallback.Factory.Create<ApplicationWorkspaceCaseHeaderFieldUpdate>(this, SaveHeaderFieldAsync),
        HeaderFieldsSaved = EventCallback.Factory.Create<IReadOnlyList<ApplicationWorkspaceCaseHeaderFieldUpdate>>(this, SaveHeaderFieldsAsync),
        UnsavedChanged = EventCallback.Factory.Create<bool>(this, SyncCloseGuard),
        AlternativeAddressCreateRequested = EventCallback.Factory.Create(this, OpenNewAlternativeAddress),
        InvitationSiteCreateRequested = EventCallback.Factory.Create<string>(this, OpenNewInvitationSite),
        OrganizationLetterheadChanged = EventCallback.Factory.Create<ApplicationWorkspaceOrganizationLetterheadUpdate>(this, SaveOrganizationLetterheadAsync),
        OrganizationCatalogEditorRequested = EventCallback.Factory.Create<(string Kind, Guid Id)>(this, OpenOrganizationCatalogEditor),
        PersonLinkCandidates = Array.Empty<ApplicationProfileInstancePersonLinkCandidateRow>(),
    };

    protected override void OnCurrentObjectChanged()
    {
        base.OnCurrentObjectChanged();
        ApplyApplicationProfileInstanceIdFromContext();

        var applicationId = ResolveApplicationProfileInstanceId();
        if (applicationId == Guid.Empty)
            return;

        var model = ComponentModel;
        if (model == null || model.IsLoading)
            return;

        if (model.Snapshot == null || model.Snapshot.ApplicationProfileInstanceId != applicationId)
        {
            model.ShowProgressRevertToHere = false;
            _ = LoadAsync();
        }
    }

    private Task OnWorkspaceChangedAsync()
    {
        var model = ComponentModel;
        if (model == null)
            return Task.CompletedTask;

        model.SelectedPersonRowIndex = -1;
        UpdateActionState(model);
        return LoadAsync(showLoading: false);
    }

    private Task LoadAsync() => LoadAsync(showLoading: true);

    private async Task LoadAsync(bool showLoading)
    {
        var model = ComponentModel;
        if (model != null && _application != null)
            model.CaseWorkspaceLayout = UserCaseWorkspaceLayoutHelper.LoadForCurrentUser(_application);
        if (model == null)
            return;

        if (showLoading)
        {
            model.IsLoading = true;
            model.LoadingProgressPercent = -1;
            model.LoadingMessage = VisaUiMessages.Get("ApplicationProfileInstance.Workspace.Opening");
            await Task.Delay(16);
        }
        else
        {
            // Paint the disabled Advance button before the snapshot read.
            await Task.Yield();
        }

        var generation = ++_loadGeneration;
        try
        {
            var applicationId = ResolveApplicationProfileInstanceId();
            if (_application == null || applicationId == Guid.Empty)
            {
                model.Snapshot = new ApplicationWorkspaceSnapshot { ApplicationProfileInstanceId = applicationId };
                return;
            }

            using var objectSpace = _application.CreateObjectSpace(typeof(ApplicationProfileInstance));
            var service = _queryService
                ?? _application.ServiceProvider?.GetService<IApplicationWorkspaceQueryService>();

            // First paint skips issued-record row grids. A refresh keeps them, so an open issued tab does not go blank.
            model.Snapshot = service != null
                ? (showLoading
                    ? service.LoadForDialog(objectSpace, applicationId)
                    : service.Load(objectSpace, applicationId))
                : new ApplicationWorkspaceMockQueryService().Load(objectSpace, applicationId);

            ApplyCaseTabCaption(model.Snapshot);

            if (model.SelectedPersonRowIndex >= (model.Snapshot?.Tabs
                    .FirstOrDefault(t => t.Key == "person")?.RowPersonIds.Count ?? 0))
            {
                model.SelectedPersonRowIndex = -1;
            }

            if (!showLoading || service == null || generation != _loadGeneration)
                return;

            model.IsLoading = false;
            model.LoadingMessage = string.Empty;
            UpdateActionState(model);
            await Task.Yield();

            if (generation != _loadGeneration
                || model.Snapshot == null
                || model.Snapshot.ApplicationProfileInstanceId != applicationId)
            {
                return;
            }

            service.FillIssuedDetails(objectSpace, model.Snapshot);
            model.IssuedDetailRevision++;
        }
        finally
        {
            if (showLoading)
            {
                model.IsLoading = false;
                model.LoadingMessage = string.Empty;
            }

            UpdateActionState(model);
        }
    }

    private void UpdateActionState(ApplicationWorkspaceModel model)
    {
        var applicationId = ResolveApplicationProfileInstanceId();
        var rosterLocked = IsRosterEffectivelyLocked(model);
        var canLink = applicationId != Guid.Empty && _application?.MainWindow != null && !rosterLocked;
        model.CanLinkPerson = canLink;
        model.CanUnlinkPerson = canLink;

        var personTab = model.Snapshot?.Tabs.FirstOrDefault(t => t.Key == "person");
        model.CanOpenPersonDetail = personTab != null
            && model.SelectedPersonRowIndex >= 0
            && model.SelectedPersonRowIndex < personTab.RowPersonIds.Count;
        model.CanOpenDocumentCopies = personTab != null
            && model.SelectedPersonRowIndex >= 0
            && model.SelectedPersonRowIndex < personTab.RowApplicationProfileInstancePersonIds.Count;
    }

    private async Task LinkPersonAsync()
    {
        var model = ComponentModel;
        if (model == null || ResolveApplicationProfileInstanceId() == Guid.Empty)
            return;

        model.ShowPersonLinkPicker = true;
        model.PersonLinkStatusMessage = null;
        model.PersonLinkStatusIsError = false;
        await SearchPersonLinkCandidatesAsync(string.Empty);
    }

    private async Task UnlinkPersonAsync(Guid personId)
    {
        var model = ComponentModel;
        var applicationId = ResolveApplicationProfileInstanceId();
        if (model == null || _application == null || applicationId == Guid.Empty || personId == Guid.Empty)
            return;

        if (IsRosterEffectivelyLocked(model))
            return;

        using var rosterBypass = BeginRosterLockBypassIfNeeded(model);
        using var objectSpace = _application.CreateObjectSpace(typeof(ApplicationProfileInstance));
        var application = objectSpace.GetObjectByKey<ApplicationProfileInstance>(applicationId);
        var person = objectSpace.GetObjectByKey<Person>(personId);
        if (application == null || person == null)
            return;

        ApplicationProfileInstancePersonService.UnlinkPerson(objectSpace, application, person);
        if (objectSpace.IsModified)
            objectSpace.CommitChanges();

        model.CaseTab = "people";
        await LoadAsync(showLoading: false);
    }

    private Task SaveHeaderFieldAsync(ApplicationWorkspaceCaseHeaderFieldUpdate update) =>
        SaveHeaderFieldsAsync(new[] { update });

    private async Task SaveHeaderFieldsAsync(IReadOnlyList<ApplicationWorkspaceCaseHeaderFieldUpdate> updates)
    {
        var model = ComponentModel;
        if (model == null || _application == null || updates == null || updates.Count == 0)
            return;

        var applicationId = ResolveApplicationProfileInstanceId();
        if (applicationId == Guid.Empty)
            return;

        using var objectSpace = _application.CreateObjectSpace(typeof(ApplicationProfileInstance));
        var application = objectSpace.GetObjectByKey<ApplicationProfileInstance>(applicationId);
        if (application == null)
            return;

        foreach (var update in ApplicationProfileInstanceSeretmezlikSourceProgress.OrderForApply(updates))
        {
            if (update == null || string.IsNullOrWhiteSpace(update.Key))
                continue;

            if (!ApplicationWorkspaceCaseHeaderFieldsHelper.TryApply(application, objectSpace, update, out var error))
            {
                model.HeaderFieldStatusMessage = error;
                model.HeaderFieldStatusIsError = true;
                return;
            }
        }

        if (objectSpace.IsModified)
            objectSpace.CommitChanges();

        model.HeaderFieldStatusMessage = null;
        model.HeaderFieldStatusIsError = false;
        model.StagedHeaderSelection = null;
        await LoadAsync(showLoading: false);
    }

    private void OpenNewAlternativeAddress()
    {
        if (_application == null)
            return;

        AlternativeAddressCatalogOpenHelper.TryOpenNew(_application, (savedId, displayName) =>
        {
            if (savedId == Guid.Empty)
                return;

            StageHeaderSelection(
                ApplicationWorkspaceCaseHeaderFieldsHelper.InvitationAlternativeAddress,
                savedId,
                displayName);
        });
    }

    private void OpenNewInvitationSite(string fieldKey)
    {
        if (_application == null || string.IsNullOrWhiteSpace(fieldKey))
            return;

        var fields = ComponentModel?.Snapshot?.CaseView?.HeaderFields;
        var cityId = fields?
            .FirstOrDefault(field => field.Key == ApplicationWorkspaceCaseHeaderFieldsHelper.InvitationCity)
            ?.SelectedId;
        if (cityId is not Guid id || id == Guid.Empty)
            return;

        InvitationSiteCatalogOpenHelper.TryOpenNew(_application, fieldKey, id, (savedId, displayName) =>
        {
            if (savedId == Guid.Empty)
                return;

            StageHeaderSelection(fieldKey, savedId, displayName);
        });
    }

    private void StageHeaderSelection(string key, Guid id, string? displayName)
    {
        var model = ComponentModel;
        if (model == null || id == Guid.Empty || string.IsNullOrWhiteSpace(key))
            return;

        model.StagedHeaderSelection = new ApplicationWorkspaceStagedHeaderSelection
        {
            Token = (model.StagedHeaderSelection?.Token ?? 0) + 1,
            Key = key,
            Value = id.ToString("D"),
            DisplayName = displayName ?? string.Empty,
        };
    }

    private async Task SaveOrganizationLetterheadAsync(ApplicationWorkspaceOrganizationLetterheadUpdate update)
    {
        var model = ComponentModel;
        if (model == null || _application == null || update == null)
            return;

        var applicationId = ResolveApplicationProfileInstanceId();
        if (applicationId == Guid.Empty)
            return;

        using var objectSpace = _application.CreateObjectSpace(typeof(ApplicationProfileInstance));
        var application = objectSpace.GetObjectByKey<ApplicationProfileInstance>(applicationId);
        if (application == null)
            return;

        if (update.MakeDefault)
        {
            var defaultId = update.SelectedId ?? Guid.Empty;
            if (!OrganizationCatalogHelper.TryMakeDefault(objectSpace, update.Kind, defaultId, out var defaultError))
            {
                model.OrganizationStatusMessage = defaultError;
                model.OrganizationStatusIsError = true;
                return;
            }
        }
        else if (!OrganizationCatalogHelper.TryAssign(
                     application, objectSpace, update.Kind, update.SelectedId, out var error))
        {
            model.OrganizationStatusMessage = error;
            model.OrganizationStatusIsError = true;
            return;
        }

        objectSpace.SetModified(application);
        if (objectSpace.IsModified)
            objectSpace.CommitChanges();

        model.OrganizationStatusMessage = null;
        model.OrganizationStatusIsError = false;
        await LoadAsync(showLoading: false);
    }

    private void OpenOrganizationCatalogEditor((string Kind, Guid Id) request)
    {
        if (_application == null || string.IsNullOrWhiteSpace(request.Kind))
            return;

        var wasNew = request.Id == Guid.Empty;
        OrganizationCatalogsOpenHelper.TryOpenEditor(
            _application,
            request.Kind,
            request.Id,
            onClosed: wasNew ? null : () => _ = LoadAsync(showLoading: false),
            onSaved: savedId =>
            {
                if (wasNew && savedId != Guid.Empty)
                {
                    _ = SaveOrganizationLetterheadAsync(new ApplicationWorkspaceOrganizationLetterheadUpdate
                    {
                        Kind = request.Kind,
                        SelectedId = savedId,
                    });
                    return;
                }

                _ = LoadAsync(showLoading: false);
            });
    }

    private void SelectPersonRow(int rowIndex)
    {
        var model = ComponentModel;
        if (model == null)
            return;

        model.SelectedPersonRowIndex = model.SelectedPersonRowIndex == rowIndex ? -1 : rowIndex;
        UpdateActionState(model);
    }

    private async Task OpenPersonDetailAsync()
    {
        var model = ComponentModel;
        if (model == null || _application == null)
            return;

        var personTab = model.Snapshot?.Tabs.FirstOrDefault(t => t.Key == "person");
        if (personTab == null
            || model.SelectedPersonRowIndex < 0
            || model.SelectedPersonRowIndex >= personTab.RowPersonIds.Count)
        {
            return;
        }

        var personId = personTab.RowPersonIds[model.SelectedPersonRowIndex];
        if (personId == Guid.Empty)
            return;

        PersonIntakeWizardOpenHelper.TryShowExisting(_application, personId);
        await Task.Delay(16);
    }

    private Task OpenDocumentCopiesAsync()
    {
        var model = ComponentModel;
        if (model == null || _application == null)
            return Task.CompletedTask;

        var applicationId = ResolveApplicationProfileInstanceId();
        var personTab = model.Snapshot?.Tabs.FirstOrDefault(t => t.Key == "person");
        if (personTab == null || personTab.RowApplicationProfileInstancePersonIds.Count == 0 || applicationId == Guid.Empty)
            return Task.CompletedTask;

        IReadOnlyList<Guid> rowIds;
        if (model.SelectedPersonRowIndex >= 0
            && model.SelectedPersonRowIndex < personTab.RowApplicationProfileInstancePersonIds.Count)
        {
            rowIds = [personTab.RowApplicationProfileInstancePersonIds[model.SelectedPersonRowIndex]];
        }
        else
        {
            rowIds = personTab.RowApplicationProfileInstancePersonIds.Where(id => id != Guid.Empty).Distinct().ToList();
        }

        ApplicationWorkspaceDocumentCopiesOpenHelper.TryOpen(
            _application,
            applicationId,
            rowIds,
            VisaPreviewSlotViewHelper.ResolveOwnerViewId(View));

        return Task.CompletedTask;
    }

    private Task NewApplicationFromProfileAsync(Guid profileId)
    {
        if (_application == null || profileId == Guid.Empty)
            return Task.CompletedTask;

        ApplicationWorkspaceProfileRailHelper.TryCreateNewApplicationFromProfile(
            _application,
            profileId,
            ResolveApplicationProfileInstanceId(),
            _application.MainWindow,
            out _);

        return Task.CompletedTask;
    }

    private Task OpenProfileConfigAsync(Guid profileId)
    {
        if (_application == null || profileId == Guid.Empty)
            return Task.CompletedTask;

        ApplicationWorkspaceProfileRailHelper.TryOpenProfileConfiguration(
            _application,
            profileId,
            _application.MainWindow);

        return Task.CompletedTask;
    }

        private Task OnCaseWorkspaceLayoutChanged(string layout)
    {
        var normalized = CaseWorkspaceLayoutPreference.Normalize(layout);
        if (ComponentModel != null)
            ComponentModel.CaseWorkspaceLayout = normalized;
        UserCaseWorkspaceLayoutHelper.PersistForCurrentUser(_application, normalized);
        return Task.CompletedTask;
    }

    private Task OnCaseTabChanged(string tab)
    {
        if (ComponentModel != null)
        {
            ComponentModel.CaseTab = string.IsNullOrWhiteSpace(tab) ? "overview" : tab;
            if (!string.Equals(ComponentModel.CaseTab, "people", StringComparison.OrdinalIgnoreCase))
                ComponentModel.PeopleLinkedRecordFocusKey = null;
        }

        return Task.CompletedTask;
    }

    private Task OnLinkedRecordTileClicked(string tabKey)
    {
        if (ComponentModel == null)
            return Task.CompletedTask;

        ComponentModel.CaseTab = "people";
        ComponentModel.PeopleLinkedRecordFocusKey = string.IsNullOrWhiteSpace(tabKey) ? null : tabKey.Trim();
        return Task.CompletedTask;
    }

    private async Task OnIssuedHeaderNewRequested(string key)
    {
        var applicationId = ResolveApplicationProfileInstanceId();
        if (_application == null || applicationId == Guid.Empty)
            return;

        if (IssueIssuedHeaderComposeService.TryResolveKind(key, out _))
        {
            await IssueIssuedHeaderPreviewSlotOpenHelper.TryOpenComposeAsync(
                _application,
                applicationId,
                key,
                View?.Id);
            return;
        }

        if (string.Equals(key, ApplicationWorkspaceIssuedRecordsCatalog.IssuedVisa, StringComparison.OrdinalIgnoreCase)
            && await IssueIssuedVisaPreviewSlotOpenHelper.TryOpenComposeAsync(
                _application,
                applicationId,
                View?.Id))
        {
            return;
        }

        ApplicationWorkspaceIssuedHeaderOpenHelper.TryCreate(
            _application,
            _application.MainWindow,
            applicationId,
            key);
    }

    private async Task OnIssuedHeaderOpenRequested(ApplicationWorkspaceIssuedHeaderOpenRequest request)
    {
        if (_application == null || request == null || request.Id == Guid.Empty)
            return;

        var applicationId = ResolveApplicationProfileInstanceId();
        if (IssueIssuedHeaderComposeService.TryResolveKind(request.Key, out _) && applicationId != Guid.Empty)
        {
            await IssueIssuedHeaderPreviewSlotOpenHelper.TryOpenAsync(
                _application,
                applicationId,
                request.Key,
                request.Id,
                View?.Id);
            return;
        }

        if (string.Equals(request.Key, ApplicationWorkspaceIssuedRecordsCatalog.IssuedVisa, StringComparison.OrdinalIgnoreCase)
            && applicationId != Guid.Empty
            && await IssueIssuedVisaPreviewSlotOpenHelper.TryOpenComposeAsync(
                _application,
                applicationId,
                View?.Id,
                request.Id))
        {
            return;
        }

        ApplicationWorkspaceIssuedHeaderOpenHelper.TryOpen(
            _application,
            _application.MainWindow,
            request.Key,
            request.Id);
    }

    private async Task BackToListAsync()
    {
        var model = ComponentModel;
        if (model != null)
            model.LinksLockBypassed = false;

        PermitClose();
        await Task.Yield();
        View?.Close();
    }

    private Task SetLinksLockBypassedAsync(bool bypassed)
    {
        var model = ComponentModel;
        if (model == null)
            return Task.CompletedTask;

        model.LinksLockBypassed = bypassed;
        UpdateActionState(model);
        return Task.CompletedTask;
    }

    private static bool IsRosterEffectivelyLocked(ApplicationWorkspaceModel model) =>
        model.Snapshot?.CaseChrome.ResolvedLinksLocked == true
        && !model.LinksLockBypassed;

    private static IDisposable? BeginRosterLockBypassIfNeeded(ApplicationWorkspaceModel model) =>
        model.LinksLockBypassed
            ? ApplicationProfileInstancePersonRosterLockHelper.SuppressForCurrentAsyncFlow()
            : null;

    private void SyncCloseGuard(bool dirty)
    {
        if (CurrentObject is ApplicationWorkspaceHost host)
            host.HasUnsavedEdits = dirty;

        if (_application?.ServiceProvider == null || View == null)
            return;

        _application.ServiceProvider
            .GetService<IUnsavedChangesConfirmationService>()
            ?.SetModified(View, dirty, canAutoCommit: false);
    }

    private void PermitClose()
    {
        if (CurrentObject is ApplicationWorkspaceHost host)
            host.AllowCloseWithoutPrompt = true;
        SyncCloseGuard(false);
    }

    private Task DeleteCaseAsync()
    {
        var model = ComponentModel;
        var applicationId = ResolveApplicationProfileInstanceId();
        if (model == null || _application == null || applicationId == Guid.Empty)
            return Task.CompletedTask;

        model.DeleteCaseErrorMessage = null;
        try
        {
            using var objectSpace = _application.CreateObjectSpace(typeof(ApplicationProfileInstance));
            if (!ApplicationProfileInstanceDeleteHelper.TryDelete(objectSpace, applicationId, out var error))
            {
                model.DeleteCaseErrorMessage = error;
                return Task.CompletedTask;
            }
        }
        catch (Exception ex)
        {
            model.DeleteCaseErrorMessage = EntitySaveExceptionFormatter.ToOfficerMessage(ex);
            return Task.CompletedTask;
        }

        _application.ServiceProvider?.GetService<IApplicationProfileInstanceDeletedNotifier>()?.NotifyDeleted(applicationId);
        PermitClose();
        View?.Close();
        return Task.CompletedTask;
    }

    private async Task SetSpecialFollowUpAsync(bool enabled)
    {
        var model = ComponentModel;
        var applicationId = ResolveApplicationProfileInstanceId();
        if (model == null || _application == null || applicationId == Guid.Empty)
            return;

        try
        {
            using var objectSpace = _application.CreateObjectSpace(typeof(ApplicationProfileInstance));
            var application = objectSpace.GetObjectByKey<ApplicationProfileInstance>(applicationId);
            if (application == null)
                return;

            if (application.IsSpecialFollowUp == enabled)
                return;

            application.IsSpecialFollowUp = enabled;
            objectSpace.CommitChanges();
            _application.ServiceProvider?.GetService<IApplicationProfileInstanceDeletedNotifier>()
                ?.NotifySpecialFollowUpChanged(applicationId, enabled);
        }
        catch (Exception ex)
        {
            model.HeaderFieldStatusMessage = EntitySaveExceptionFormatter.ToOfficerMessage(ex);
            model.HeaderFieldStatusIsError = true;
            return;
        }

        model.HeaderFieldStatusMessage = null;
        model.HeaderFieldStatusIsError = false;
        await LoadAsync(showLoading: false);
    }

        private void NotifyListProgressChanged(Guid applicationId)
    {
        if (applicationId == Guid.Empty)
            return;

        // Process-wide hub — does not depend on DI resolving the list notifier.
        ApplicationProfileInstanceListDisplayHub.NotifyProgressChanged(applicationId);
    }

    private Task OpenResminamalarAsync()
    {
        var applicationId = ResolveApplicationProfileInstanceId();
        if (_application == null || applicationId == Guid.Empty)
            return Task.CompletedTask;

        ApplicationWorkspaceResminamalarOpenHelper.TryOpen(
            _application,
            applicationId,
            VisaPreviewSlotViewHelper.ResolveOwnerViewId(View));

        return Task.CompletedTask;
    }

    private async Task OpenPersonDetailByIndexAsync(int rowIndex)
    {
        var model = ComponentModel;
        if (model == null)
            return;

        model.SelectedPersonRowIndex = rowIndex;
        UpdateActionState(model);
        await OpenPersonDetailAsync();
    }

    private async Task RelinkPersonAsync(Guid personId)
    {
        var model = ComponentModel;
        var applicationId = ResolveApplicationProfileInstanceId();
        if (model == null || _application == null || applicationId == Guid.Empty || personId == Guid.Empty)
            return;

        if (IsRosterEffectivelyLocked(model))
            return;

        using var rosterBypass = BeginRosterLockBypassIfNeeded(model);
        using var objectSpace = _application.CreateObjectSpace(typeof(ApplicationProfileInstance));
        var application = objectSpace.GetObjectByKey<ApplicationProfileInstance>(applicationId);
        var person = objectSpace.GetObjectByKey<Person>(personId);
        if (application == null || person == null)
            return;

        if (!ApplicationProfileInstancePersonService.RelinkPerson(objectSpace, application, person))
            return;

        if (objectSpace.IsModified)
            objectSpace.CommitChanges();

        model.CaseTab = "people";
        await LoadAsync(showLoading: false);
    }

    private async Task SaveProgressNotesAsync(string notes)
    {
        var model = ComponentModel;
        var applicationId = ResolveApplicationProfileInstanceId();
        if (model == null || _application == null || applicationId == Guid.Empty)
            return;

        try
        {
            using var objectSpace = _application.CreateObjectSpace(typeof(ApplicationProfileInstance));
            var service = _caseProgressService
                ?? _application.ServiceProvider?.GetService<IOfficerShellCaseProgressService>()
                ?? new OfficerShellCaseProgressService();

            var result = service.SaveOfficerNotes(objectSpace, applicationId, notes);
            if (!result.Success)
            {
                model.ProgressStatusMessage = result.ErrorMessage ?? "Could not save notes.";
                model.ProgressStatusIsError = true;
                return;
            }

            objectSpace.CommitChanges();
            model.ProgressStatusMessage = "Notes saved.";
            model.ProgressStatusIsError = false;
            await LoadAsync(showLoading: false);
        }
        catch (Exception ex)
        {
            model.ProgressStatusMessage = ex.Message;
            model.ProgressStatusIsError = true;
        }
    }

    private async Task UploadMinistryLetterAsync(OfficerShellCaseProgressFileUpload upload)
    {
        var model = ComponentModel;
        var applicationId = ResolveApplicationProfileInstanceId();
        if (model == null || _application == null || applicationId == Guid.Empty)
            return;

        try
        {
            using var objectSpace = _application.CreateObjectSpace(typeof(ApplicationProfileInstance));
            var service = _caseProgressService
                ?? _application.ServiceProvider?.GetService<IOfficerShellCaseProgressService>()
                ?? new OfficerShellCaseProgressService();

            var result = service.SetMinistryLetter(
                objectSpace,
                applicationId,
                upload.FileName,
                upload.Content,
                upload.ProgressId);

            if (!result.Success)
            {
                model.ProgressStatusMessage = result.ErrorMessage ?? "Could not upload ministry letter.";
                model.ProgressStatusIsError = true;
                return;
            }

            objectSpace.CommitChanges();
            model.ProgressStatusMessage = "Ministry letter uploaded.";
            model.ProgressStatusIsError = false;
            await LoadAsync(showLoading: false);
        }
        catch (Exception ex)
        {
            model.ProgressStatusMessage = ex.Message;
            model.ProgressStatusIsError = true;
        }
    }

    private Task SaveStepAsync(OfficerShellCaseProgressStepCorrection request) =>
        SaveStepDraftAsync(ProgressStepDraftPrepare.Ready(request));

    private async Task<bool> SaveStepDraftAsync(ProgressStepDraftPrepare draft)
    {
        var model = ComponentModel;
        var applicationId = ResolveApplicationProfileInstanceId();
        if (model == null || _application == null || applicationId == Guid.Empty)
            return false;
        if (draft.Failed || !draft.HasWork)
            return !draft.Failed;

        try
        {
            using var objectSpace = _application.CreateObjectSpace(typeof(ApplicationProfileInstance));
            var service = _caseProgressService
                ?? _application.ServiceProvider?.GetService<IOfficerShellCaseProgressService>()
                ?? new OfficerShellCaseProgressService();

            if (draft.Request is { } request)
            {
                var corrected = service.CorrectStep(
                    objectSpace,
                    applicationId,
                    request.ProgressId,
                    request.Date,
                    request.SubmissionDocumentNumber,
                    request.ResultNumber,
                    request.ProcessNumber,
                    request.ExceptionalDate);
                if (!corrected.Success)
                {
                    model.ProgressStatusMessage = corrected.ErrorMessage ?? "Could not save this step.";
                    model.ProgressStatusIsError = true;
                    return false;
                }
            }

            if (draft.Submission is { } submission)
            {
                var submitted = service.SaveMigrationSubmission(
                    objectSpace,
                    applicationId,
                    submission.Date,
                    submission.DocumentNumber,
                    submission.FileName,
                    submission.FileContent);
                if (!submitted.Success)
                {
                    model.ProgressStatusMessage = submitted.ErrorMessage ?? "Could not save the migration submission.";
                    model.ProgressStatusIsError = true;
                    return false;
                }
            }

            foreach (var change in draft.Files)
            {
                OfficerShellCaseProgressResult fileResult;
                if (change.Remove)
                {
                    fileResult = service.RemoveProgressFile(objectSpace, applicationId, change.ProgressId, change.FileId ?? Guid.Empty);
                }
                else if (change.FileId is Guid fileId && fileId != Guid.Empty)
                {
                    fileResult = service.ReplaceProgressFile(objectSpace, applicationId, change.ProgressId, fileId, change.FileName, change.Content);
                }
                else
                {
                    fileResult = service.AddProgressFile(objectSpace, applicationId, change.ProgressId, change.Slot, change.FileName, change.Content);
                }

                if (!fileResult.Success)
                {
                    model.ProgressStatusMessage = fileResult.ErrorMessage ?? "Could not update the file.";
                    model.ProgressStatusIsError = true;
                    return false;
                }
            }

            objectSpace.CommitChanges();
            NotifyListProgressChanged(applicationId);
            model.ProgressStatusMessage = draft.Submission != null && draft.Request == null && draft.Files.Count == 0
                ? "Submission saved."
                : VisaUiMessages.Get("ApplicationProfileInstance.Workspace.StepSaved");
            model.ProgressStatusIsError = false;
            model.ProgressCorrectionRevision++;
            await LoadAsync(showLoading: false);
            return true;
        }
        catch (Exception ex)
        {
            model.ProgressStatusMessage = ex.Message;
            model.ProgressStatusIsError = true;
            return false;
        }
    }

    private async Task ChangeFileAsync(OfficerShellCaseProgressFileChange change)
    {
        var model = ComponentModel;
        var applicationId = ResolveApplicationProfileInstanceId();
        if (model == null || _application == null || applicationId == Guid.Empty)
            return;

        try
        {
            using var objectSpace = _application.CreateObjectSpace(typeof(ApplicationProfileInstance));
            var service = _caseProgressService
                ?? _application.ServiceProvider?.GetService<IOfficerShellCaseProgressService>()
                ?? new OfficerShellCaseProgressService();
            OfficerShellCaseProgressResult result;
            if (change.Remove)
            {
                result = service.RemoveProgressFile(objectSpace, applicationId, change.ProgressId, change.FileId ?? Guid.Empty);
            }
            else if (change.FileId is Guid fileId && fileId != Guid.Empty)
            {
                result = service.ReplaceProgressFile(objectSpace, applicationId, change.ProgressId, fileId, change.FileName, change.Content);
            }
            else
            {
                result = service.AddProgressFile(objectSpace, applicationId, change.ProgressId, change.Slot, change.FileName, change.Content);
            }

            if (!result.Success)
            {
                model.ProgressStatusMessage = result.ErrorMessage ?? "Could not update the file.";
                model.ProgressStatusIsError = true;
                return;
            }

            objectSpace.CommitChanges();
            model.ProgressStatusMessage = change.Remove
                ? VisaUiMessages.Get("ApplicationProfileInstance.Workspace.FileRemoved")
                : change.FileId is Guid
                    ? VisaUiMessages.Get("ApplicationProfileInstance.Workspace.FileReplaced")
                    : VisaUiMessages.Get("ApplicationProfileInstance.Workspace.FileAdded");
            model.ProgressStatusIsError = false;
            await LoadAsync(showLoading: false);
        }
        catch (Exception ex)
        {
            model.ProgressStatusMessage = ex.Message;
            model.ProgressStatusIsError = true;
        }
    }

    private async Task AdvanceCaseProgressAsync(OfficerShellCaseProgressAdvanceRequest request)
    {
        var model = ComponentModel;
        var applicationId = ResolveApplicationProfileInstanceId();
        if (model == null || _application == null || applicationId == Guid.Empty || _advanceInFlight)
            return;

        _advanceInFlight = true;
        try
        {
            using var objectSpace = _application.CreateObjectSpace(typeof(ApplicationProfileInstance));
            var service = _caseProgressService
                ?? _application.ServiceProvider?.GetService<IOfficerShellCaseProgressService>()
                ?? new OfficerShellCaseProgressService();

            var result = service.Advance(
                objectSpace,
                applicationId,
                request.StateCode,
                request.Notes,
                request.Date,
                request.LetterFileName,
                request.LetterContent,
                request.ProcessNumber,
                request.ResultNumber,
                request.SubmissionDocumentNumber,
                request.AdditionalFiles.Count == 0
                    ? null
                    : request.AdditionalFiles.Select(file => (file.FileName, file.Content)).ToList(),
                request.ExceptionalDate);

            if (!result.Success)
            {
                model.ProgressStatusMessage = result.ErrorMessage ?? "Could not advance progress.";
                model.ProgressStatusIsError = true;
                return;
            }

            if (result.AlreadyRecorded)
            {
                model.ProgressStatusMessage = null;
                model.ProgressStatusIsError = false;
                await LoadAsync(showLoading: false);
                return;
            }

            objectSpace.CommitChanges();
            NotifyListProgressChanged(applicationId);
            model.ProgressStatusMessage = null;
            model.ProgressStatusIsError = false;
            model.ShowProgressRevertToHere = false;
            model.CaseTab = "progress";
            // Keep the open section, scroll, and form. The opening skeleton replaces the workspace.
            await LoadAsync(showLoading: false);
            model.ProgressStatusMessage = "Progress advanced.";
        }
        catch (Exception ex)
        {
            model.ProgressStatusMessage = ex.Message;
            model.ProgressStatusIsError = true;
            ReportProgressAdvanceFailure(ex, applicationId, request.StateCode);
        }
        finally
        {
            _advanceInFlight = false;
        }
    }

    private void ReportProgressAdvanceFailure(
        Exception exception,
        Guid applicationId,
        string? stateCode)
    {
        var reporter = _errorReporter
            ?? _application?.ServiceProvider?.GetService<IApplicationErrorReporter>();
        reporter?.ReportProgressAdvanceError(
            exception,
            ApplicationRuntimeLogCategories.ApplicationWorkspaceCaseProgress,
            applicationId,
            stateCode);
    }

    private async Task SaveMigrationSubmissionAsync(OfficerShellCaseMigrationSubmissionRequest request)
    {
        var model = ComponentModel;
        var applicationId = ResolveApplicationProfileInstanceId();
        if (model == null || _application == null || applicationId == Guid.Empty)
            return;

        try
        {
            using var objectSpace = _application.CreateObjectSpace(typeof(ApplicationProfileInstance));
            var service = _caseProgressService
                ?? _application.ServiceProvider?.GetService<IOfficerShellCaseProgressService>()
                ?? new OfficerShellCaseProgressService();

            var result = service.SaveMigrationSubmission(
                objectSpace,
                applicationId,
                request.Date,
                request.DocumentNumber,
                request.FileName,
                request.FileContent);

            if (!result.Success)
            {
                model.ProgressStatusMessage = result.ErrorMessage ?? "Could not save the migration submission.";
                model.ProgressStatusIsError = true;
                return;
            }

            objectSpace.CommitChanges();
            NotifyListProgressChanged(applicationId);
            model.ProgressStatusMessage = "Submission saved.";
            model.ProgressStatusIsError = false;
            await LoadAsync(showLoading: false);
        }
        catch (Exception ex)
        {
            model.ProgressStatusMessage = ex.Message;
            model.ProgressStatusIsError = true;
        }
    }

    private async Task RevertCaseProgressAsync(OfficerShellCaseProgressRevertRequest request)
    {
        var model = ComponentModel;
        var applicationId = ResolveApplicationProfileInstanceId();
        if (model == null || _application == null || applicationId == Guid.Empty)
            return;

        try
        {
            using var objectSpace = _application.CreateObjectSpace(typeof(ApplicationProfileInstance));
            var service = _caseProgressService
                ?? _application.ServiceProvider?.GetService<IOfficerShellCaseProgressService>()
                ?? new OfficerShellCaseProgressService();

            var result = service.Revert(objectSpace, applicationId, request.StepKey);

            if (!result.Success)
            {
                model.ProgressStatusMessage = result.ErrorMessage ?? "Could not revert progress.";
                model.ProgressStatusIsError = true;
                await LoadAsync(showLoading: false);
                return;
            }

            objectSpace.CommitChanges();
            NotifyListProgressChanged(applicationId);
            model.ShowProgressRevertToHere = true;
            model.ProgressStatusMessage = string.Equals(
                request.StepKey,
                "office",
                StringComparison.OrdinalIgnoreCase)
                ? "Returned to office preparation."
                : "Progress reverted.";
            model.ProgressStatusIsError = false;
            model.CaseTab = "progress";
            await LoadAsync(showLoading: false);
        }
        catch (Exception ex)
        {
            model.ProgressStatusMessage = ex.Message;
            model.ProgressStatusIsError = true;
            await LoadAsync(showLoading: false);
        }
    }

    private async Task SearchPersonLinkCandidatesAsync(string searchText)
    {
        var model = ComponentModel;
        var applicationId = ResolveApplicationProfileInstanceId();
        if (model == null || _application == null || applicationId == Guid.Empty)
            return;

        model.PersonLinkIsSearching = true;
        try
        {
            using var objectSpace = _application.CreateObjectSpace(typeof(Person));
            var service = _personLinkQueryService
                ?? _application.ServiceProvider?.GetService<IApplicationProfileInstancePersonLinkQueryService>()
                ?? new ApplicationProfileInstancePersonLinkQueryService();

            model.PersonLinkCandidates = service.SearchCandidates(objectSpace, applicationId, searchText);
        }
        catch (Exception ex)
        {
            model.PersonLinkStatusMessage = ex.Message;
            model.PersonLinkStatusIsError = true;
            model.PersonLinkCandidates = Array.Empty<ApplicationProfileInstancePersonLinkCandidateRow>();
        }
        finally
        {
            model.PersonLinkIsSearching = false;
        }
    }

    private async Task LinkPersonFromPickerAsync(Guid personId)
    {
        var model = ComponentModel;
        var applicationId = ResolveApplicationProfileInstanceId();
        if (model == null || _application == null || applicationId == Guid.Empty || personId == Guid.Empty)
            return;

        // Close search dialog as soon as Link is clicked; reopen only if linking fails.
        model.ShowPersonLinkPicker = false;

        try
        {
            using var objectSpace = _application.CreateObjectSpace(typeof(ApplicationProfileInstance));
            var application = objectSpace.GetObjectByKey<ApplicationProfileInstance>(applicationId);
            var person = objectSpace.GetObjectByKey<Person>(personId);
            if (application == null || person == null)
            {
                model.PersonLinkStatusMessage = VisaUiMessages.Get("ApplicationProfileInstance.LinkReview.PersonOrApplicationNotFound");
                model.PersonLinkStatusIsError = true;
                model.ShowPersonLinkPicker = true;
                return;
            }

            if (IsRosterEffectivelyLocked(model))
            {
                model.PersonLinkStatusMessage = VisaUiMessages.Get("ApplicationProfileInstancePerson.RosterLockedWhenWorkflowTerminal");
                model.PersonLinkStatusIsError = true;
                model.ShowPersonLinkPicker = true;
                return;
            }

            if (ApplicationProfileInstancePersonLinkPassportGate.TryGetBlockReason(person, out var passportBlock))
            {
                model.PersonLinkStatusMessage = passportBlock;
                model.PersonLinkStatusIsError = true;
                model.ShowPersonLinkPicker = true;
                return;
            }

            model.PersonLinkReviewExisting = false;
            model.PersonLinkReviewPersonId = personId;
            model.PersonLinkReviewPersonName = person.FullName;
            model.PersonLinkReviewPhotoDataUri = PdfPersonPhotoDataUri.FromBytes(person.Photo);
            var newLines = PersonLinkReview.Build(objectSpace, application, person).ToList();
            ApplyCaseLocationDefaultsFromSnapshot(model, application, newLines);
            model.PersonLinkReviewLines = newLines;
            model.ShowPersonLinkPicker = false;
            model.ShowPersonLinkReview = true;
            model.PersonLinkStatusMessage = null;
            model.PersonLinkStatusIsError = false;
        }
        catch (Exception ex)
        {
            model.PersonLinkStatusMessage = EntitySaveExceptionFormatter.ToOfficerMessage(ex);
            model.PersonLinkStatusIsError = true;
            model.ShowPersonLinkPicker = true;
        }

        await Task.CompletedTask;
    }

    private async Task OpenExistingPersonLinkReviewAsync(Guid personId)
    {
        var model = ComponentModel;
        var applicationId = ResolveApplicationProfileInstanceId();
        if (model == null || _application == null || applicationId == Guid.Empty || personId == Guid.Empty)
            return;

        try
        {
            using var objectSpace = _application.CreateObjectSpace(typeof(ApplicationProfileInstance));
            var application = objectSpace.GetObjectByKey<ApplicationProfileInstance>(applicationId);
            var person = objectSpace.GetObjectByKey<Person>(personId);
            if (application == null || person == null)
            {
                model.PersonLinkStatusMessage = VisaUiMessages.Get("ApplicationProfileInstance.LinkReview.PersonOrApplicationNotFound");
                model.PersonLinkStatusIsError = true;
                return;
            }

            // Locked cases may still open Linked records in read-only (eye / name).
            var lines = PersonLinkReview.Build(objectSpace, application, person).ToList();
            PersonLinkReview.PreferCaseLinks(objectSpace, application, person, lines);
            ApplyCaseLocationDefaultsFromSnapshot(model, application, lines);
            model.PersonLinkReviewExisting = true;
            model.PersonLinkReviewPersonId = personId;
            model.PersonLinkReviewPersonName = person.FullName;
            model.PersonLinkReviewPhotoDataUri = PdfPersonPhotoDataUri.FromBytes(person.Photo);
            model.PersonLinkReviewLines = lines;
            model.ShowPersonLinkPicker = false;
            model.ShowPersonLinkReview = true;
            model.PersonLinkStatusMessage = null;
            model.PersonLinkStatusIsError = false;
        }
        catch (Exception ex)
        {
            model.PersonLinkStatusMessage = EntitySaveExceptionFormatter.ToOfficerMessage(ex);
            model.PersonLinkStatusIsError = true;
        }

        await Task.CompletedTask;
    }


    private static void ApplyCaseLocationDefaultsFromSnapshot(
        ApplicationWorkspaceModel model,
        ApplicationProfileInstance application,
        IList<PersonLinkReviewLine> lines)
    {
        if (model == null || application == null || lines == null)
            return;

        var headers = model.Snapshot?.CaseView?.HeaderFields;
        string? HeaderValue(string key)
        {
            var field = headers?.FirstOrDefault(f => string.Equals(f.Key, key, StringComparison.Ordinal));
            if (field == null)
                return null;
            if (!string.IsNullOrWhiteSpace(field.Value) && field.Value != "—")
                return field.Value;
            if (!string.IsNullOrWhiteSpace(field.DisplayValue) && field.DisplayValue != "—")
                return field.DisplayValue;
            return null;
        }

        var caseWp = HeaderValue(ApplicationWorkspaceCaseHeaderFieldsHelper.WorkPermitLocation);
        if (string.IsNullOrWhiteSpace(caseWp))
            caseWp = CaseWorkPermitLocationCopy.ResolveCaseLocations(application);

        var caseBz = HeaderValue(ApplicationWorkspaceCaseHeaderFieldsHelper.BorderZone);
        if (string.IsNullOrWhiteSpace(caseBz))
            caseBz = CaseBorderZoneLocationCopy.ResolveCaseLocations(application);

        PersonLinkReview.ApplyCaseLocationDefaults(lines, caseWp, caseBz);
    }

    private async Task JoinPersonLinkReviewAsync()
    {
        var model = ComponentModel;
        var applicationId = ResolveApplicationProfileInstanceId();
        var personId = model?.PersonLinkReviewPersonId ?? Guid.Empty;
        if (model == null || _application == null || applicationId == Guid.Empty || personId == Guid.Empty)
            return;

        if (!PersonLinkReview.TryValidateRequiredCancelDocuments(model.PersonLinkReviewLines, out var cancelRequiredError))
        {
            model.PersonLinkStatusMessage = cancelRequiredError;
            model.PersonLinkStatusIsError = true;
            return;
        }

        model.PersonLinkIsLinking = true;
        await Task.Delay(16);
        try
        {
            using var objectSpace = _application.CreateObjectSpace(typeof(ApplicationProfileInstance));
            var application = objectSpace.GetObjectByKey<ApplicationProfileInstance>(applicationId);
            var person = objectSpace.GetObjectByKey<Person>(personId);
            if (application == null || person == null)
            {
                model.PersonLinkStatusMessage = VisaUiMessages.Get("ApplicationProfileInstance.LinkReview.PersonOrApplicationNotFound");
                model.PersonLinkStatusIsError = true;
                return;
            }

            if (IsRosterEffectivelyLocked(model))
            {
                model.PersonLinkStatusMessage = VisaUiMessages.Get("ApplicationProfileInstancePerson.RosterLockedWhenWorkflowTerminal");
                model.PersonLinkStatusIsError = true;
                return;
            }

            using var rosterBypass = BeginRosterLockBypassIfNeeded(model);
            var existing = model.PersonLinkReviewExisting;
            if (!existing)
            {
                var linked = ApplicationProfileInstancePersonService.LinkPerson(objectSpace, application, person);
                if (linked == null)
                {
                    model.PersonLinkStatusMessage = VisaUiMessages.Get("ApplicationProfileInstance.LinkReview.CouldNotLink");
                    model.PersonLinkStatusIsError = true;
                    return;
                }
            }

            PersonLinkReview.ApplyJoinLinks(objectSpace, application, person, model.PersonLinkReviewLines);
            objectSpace.CommitChanges();
            ClearPersonLinkReview(model);
            model.ShowPersonLinkPicker = false;
            model.PersonLinkCandidates = Array.Empty<ApplicationProfileInstancePersonLinkCandidateRow>();
            model.PersonLinkStatusMessage = null;
            model.PersonLinkStatusIsError = false;
            model.LastLinkedPersonId = person.ID;
            model.CaseTab = "people";
            await LoadAsync(showLoading: false);
            FocusLastLinkedPerson(model);
        }
        catch (Exception ex)
        {
            model.PersonLinkStatusMessage = EntitySaveExceptionFormatter.ToOfficerMessage(ex);
            model.PersonLinkStatusIsError = true;
        }
        finally
        {
            model.PersonLinkIsLinking = false;
        }
    }

    private Task CancelPersonLinkReviewAsync()
    {
        var model = ComponentModel;
        if (model == null)
            return Task.CompletedTask;

        var existing = model.PersonLinkReviewExisting;
        ClearPersonLinkReview(model);
        if (!existing)
            model.ShowPersonLinkPicker = true;
        model.PersonLinkStatusMessage = null;
        model.PersonLinkStatusIsError = false;
        return Task.CompletedTask;
    }

    private Task SelectPersonLinkReviewAsync(PersonLinkReviewChoiceRequest request)
    {
        var model = ComponentModel;
        if (model == null || request == null)
            return Task.CompletedTask;
        if (IsRosterEffectivelyLocked(model))
            return Task.CompletedTask;

        using var rosterBypass = BeginRosterLockBypassIfNeeded(model);
        var line = PersonLinkReview.FindChoiceLine(model.PersonLinkReviewLines, request);
        if (line == null)
            return Task.CompletedTask;

        // The case view object space is non-persistent and cannot load Visa (or other link records).
        if (_application == null)
        {
            PersonLinkReview.ApplyChoice(line, request.ObjectId);
        }
        else
        {
            using var objectSpace = _application.CreateObjectSpace(typeof(ApplicationProfileInstance));
            PersonLinkReview.ApplyChoice(line, request.ObjectId, objectSpace);
            if (line.Kind == ApplicationProfileInstancePersonLinkKind.AddressOfResidence)
            {
                var applicationId = ResolveApplicationProfileInstanceId();
                var application = objectSpace.GetObjectByKey<ApplicationProfileInstance>(applicationId);
                var person = objectSpace.GetObjectByKey<Person>(model.PersonLinkReviewPersonId);
                if (application != null && person != null)
                    PersonLinkReview.RefreshAddressSlot2Choices(objectSpace, application, person, model.PersonLinkReviewLines);
            }
            else if (line.Kind == ApplicationProfileInstancePersonLinkKind.WorkDuty
                && request.ObjectId != Guid.Empty)
            {
                var person = objectSpace.GetObjectByKey<Person>(model.PersonLinkReviewPersonId);
                if (person != null)
                {
                    PersonLinkReview.RememberWorkDutyForPosition(
                        objectSpace, model.PersonLinkReviewLines, person, request.ObjectId);
                    objectSpace.CommitChanges();
                }
            }
        }
        if (line.Kind == ApplicationProfileInstancePersonLinkKind.AddressOfResidence)
        {
            model.PersonLinkReviewDeclineCaseSummaryAddress = line.ObjectId != Guid.Empty;
            model.PersonLinkReviewEditedAddressId = line.ObjectId;
        }

        model.PersonLinkReviewLines = model.PersonLinkReviewLines.ToArray();
        return Task.CompletedTask;
    }

    private Task CreatePersonLinkReviewAsync(PersonLinkReviewLine line)
    {
        var model = ComponentModel;
        if (model == null || _application == null || model.PersonLinkReviewPersonId == Guid.Empty)
            return Task.CompletedTask;
        if (IsRosterEffectivelyLocked(model))
            return Task.CompletedTask;

        using var objectSpace = _application.CreateObjectSpace(typeof(Person));
        var person = objectSpace.GetObjectByKey<Person>(model.PersonLinkReviewPersonId);
        model.PersonLinkReviewCreateForm = PersonLinkReview.BuildCreateForm(
            objectSpace,
            line.Kind,
            line.Label,
            line.SlotIndex,
            model.PersonLinkReviewLines,
            person);
        return Task.CompletedTask;
    }

    private Task SavePersonLinkReviewCreateAsync(PersonLinkReviewCreateForm form)
    {
        var model = ComponentModel;
        var applicationId = ResolveApplicationProfileInstanceId();
        if (model == null || _application == null || form == null || applicationId == Guid.Empty || model.PersonLinkReviewPersonId == Guid.Empty)
            return Task.CompletedTask;
        if (IsRosterEffectivelyLocked(model))
            return Task.CompletedTask;

        try
        {
            using var rosterBypass = BeginRosterLockBypassIfNeeded(model);
            using var objectSpace = _application.CreateObjectSpace(typeof(ApplicationProfileInstance));
            var application = objectSpace.GetObjectByKey<ApplicationProfileInstance>(applicationId);
            var person = objectSpace.GetObjectByKey<Person>(model.PersonLinkReviewPersonId);
            if (person == null)
            {
                form.Error = VisaUiMessages.Get("ApplicationProfileInstance.LinkReview.PersonNotFound");
                model.PersonLinkReviewCreateForm = form;
                return Task.CompletedTask;
            }

            var passportId = model.PersonLinkReviewLines
                .FirstOrDefault(item => item.Kind == ApplicationProfileInstancePersonLinkKind.Passport)?.ObjectId ?? Guid.Empty;
            var savedId = PersonLinkReview.TryCreate(
                objectSpace, person, form, passportId, out var error, application, model.PersonLinkReviewLines);
            if (savedId == Guid.Empty)
            {
                form.Error = error ?? VisaUiMessages.Get("ApplicationProfileInstance.LinkReview.CouldNotSave");
                model.PersonLinkReviewCreateForm = form;
                return Task.CompletedTask;
            }

            objectSpace.CommitChanges();
            var line = PersonLinkReview.FindChoiceLine(
                model.PersonLinkReviewLines,
                new PersonLinkReviewChoiceRequest(form.Kind, savedId, form.SlotIndex))
                ?? model.PersonLinkReviewLines.FirstOrDefault(item => item.Kind == form.Kind);
            if (line != null)
                PersonLinkReview.SelectSaved(
                    objectSpace, application, person, line, savedId, model.PersonLinkReviewLines);
            if (form.Kind == ApplicationProfileInstancePersonLinkKind.AddressOfResidence
                && application != null)
            {
                PersonLinkReview.RefreshAddressSlot2Choices(objectSpace, application, person, model.PersonLinkReviewLines);
                model.PersonLinkReviewDeclineCaseSummaryAddress = true;
                model.PersonLinkReviewEditedAddressId = savedId;
            }

            form.Saved = true;
            form.Error = null;
            model.PersonLinkReviewCreateForm = null;
            model.PersonLinkReviewLines = model.PersonLinkReviewLines.ToArray();
        }
        catch (Exception ex)
        {
            form.Error = EntitySaveExceptionFormatter.ToOfficerMessage(ex);
            model.PersonLinkReviewCreateForm = form;
        }

        return Task.CompletedTask;
    }

    private Task RememberCreatedReviewAsync(ApplicationProfileInstancePersonLinkKind kind, Guid savedId)
    {
        var model = ComponentModel;
        var applicationId = ResolveApplicationProfileInstanceId();
        if (model == null || _application == null || applicationId == Guid.Empty || savedId == Guid.Empty)
            return Task.CompletedTask;

        using var objectSpace = _application.CreateObjectSpace(typeof(ApplicationProfileInstance));
        var application = objectSpace.GetObjectByKey<ApplicationProfileInstance>(applicationId);
        var person = objectSpace.GetObjectByKey<Person>(model.PersonLinkReviewPersonId);
        var line = model.PersonLinkReviewLines.FirstOrDefault(item => item.Kind == kind);
        if (person == null || line == null)
            return Task.CompletedTask;

        PersonLinkReview.SelectSaved(objectSpace, application, person, line, savedId);
        if (line.Kind == ApplicationProfileInstancePersonLinkKind.AddressOfResidence
            && application != null)
            PersonLinkReview.RefreshAddressSlot2Choices(objectSpace, application, person, model.PersonLinkReviewLines);
        if (line.Kind == ApplicationProfileInstancePersonLinkKind.AddressOfResidence && line.ObjectId != Guid.Empty)
        {
            model.PersonLinkReviewDeclineCaseSummaryAddress = true;
            model.PersonLinkReviewEditedAddressId = line.ObjectId;
        }

        model.PersonLinkReviewLines = model.PersonLinkReviewLines.ToArray();        return Task.CompletedTask;
    }

    private Task EditPersonLinkReviewAsync(PersonLinkReviewLine line)
    {
        var model = ComponentModel;
        var applicationId = ResolveApplicationProfileInstanceId();
        if (model == null || _application == null || line == null || applicationId == Guid.Empty || model.PersonLinkReviewPersonId == Guid.Empty)
            return Task.CompletedTask;
        if (IsRosterEffectivelyLocked(model))
            return Task.CompletedTask;

        using var objectSpace = _application.CreateObjectSpace(typeof(ApplicationProfileInstance));
        var application = objectSpace.GetObjectByKey<ApplicationProfileInstance>(applicationId);
        var person = objectSpace.GetObjectByKey<Person>(model.PersonLinkReviewPersonId);
        model.PersonLinkReviewCreateForm = PersonLinkReview.BuildEditForm(
            objectSpace, application, person, line, model.PersonLinkReviewLines);
        return Task.CompletedTask;
    }

    private Task ApplyPersonLinkWorkDutyTextAsync(string? text)
    {
        var model = ComponentModel;
        var applicationId = ResolveApplicationProfileInstanceId();
        if (model == null || _application == null || applicationId == Guid.Empty || model.PersonLinkReviewPersonId == Guid.Empty)
            return Task.CompletedTask;
        if (IsRosterEffectivelyLocked(model))
            return Task.CompletedTask;

        using var rosterBypass = BeginRosterLockBypassIfNeeded(model);
        var line = model.PersonLinkReviewLines
            .FirstOrDefault(item => item.Kind == ApplicationProfileInstancePersonLinkKind.WorkDuty);
        if (line == null)
            return Task.CompletedTask;

        if (string.IsNullOrWhiteSpace(text))
        {
            PersonLinkReview.ApplyChoice(line, Guid.Empty);
            model.PersonLinkReviewLines = model.PersonLinkReviewLines.ToArray();
            return Task.CompletedTask;
        }

        try
        {
            using var objectSpace = _application.CreateObjectSpace(typeof(ApplicationProfileInstance));
            var application = objectSpace.GetObjectByKey<ApplicationProfileInstance>(applicationId);
            var person = objectSpace.GetObjectByKey<Person>(model.PersonLinkReviewPersonId);
            if (person == null)
                return Task.CompletedTask;

            var savedId = PersonLinkReview.EnsureWorkDutyFromText(
                objectSpace, person, text, model.PersonLinkReviewLines, out _);
            if (savedId == Guid.Empty)
                return Task.CompletedTask;

            objectSpace.CommitChanges();
            PersonLinkReview.SelectSaved(
                objectSpace, application, person, line, savedId, model.PersonLinkReviewLines);
            model.PersonLinkReviewLines = model.PersonLinkReviewLines.ToArray();
        }
        catch
        {
        }

        return Task.CompletedTask;
    }

    private static void FocusLastLinkedPerson(ApplicationWorkspaceModel model)
    {
        var people = model.Snapshot?.CaseView?.People;
        if (people == null || model.LastLinkedPersonId == Guid.Empty)
            return;

        var person = people.FirstOrDefault(p => p.PersonId == model.LastLinkedPersonId);
        if (person == null)
            return;

        model.SelectedPersonRowIndex = person.Index;
        model.CanOpenPersonDetail = true;
    }

    private static void ClearPersonLinkReview(ApplicationWorkspaceModel model)
    {
        model.ShowPersonLinkReview = false;
        model.PersonLinkReviewExisting = false;
        model.PersonLinkReviewPersonId = Guid.Empty;
        model.PersonLinkReviewPersonName = null;
        model.PersonLinkReviewPhotoDataUri = null;
        model.PersonLinkReviewLines = Array.Empty<PersonLinkReviewLine>();
        model.PersonLinkReviewDeclineCaseSummaryAddress = false;
        model.PersonLinkReviewEditedAddressId = Guid.Empty;
        model.PersonLinkReviewCreateForm = null;
    }

    private Task ClosePersonLinkPickerAsync()
    {
        var model = ComponentModel;
        if (model == null)
            return Task.CompletedTask;

        model.ShowPersonLinkPicker = false;
        model.PersonLinkCandidates = Array.Empty<ApplicationProfileInstancePersonLinkCandidateRow>();
        model.PersonLinkStatusMessage = null;
        model.PersonLinkStatusIsError = false;
        ClearPersonLinkReview(model);
        return Task.CompletedTask;
    }

    private void ApplyApplicationProfileInstanceIdFromContext()
    {
        if (CurrentObject is not ApplicationWorkspaceHost host || host.ApplicationProfileInstanceId != Guid.Empty)
            return;

        var pending = _application != null
            ? ApplicationWorkspacePendingOpenGate.Get(_application)
            : Guid.Empty;
        if (pending != Guid.Empty)
            host.ApplicationProfileInstanceId = pending;
    }

    private Guid ResolveApplicationProfileInstanceId()
    {
        ApplyApplicationProfileInstanceIdFromContext();
        if (CurrentObject is ApplicationWorkspaceHost host && host.ApplicationProfileInstanceId != Guid.Empty)
            return host.ApplicationProfileInstanceId;

        return _application != null
            ? ApplicationWorkspacePendingOpenGate.Get(_application)
            : Guid.Empty;
    }


    private void ApplyCaseTabCaption(ApplicationWorkspaceSnapshot? snapshot)
    {
        if (CurrentObject is not ApplicationWorkspaceHost host || snapshot == null)
            return;

        var chrome = snapshot.CaseChrome ?? snapshot.CaseView?.Chrome;
        var name = chrome?.ProfileTemplateName;
        if (string.IsNullOrWhiteSpace(name))
            name = chrome?.DisplayNumber;
        if (string.IsNullOrWhiteSpace(name))
            name = snapshot.Profile?.Title;
        if (string.IsNullOrWhiteSpace(name))
            return;

        host.TabCaption = VisaUiMessages.Format("ApplicationProfileInstance.Workspace.CaseTabCaption", name.Trim());
        if (View != null && !string.IsNullOrWhiteSpace(host.TabCaption))
            View.Caption = host.TabCaption;
    }
}