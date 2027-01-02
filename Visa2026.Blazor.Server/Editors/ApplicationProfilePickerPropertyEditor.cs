#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DevExpress.ExpressApp;
using DevExpress.ExpressApp.Core;
using DevExpress.ExpressApp.Blazor.Components.Models;
using DevExpress.ExpressApp.Blazor.Editors;
using DevExpress.ExpressApp.Editors;
using DevExpress.ExpressApp.Model;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using DevExpress.ExpressApp.Security;
using Microsoft.Extensions.DependencyInjection;
using Visa2026.Module.BusinessObjects;
using Visa2026.Module.Localization;
using Visa2026.Module.BusinessObjects.ApplicationProfilePicker;
using Visa2026.Module.Editors;
using Visa2026.Module.Services.ApplicationProfilePicker;
using Visa2026.Module.Services.ApplicationWorkspace;
using Visa2026.Module.Services.ApplicationProfileWizard;
using Visa2026.Module.Services.PreviewSlot;

namespace Visa2026.Blazor.Server.Editors;

[PropertyEditor(typeof(string), ApplicationProfilePickerEditorAliases.Picker, false)]
public class ApplicationProfilePickerPropertyEditor : BlazorPropertyEditorBase, IComplexViewItem
{
    private XafApplication? _application;
    private IApplicationProfilePickerQueryService? _queryService;
    private IApplicationProfilePickerContext? _context;
    private IApprovalLegCatalogChangeNotifier? _catalogChanged;
    private IReadOnlyList<ApplicationWorkspaceCaseHeaderFieldUpdate> _caseSummaryUpdates
        = Array.Empty<ApplicationWorkspaceCaseHeaderFieldUpdate>();
    /// <summary>
    /// True after the officer clicks a chain on this profile. A shared catalog id
    /// from another profile is not a choice for the profile now on screen.
    /// </summary>
    private bool _versionExplicitlyChosen;

    public ApplicationProfilePickerPropertyEditor(Type objectType, IModelMemberViewItem model)
        : base(objectType, model) { }

    public override ApplicationProfilePickerModel ComponentModel => (ApplicationProfilePickerModel)base.ComponentModel;

    void IComplexViewItem.Setup(IObjectSpace objectSpace, XafApplication application)
    {
        _application = application;
        _queryService = application.ServiceProvider?.GetService<IApplicationProfilePickerQueryService>();
        _context = application.ServiceProvider?.GetService<IApplicationProfilePickerContext>();
        _catalogChanged = application.ServiceProvider?.GetService<IApprovalLegCatalogChangeNotifier>();
        if (_catalogChanged != null)
        {
            _catalogChanged.Changed -= OnApprovalLegCatalogChanged;
            _catalogChanged.Changed += OnApprovalLegCatalogChanged;
        }
    }

    protected override IComponentModel CreateComponentModel() => new ApplicationProfilePickerModel
    {
        IsLoading = true,
        Step = 1,
        InitialLoadRequested = EventCallback.Factory.Create(this, LoadAsync),
        UseProfileRequested = EventCallback.Factory.Create(this, UseProfileAsync),
        NextStepRequested = EventCallback.Factory.Create(this, NextStepAsync),
        BackStepRequested = EventCallback.Factory.Create(this, BackStepAsync),
        SelectProfileRequested = EventCallback.Factory.Create<Guid>(this, SelectProfile),
        SelectVersionRequested = EventCallback.Factory.Create<Guid>(this, SelectVersion),
        SelectSubmitToOrganizationRequested = EventCallback.Factory.Create<string>(this, SelectSubmitToOrganization),
        NewApprovalLegRequested = EventCallback.Factory.Create(this, OpenNewApprovalLeg),
        OpenApprovalLegRequested = EventCallback.Factory.Create<Guid>(this, OpenApprovalLeg),
        OpenApprovalLegCatalogRequested = EventCallback.Factory.Create(this, OpenApprovalLegCatalog),
        MakeDefaultApprovalLegRequested = EventCallback.Factory.Create<Guid>(this, SetDefaultApprovalLeg),
        CaseSummaryFieldChanged = EventCallback.Factory.Create<ApplicationWorkspaceCaseHeaderFieldUpdate>(this, OnCaseSummaryFieldChanged),
        CaseSummaryRecentSelected = EventCallback.Factory.Create<Guid>(this, OnCaseSummaryRecentSelectedAsync),
        AlternativeAddressCreateRequested = EventCallback.Factory.Create(this, OpenNewAlternativeAddress),
        InvitationSiteCreateRequested = EventCallback.Factory.Create<string>(this, OpenNewInvitationSite),
        MoveToShelfRequested = EventCallback.Factory.Create<(Guid ProfileId, Guid? ShelfId)>(this, MoveToShelfAsync),
        CreateShelfRequested = EventCallback.Factory.Create<(Guid ProfileId, string Name)>(this, CreateShelfAsync),
        RenameShelfRequested = EventCallback.Factory.Create<(Guid ShelfId, string Name)>(this, RenameShelfAsync),
        DeleteShelfRequested = EventCallback.Factory.Create<Guid>(this, DeleteShelfAsync),
    };

    protected override void OnCurrentObjectChanged()
    {
        base.OnCurrentObjectChanged();

        var model = ComponentModel;
        if (model == null || model.IsLoading)
            return;

        _versionExplicitlyChosen = false;
        _ = LoadAsync();
    }

    private ApplicationProfilePickerOpenContext? OpenContext =>
        _context?.Context ?? (_application != null
            ? ApplicationProfilePickerContextGate.Get(_application)
            : null);

    private Task LoadAsync() => LoadAsync(showLoading: true);

    private async Task LoadAsync(bool showLoading)
    {
        var model = ComponentModel;
        if (model == null)
            return;

        if (showLoading)
            model.IsLoading = true;
        model.StatusMessage = null;
        model.IsStatusError = false;
        model.IsStatusWarning = false;
        if (showLoading)
            await Task.Delay(16);

        try
        {
            if (_application == null)
            {
                model.StatusMessage = "ApplicationProfileInstance host is not ready. Close and reopen the picker.";
                model.IsStatusError = true;
                return;
            }

            var queryService = _queryService
                ?? _application.ServiceProvider?.GetService<IApplicationProfilePickerQueryService>();
            if (queryService == null)
            {
                model.StatusMessage = "Application Profile picker service is not registered.";
                model.IsStatusError = true;
                return;
            }

            using var objectSpace = _application.CreateObjectSpace(typeof(ApplicationProfile));
            var openContext = OpenContext;
            var route = openContext?.CreationProgressRoute;

            model.RouteHint = route.HasValue
                ? VisaUiMessages.Format("ApplicationProfileInstance.Picker.RouteHint", ApplicationProfilePickerDisplayHelper.FormatProgressRoute(route.Value))
                : VisaUiMessages.Get("ApplicationProfileInstance.Picker.RouteHintDefault");

            var rows = queryService.GetProfiles(objectSpace, route, seedPersonId: null);
            model.Shelves = ApplicationProfilePickerShelfService.ListShelves(objectSpace, route)
                .Select(s => new ApplicationProfilePickerModel.ShelfModel
                {
                    Id = s.ID,
                    Name = ApplicationProfilePickerShelfService.DisplayName(s),
                    IsSystem = s.IsSystem,
                }).ToList();

            model.Rows = rows.Select(r => new ApplicationProfilePickerModel.PickerRowModel
            {
                ProfileId = r.ProfileId,
                Name = r.Name,
                MetaLine = r.MetaLine,
                SeedUsageLine = r.SeedUsageLine,
                IsConfigLocked = r.IsConfigLocked,
                ShelfIds = r.ShelfIds,
                LastUsedAt = r.LastUsedAt,
                HasOpenApplicationForSeedPerson = r.HasOpenApplicationForSeedPerson,
                RequiresApprovalLegVersion = r.RequiresApprovalLegVersion,
                RequiresSubmitToOrganization = r.RequiresSubmitToOrganization,
                MissingApprovalLegVersions = r.RequiresApprovalLegVersion
                    && r.ApprovalLegVersions.Count == 0,
                ApprovalLegVersions = r.ApprovalLegVersions.Select(v => new ApplicationProfilePickerModel.VersionOptionModel
                {
                    VersionId = v.VersionId,
                    Name = v.Name,
                    IsDefault = v.IsDefault,
                    MinistryNames = v.MinistryNames,
                }).ToList(),
            }).ToList();

            if (model.SelectedProfileId == Guid.Empty && model.Rows.Count > 0)
                model.SelectedProfileId = model.Rows[0].ProfileId;

            EnsureSelectedVersion(model);
            LoadOrganizationCatalogs(objectSpace, model);
        }
        catch (Exception ex)
        {
            model.StatusMessage = ex.Message;
            model.IsStatusError = true;
        }
        finally
        {
            model.IsLoading = false;
        }
    }

    private async Task NextStepAsync()
    {
        var model = ComponentModel;
        if (model == null || _application == null || model.IsAdvancing)
            return;

        if (model.SelectedProfileId == Guid.Empty)
        {
            model.StatusMessage = VisaUiMessages.Get("ApplicationProfileInstance.Picker.SelectFirst");
            model.IsStatusError = true;
            return;
        }

        var selected = model.Rows.FirstOrDefault(r => r.ProfileId == model.SelectedProfileId);
        if (model.Step == 2)
        {
            await ContinueFromLegsAsync();
            return;
        }

        if (selected?.RequiresSubmitToOrganization == true)
        {
            if (!await ShowAdvanceAsync(model, VisaUiMessages.Get("ApplicationProfileInstance.Picker.SubmitToOrganization")))
                return;

            try
            {
                LoadSubmitToOrganizationOptions(model);
                model.Step = 2;
                model.StatusMessage = null;
                model.IsStatusError = false;
            }
            finally
            {
                model.IsAdvancing = false;
            }

            return;
        }

        if (selected?.RequiresApprovalLegVersion == true)
        {
            if (!await ShowAdvanceAsync(model, VisaUiMessages.Get("ApplicationProfileInstance.Picker.ChooseLegs")))
                return;

            try
            {
                EnsureSelectedVersion(model);
                model.Step = 2;
                model.StatusMessage = null;
                model.IsStatusError = false;
            }
            finally
            {
                model.IsAdvancing = false;
            }

            return;
        }

        await EnterCaseSummaryAsync();
    }

    private async Task BackStepAsync()
    {
        var model = ComponentModel;
        if (model == null || model.IsAdvancing)
            return;

        var selected = model.Rows.FirstOrDefault(r => r.ProfileId == model.SelectedProfileId);
        if (!await ShowAdvanceAsync(model, PreviousStepTitle(model, selected)))
            return;

        try
        {
            if (model.Step == 4
                && (selected?.RequiresApprovalLegVersion == true
                    || selected?.RequiresSubmitToOrganization == true))
                model.Step = 2;
            else
                model.Step = 1;

            model.StatusMessage = null;
            model.IsStatusError = false;
            model.IsStatusWarning = false;
            model.HighlightMissingRequired = false;
        }
        finally
        {
            model.IsAdvancing = false;
        }
    }

    private async Task ContinueFromLegsAsync()
    {
        var model = ComponentModel;
        if (model == null || model.IsAdvancing)
            return;

        var selected = model.Rows.FirstOrDefault(r => r.ProfileId == model.SelectedProfileId);
        if (selected?.RequiresSubmitToOrganization == true)
        {
            if (string.IsNullOrWhiteSpace(model.SelectedSubmitToOrganizationValue))
            {
                model.StatusMessage = VisaUiMessages.Get("ApplicationProfileInstance.Picker.SelectSubmitToOrganization");
                model.IsStatusError = true;
                return;
            }

            _caseSummaryUpdates = ApplicationProfilePickerCaseSummaryDraft.Merge(
                _caseSummaryUpdates,
                new ApplicationWorkspaceCaseHeaderFieldUpdate
                {
                    Key = ApplicationWorkspaceCaseHeaderFieldsHelper.SubmitToOrganization,
                    Value = model.SelectedSubmitToOrganizationValue,
                });
            await EnterCaseSummaryAsync();
            return;
        }

        if (model.SelectedVersionId == Guid.Empty)
        {
            model.StatusMessage = VisaUiMessages.Get("ApplicationProfileInstance.Picker.SelectVersion");
            model.IsStatusError = true;
            return;
        }

        await EnterCaseSummaryAsync();
    }

    private void LoadSubmitToOrganizationOptions(ApplicationProfilePickerModel model)
    {
        if (_application == null)
        {
            model.SubmitToOrganizationOptions = Array.Empty<ApplicationProfilePickerModel.SubmitToOrganizationOptionModel>();
            return;
        }

        using var objectSpace = _application.CreateObjectSpace(typeof(ApprovingMinistry));
        var route = OpenContext?.CreationProgressRoute;
        var fields = ApplicationProfilePickerCaseSummaryDraft.Build(
            objectSpace,
            model.SelectedProfileId,
            _caseSummaryUpdates,
            route);
        var submitField = fields.FirstOrDefault(f =>
            string.Equals(
                f.Key,
                ApplicationWorkspaceCaseHeaderFieldsHelper.SubmitToOrganization,
                StringComparison.Ordinal));

        var options = submitField?.Options;
        if (options == null || options.Count == 0)
        {
            // Direct load when draft field was skipped (route not stamped yet).
            options = ApplicationProfileSubmitToOrganizationHelper.ListLookupOptions(objectSpace);
        }

        model.SubmitToOrganizationOptions = options
            .Select(o => new ApplicationProfilePickerModel.SubmitToOrganizationOptionModel
            {
                Value = string.IsNullOrWhiteSpace(o.SearchText) ? o.Id.ToString("D") : o.SearchText!,
                Name = o.DisplayName,
                Kind = string.IsNullOrWhiteSpace(o.Detail) ? "ministry" : o.Detail!,
            })
            .ToList();

        if (string.IsNullOrWhiteSpace(model.SelectedSubmitToOrganizationValue)
            && !string.IsNullOrWhiteSpace(submitField?.Value))
            model.SelectedSubmitToOrganizationValue = submitField!.Value;
    }

    private async Task EnterCaseSummaryAsync()
    {
        var model = ComponentModel;
        if (model == null || _application == null || model.IsAdvancing)
            return;

        if (!await ShowAdvanceAsync(model, VisaUiMessages.Get("ApplicationProfileInstance.Picker.CaseSummary")))
            return;

        try
        {
            EnsureOrganizationSelection(model);
            LoadCaseSummaryDraft(model);
            await LoadCaseSummaryRecentAsync(model);
            if (ApplicationProfilePickerCaseSummaryDraft.ShouldSkipStep(model.CaseSummaryFields))
            {
                // Empty Case summary (no Use fields): create immediately — no empty step.
                model.StatusMessage = VisaUiMessages.Get("ApplicationProfileInstance.Picker.Creating");
                await Task.Delay(48);
                await ExecuteCreateCoreAsync(model);
                return;
            }

            model.Step = 4;
            model.StatusMessage = null;
            model.IsStatusError = false;
            model.HighlightMissingRequired = false;
        }
        finally
        {
            model.IsAdvancing = false;
        }
    }

    private async Task UseProfileAsync()
    {
        var model = ComponentModel;
        if (model == null || _application == null || model.IsAdvancing)
            return;

        if (model.SelectedProfileId == Guid.Empty)
        {
            model.StatusMessage = VisaUiMessages.Get("ApplicationProfileInstance.Picker.SelectFirst");
            model.IsStatusError = true;
            return;
        }

        var selected = model.Rows.FirstOrDefault(r => r.ProfileId == model.SelectedProfileId);
        if (model.Step != 4)
        {
            await NextStepAsync();
            return;
        }

        if (selected?.RequiresApprovalLegVersion == true && model.SelectedVersionId == Guid.Empty)
        {
            model.StatusMessage = VisaUiMessages.Get("ApplicationProfileInstance.Picker.SelectVersion");
            model.IsStatusError = true;
            return;
        }

        if (!ApplicationProfilePickerCaseSummaryDraft.CanCreate(model.CaseSummaryFields))
        {
            model.StatusMessage = null;
            model.IsStatusError = false;
            model.HighlightMissingRequired = true;
            model.RequiredAttentionTick++;
            return;
        }

        model.HighlightMissingRequired = false;

        if (!await ShowAdvanceAsync(model, VisaUiMessages.Get("ApplicationProfileInstance.Picker.Creating"), moving: false))
            return;

        try
        {
            await ExecuteCreateCoreAsync(model);
        }
        finally
        {
            model.IsAdvancing = false;
        }
    }

    private async Task ExecuteCreateCoreAsync(ApplicationProfilePickerModel model)
    {
        if (_application == null)
            return;

        var organization = new ApplicationProfilePickerOrganizationSelection
        {
            CompanyId = model.SelectedCompanyId == Guid.Empty ? null : model.SelectedCompanyId,
            SignatoryId = model.SelectedSignatoryId == Guid.Empty ? null : model.SelectedSignatoryId,
            RepresentativeId = model.SelectedRepresentativeId == Guid.Empty ? null : model.SelectedRepresentativeId,
        };

        if (!ApplicationProfilePickerCompletionHelper.TryCreateApplication(
                _application,
                model.SelectedProfileId,
                model.SelectedVersionId == Guid.Empty ? null : model.SelectedVersionId,
                organization,
                _caseSummaryUpdates,
                out var createError))
        {
            model.StatusMessage = createError;
            model.IsStatusError = true;
            return;
        }

        model.StatusMessage = null;
        model.IsStatusError = false;
        await RememberCaseSummaryRecentAsync(model);
        // Workspace opened as a dialog; close the picker so Create does not leave a dead tab.
        View?.Close();
    }

    private void SelectProfile(Guid profileId)
    {
        var model = ComponentModel;
        if (model == null)
            return;

        model.SelectedProfileId = profileId;
        model.StatusMessage = null;
        model.IsStatusError = false;
        model.IsStatusWarning = false;
        model.HighlightMissingRequired = false;
        _caseSummaryUpdates = Array.Empty<ApplicationWorkspaceCaseHeaderFieldUpdate>();
        model.CaseSummaryFields = Array.Empty<ApplicationWorkspaceCaseHeaderField>();
        _versionExplicitlyChosen = false;
        model.SelectedVersionId = Guid.Empty;
        EnsureSelectedVersion(model);
    }

    private void SelectVersion(Guid versionId)
    {
        var model = ComponentModel;
        if (model == null)
            return;

        model.SelectedVersionId = versionId;
        _versionExplicitlyChosen = true;
        model.StatusMessage = null;
        model.IsStatusError = false;
    }

    private void EnsureSelectedVersion(ApplicationProfilePickerModel model)
    {
        var selected = model.Rows.FirstOrDefault(r => r.ProfileId == model.SelectedProfileId);
        if (selected == null || !selected.RequiresApprovalLegVersion)
        {
            model.SelectedVersionId = Guid.Empty;
            return;
        }

        model.SelectedVersionId = ApplicationProfilePickerVersionSelection.Resolve(
            model.SelectedVersionId,
            explicitlyChosen: _versionExplicitlyChosen,
            selected.ApprovalLegVersions.Select(v => new ApplicationProfilePickerVersionOption
            {
                VersionId = v.VersionId,
                IsDefault = v.IsDefault,
            }));
    }

    private async Task SetDefaultApprovalLeg(Guid versionId)
    {
        var model = ComponentModel;
        if (model == null || _application == null || versionId == Guid.Empty)
            return;

        var factory = _application.ServiceProvider?.GetService<INonSecuredObjectSpaceFactory>();
        if (factory == null)
        {
            model.StatusMessage = VisaUiMessages.Get("ApplicationProfileInstance.Picker.CouldNotSetDefault");
            model.IsStatusError = true;
            return;
        }

        using var objectSpace = factory.CreateNonSecuredObjectSpace<ApplicationProfile>();
        if (!ApplicationProfileApprovalLegVersionHelper.TrySetTemplateDefault(
                objectSpace,
                model.SelectedProfileId,
                versionId,
                out var error))
        {
            model.StatusMessage = error ?? VisaUiMessages.Get("ApplicationProfileInstance.Picker.CouldNotSetDefault");
            model.IsStatusError = true;
            return;
        }

        var step = model.Step;
        _versionExplicitlyChosen = false;
        await LoadAsync(showLoading: false);
        model.Step = step;
        StampSavedDefault(model, model.SelectedProfileId, versionId);
        model.SelectedVersionId = Guid.Empty;
        EnsureSelectedVersion(model);
    }

    private static void StampSavedDefault(ApplicationProfilePickerModel model, Guid profileId, Guid versionId)
    {
        if (profileId == Guid.Empty || versionId == Guid.Empty)
            return;

        model.Rows = model.Rows.Select(row =>
        {
            if (row.ProfileId != profileId)
                return row;

            return new ApplicationProfilePickerModel.PickerRowModel
            {
                ProfileId = row.ProfileId,
                Name = row.Name,
                MetaLine = row.MetaLine,
                SeedUsageLine = row.SeedUsageLine,
                IsConfigLocked = row.IsConfigLocked,
                ShelfIds = row.ShelfIds,
                LastUsedAt = row.LastUsedAt,
                HasOpenApplicationForSeedPerson = row.HasOpenApplicationForSeedPerson,
                RequiresApprovalLegVersion = row.RequiresApprovalLegVersion,
                RequiresSubmitToOrganization = row.RequiresSubmitToOrganization,
                MissingApprovalLegVersions = row.MissingApprovalLegVersions,
                ApprovalLegVersions = row.ApprovalLegVersions.Select(v => new ApplicationProfilePickerModel.VersionOptionModel
                {
                    VersionId = v.VersionId,
                    Name = v.Name,
                    IsDefault = v.VersionId == versionId,
                    MinistryNames = v.MinistryNames,
                }).ToList(),
            };
        }).ToList();
    }

    private void SelectSubmitToOrganization(string value)
    {
        var model = ComponentModel;
        if (model == null)
            return;
        model.SelectedSubmitToOrganizationValue = value ?? string.Empty;
    }

    private void OpenApprovalLegCatalog()
    {
        if (_application == null)
            return;

        ApplicationProfileWizardApprovalLegCatalogOpenHelper.TryOpen(
            _application,
            onChanged: OnApprovalLegCatalogChanged,
            ownerViewId: VisaPreviewSlotViewHelper.ResolveOwnerViewId(View),
            request: new ApprovalLegCatalogSlotRequest());
    }

    private void OpenNewApprovalLeg()
    {
        if (_application == null)
            return;

        ApplicationProfileWizardApprovalLegCatalogOpenHelper.TryOpen(
            _application,
            onChanged: OnApprovalLegCatalogChanged,
            ownerViewId: VisaPreviewSlotViewHelper.ResolveOwnerViewId(View),
            request: new ApprovalLegCatalogSlotRequest { StartNew = true });
    }

    private void OpenApprovalLeg(Guid versionId)
    {
        if (_application == null || versionId == Guid.Empty)
            return;

        ApplicationProfileWizardApprovalLegCatalogOpenHelper.TryOpen(
            _application,
            onChanged: OnApprovalLegCatalogChanged,
            ownerViewId: VisaPreviewSlotViewHelper.ResolveOwnerViewId(View),
            request: new ApprovalLegCatalogSlotRequest { FocusProfileId = versionId });
    }

    private void OnApprovalLegCatalogChanged()
    {
        _ = ReloadAfterCatalogChangeAsync();
    }

    private async Task ReloadAfterCatalogChangeAsync()
    {
        var model = ComponentModel;
        if (model == null)
            return;

        var step = model.Step;
        var preferId = _catalogChanged?.LastChangedProfileId;
        await LoadAsync(showLoading: false);
        model.Step = step;
        if (preferId is Guid id && id != Guid.Empty)
        {
            _versionExplicitlyChosen = true;
            model.SelectedVersionId = id;
        }

        EnsureSelectedVersion(model);
    }

    private void LoadOrganizationCatalogs(IObjectSpace objectSpace, ApplicationProfilePickerModel model)
    {
        model.Companies = OrganizationCatalogHelper.ListCompanies(objectSpace);
        model.Signatories = OrganizationCatalogHelper.ListSignatories(objectSpace);
        model.Representatives = OrganizationCatalogHelper.ListRepresentatives(objectSpace);
        EnsureOrganizationSelection(model);
    }

    private static void EnsureOrganizationSelection(ApplicationProfilePickerModel model)
    {
        model.SelectedCompanyId = EnsureCatalogId(model.SelectedCompanyId, model.Companies);
        model.SelectedSignatoryId = EnsureCatalogId(model.SelectedSignatoryId, model.Signatories);
        model.SelectedRepresentativeId = EnsureCatalogId(model.SelectedRepresentativeId, model.Representatives);
    }

    private static Guid EnsureCatalogId(Guid current, IReadOnlyList<OrganizationCatalogOption> options)
    {
        if (current != Guid.Empty && options.Any(o => o.Id == current))
            return current;

        return options.FirstOrDefault(o => o.IsDefault)?.Id
            ?? options.FirstOrDefault()?.Id
            ?? Guid.Empty;
    }

    private void OpenNewAlternativeAddress()
    {
        if (_application == null)
            return;

        AlternativeAddressCatalogOpenHelper.TryOpenNew(_application, (savedId, _) =>
        {
            if (savedId == Guid.Empty)
                return;

            OnCaseSummaryFieldChanged(new ApplicationWorkspaceCaseHeaderFieldUpdate
            {
                Key = ApplicationWorkspaceCaseHeaderFieldsHelper.InvitationAlternativeAddress,
                Value = savedId.ToString("D"),
            });
        });
    }

    private void OpenNewInvitationSite(string fieldKey)
    {
        if (_application == null || string.IsNullOrWhiteSpace(fieldKey))
            return;

        var fields = ComponentModel?.CaseSummaryFields;
        var cityId = fields?
            .FirstOrDefault(field => field.Key == ApplicationWorkspaceCaseHeaderFieldsHelper.InvitationCity)
            ?.SelectedId;
        if (cityId is not Guid id || id == Guid.Empty)
            return;

        InvitationSiteCatalogOpenHelper.TryOpenNew(_application, fieldKey, id, (savedId, _) =>
        {
            if (savedId == Guid.Empty)
                return;

            OnCaseSummaryFieldChanged(new ApplicationWorkspaceCaseHeaderFieldUpdate
            {
                Key = fieldKey,
                Value = savedId.ToString("D"),
            });
        });
    }

    private void OnCaseSummaryFieldChanged(ApplicationWorkspaceCaseHeaderFieldUpdate update)
    {
        var model = ComponentModel;
        if (model == null || update == null || string.IsNullOrWhiteSpace(update.Key))
            return;

        _caseSummaryUpdates = ApplicationProfilePickerCaseSummaryDraft.Merge(_caseSummaryUpdates, update);
        if (string.Equals(
            update.Key,
            ApplicationWorkspaceCaseHeaderFieldsHelper.TargetApplicationProfileInstance,
            StringComparison.Ordinal))
        {
            _caseSummaryUpdates = _caseSummaryUpdates
                .Where(item => !string.Equals(
                    item.Key,
                    ApplicationWorkspaceCaseHeaderFieldsHelper.TargetApplicationProfileInstanceProgress,
                    StringComparison.Ordinal))
                .ToList();
        }

        // Location multi-select: patch the existing field in place. A full draft rebuild
        // remounts LocationMultiSelectField and was dropping all but the last chip.
        if (TryPatchCaseSummaryLocationField(model, update))
        {
            model.Step = 4;
            model.StatusMessage = null;
            model.IsStatusError = false;
            return;
        }

        LoadCaseSummaryDraft(model);
        model.Step = 4;
        model.StatusMessage = null;
        model.IsStatusError = false;
    }

    private static bool TryPatchCaseSummaryLocationField(
        ApplicationProfilePickerModel model,
        ApplicationWorkspaceCaseHeaderFieldUpdate update)
    {
        if (!string.Equals(update.Key, ApplicationWorkspaceCaseHeaderFieldsHelper.BorderZone, StringComparison.Ordinal)
            && !string.Equals(update.Key, ApplicationWorkspaceCaseHeaderFieldsHelper.WorkPermitLocation, StringComparison.Ordinal))
            return false;

        var field = model.CaseSummaryFields?
            .FirstOrDefault(item => string.Equals(item.Key, update.Key, StringComparison.Ordinal));
        if (field == null || field.Kind != ApplicationWorkspaceCaseHeaderFieldKind.CommaSeparatedMultiSelect)
            return false;

        var text = update.Value ?? string.Empty;
        field.Value = text;
        field.DisplayValue = string.IsNullOrWhiteSpace(text) ? "—" : text;
        // Re-assign list so ComponentModel notifies Blazor without rebuilding from ObjectSpace.
        model.CaseSummaryFields = model.CaseSummaryFields!.ToList();
        return true;
    }

    private void LoadCaseSummaryDraft(ApplicationProfilePickerModel model)
    {
        if (_application == null)
        {
            model.CaseSummaryFields = Array.Empty<ApplicationWorkspaceCaseHeaderField>();
            return;
        }

        using var objectSpace = _application.CreateObjectSpace(typeof(ApplicationProfileInstance));
        model.CaseSummaryFields = ApplicationProfilePickerCaseSummaryDraft.Build(
            objectSpace,
            model.SelectedProfileId,
            _caseSummaryUpdates,
            OpenContext?.CreationProgressRoute,
            out var applyError);
        if (!string.IsNullOrWhiteSpace(applyError))
        {
            model.StatusMessage = applyError;
            model.IsStatusError = true;
        }
    }

    private static async Task<bool> ShowAdvanceAsync(
        ApplicationProfilePickerModel model,
        string stepTitle,
        bool moving = true)
    {
        model.IsAdvancing = true;
        model.IsStatusError = false;
        model.IsStatusWarning = false;
        model.StatusMessage = moving
            ? VisaUiMessages.Format("ApplicationProfileInstance.Picker.MovingTo", stepTitle)
            : stepTitle;
        await Task.Delay(48);
        return true;
    }

    private static string PreviousStepTitle(
        ApplicationProfilePickerModel model,
        ApplicationProfilePickerModel.PickerRowModel? selected)
    {
        if (model.Step == 4 && selected?.RequiresSubmitToOrganization == true)
            return VisaUiMessages.Get("ApplicationProfileInstance.Picker.SubmitToOrganization");

        if (model.Step == 4 && selected?.RequiresApprovalLegVersion == true)
            return VisaUiMessages.Get("ApplicationProfileInstance.Picker.ChooseLegs");

        return VisaUiMessages.Get("ApplicationProfileInstance.Picker.ChooseProfile");
    }

    private async Task MoveToShelfAsync((Guid ProfileId, Guid? ShelfId) args)
    {
        var model = ComponentModel;
        if (model == null || _application == null || args.ProfileId == Guid.Empty)
            return;

        var factory = _application.ServiceProvider?.GetService<INonSecuredObjectSpaceFactory>();
        if (factory == null)
        {
            model.StatusMessage = VisaUiMessages.Get("ApplicationProfileInstance.Picker.Shelf.MoveFailed");
            model.IsStatusError = true;
            return;
        }

        using var objectSpace = factory.CreateNonSecuredObjectSpace<ApplicationProfile>();
        if (!ApplicationProfilePickerShelfService.TryToggleShelf(objectSpace, args.ProfileId, args.ShelfId, out var error))
        {
            model.StatusMessage = error ?? VisaUiMessages.Get("ApplicationProfileInstance.Picker.Shelf.MoveFailed");
            model.IsStatusError = true;
            return;
        }

        var step = model.Step;
        await LoadAsync(showLoading: false);
        model.Step = step;
    }

    private async Task CreateShelfAsync((Guid ProfileId, string Name) args)
    {
        var model = ComponentModel;
        if (model == null || _application == null)
            return;

        var factory = _application.ServiceProvider?.GetService<INonSecuredObjectSpaceFactory>();
        if (factory == null)
        {
            model.StatusMessage = VisaUiMessages.Get("ApplicationProfileInstance.Picker.Shelf.MoveFailed");
            model.IsStatusError = true;
            return;
        }

        using var objectSpace = factory.CreateNonSecuredObjectSpace<ApplicationProfilePickerShelf>();
        var shelf = ApplicationProfilePickerShelfService.TryCreateShelf(objectSpace, args.Name, out var error);
        if (shelf == null)
        {
            model.StatusMessage = error ?? VisaUiMessages.Get("ApplicationProfileInstance.Picker.Shelf.NameRequired");
            model.IsStatusError = true;
            return;
        }

        if (args.ProfileId != Guid.Empty
            && !ApplicationProfilePickerShelfService.TryToggleShelf(objectSpace, args.ProfileId, shelf.ID, out var moveError))
        {
            model.StatusMessage = moveError ?? VisaUiMessages.Get("ApplicationProfileInstance.Picker.Shelf.MoveFailed");
            model.IsStatusError = true;
            return;
        }

        var step = model.Step;
        await LoadAsync(showLoading: false);
        model.Step = step;
    }

    private async Task RenameShelfAsync((Guid ShelfId, string Name) args)
    {
        var model = ComponentModel;
        if (model == null || _application == null || args.ShelfId == Guid.Empty)
            return;

        var factory = _application.ServiceProvider?.GetService<INonSecuredObjectSpaceFactory>();
        if (factory == null)
            return;

        using var objectSpace = factory.CreateNonSecuredObjectSpace<ApplicationProfilePickerShelf>();
        if (!ApplicationProfilePickerShelfService.TryRenameShelf(objectSpace, args.ShelfId, args.Name, out var error))
        {
            model.StatusMessage = error ?? VisaUiMessages.Get("ApplicationProfileInstance.Picker.Shelf.NameRequired");
            model.IsStatusError = true;
            return;
        }

        var step = model.Step;
        await LoadAsync(showLoading: false);
        model.Step = step;
    }

    private async Task DeleteShelfAsync(Guid shelfId)
    {
        var model = ComponentModel;
        if (model == null || _application == null || shelfId == Guid.Empty)
            return;

        var factory = _application.ServiceProvider?.GetService<INonSecuredObjectSpaceFactory>();
        if (factory == null)
            return;

        using var objectSpace = factory.CreateNonSecuredObjectSpace<ApplicationProfilePickerShelf>();
        if (!ApplicationProfilePickerShelfService.TryDeleteShelf(objectSpace, shelfId, out var error))
        {
            model.StatusMessage = error ?? VisaUiMessages.Get("ApplicationProfileInstance.Picker.Shelf.DeleteFailed");
            model.IsStatusError = true;
            return;
        }

        var step = model.Step;
        await LoadAsync(showLoading: false);
        model.Step = step;
    }

    private async Task OnCaseSummaryRecentSelectedAsync(Guid recentId)
    {
        var model = ComponentModel;
        if (model == null || recentId == Guid.Empty)
            return;

        var entry = model.CaseSummaryRecentEntries.FirstOrDefault(e => e.Id == recentId);
        if (entry == null)
            return;

        _caseSummaryUpdates = entry.Updates?.ToList()
            ?? new List<ApplicationWorkspaceCaseHeaderFieldUpdate>();
        LoadCaseSummaryDraft(model);
        model.SelectedCaseSummaryRecentId = recentId;
        model.Step = 4;
        model.StatusMessage = null;
        model.IsStatusError = false;
        await Task.CompletedTask;
    }

    private async Task LoadCaseSummaryRecentAsync(ApplicationProfilePickerModel model)
    {
        model.CaseSummaryRecentEntries = Array.Empty<ApplicationProfilePickerCaseSummaryRecentEntry>();
        model.SelectedCaseSummaryRecentId = Guid.Empty;

        var js = _application?.ServiceProvider?.GetService<IJSRuntime>();
        if (js == null)
            return;

        var userKey = CurrentUserStorageKey();
        try
        {
            // Drop pre-profile-scope cache so Invitation cannot see WP / extension cards.
            await js.InvokeAsync<bool>(
                "visaCaseSummaryRecent.save",
                ApplicationProfilePickerCaseSummaryRecentHelper.LegacyStorageKeyV1(userKey),
                null);
            await js.InvokeAsync<bool>(
                "visaCaseSummaryRecent.save",
                ApplicationProfilePickerCaseSummaryRecentHelper.LegacyStorageKeyV2(userKey),
                null);
            await js.InvokeAsync<int>(
                "visaCaseSummaryRecent.clearPrefix",
                ApplicationProfilePickerCaseSummaryRecentHelper.LegacyStorageKeyPrefixV3);

            if (model.SelectedProfileId == Guid.Empty)
                return;

            var key = ApplicationProfilePickerCaseSummaryRecentHelper.StorageKey(
                userKey,
                model.SelectedProfileId,
                model.SelectedVersionId);
            var json = await js.InvokeAsync<string>("visaCaseSummaryRecent.load", key);
            var all = ApplicationProfilePickerCaseSummaryRecentHelper.Deserialize(json);
            model.CaseSummaryRecentEntries =
                ApplicationProfilePickerCaseSummaryRecentHelper.ForProfile(
                    all,
                    model.SelectedProfileId,
                    model.SelectedVersionId);
        }
        catch (JSException)
        {
            model.CaseSummaryRecentEntries = Array.Empty<ApplicationProfilePickerCaseSummaryRecentEntry>();
        }
        catch (JSDisconnectedException)
        {
            model.CaseSummaryRecentEntries = Array.Empty<ApplicationProfilePickerCaseSummaryRecentEntry>();
        }
    }

    private async Task RememberCaseSummaryRecentAsync(ApplicationProfilePickerModel model)
    {
        var js = _application?.ServiceProvider?.GetService<IJSRuntime>();
        if (js == null || model.SelectedProfileId == Guid.Empty)
            return;

        var companyLabel = model.Companies
            .FirstOrDefault(c => c.Id == model.SelectedCompanyId)
            ?.DisplayName;
        var entry = ApplicationProfilePickerCaseSummaryRecentHelper.CreateFromFields(
            model.SelectedProfileId,
            model.SelectedVersionId,
            model.CaseSummaryFields,
            companyLabel);
        if (entry.Updates.Count == 0
            && string.IsNullOrWhiteSpace(entry.ProjectLabel)
            && string.IsNullOrWhiteSpace(entry.VisaTypeLabel))
            return;

        var userKey = CurrentUserStorageKey();
        var key = ApplicationProfilePickerCaseSummaryRecentHelper.StorageKey(
            userKey,
            model.SelectedProfileId,
            model.SelectedVersionId);

        try
        {
            var existingJson = await js.InvokeAsync<string>("visaCaseSummaryRecent.load", key);
            var all = ApplicationProfilePickerCaseSummaryRecentHelper.Deserialize(existingJson);
            var nextAll = ApplicationProfilePickerCaseSummaryRecentHelper.Push(all, entry);
            var json = ApplicationProfilePickerCaseSummaryRecentHelper.Serialize(nextAll);
            await js.InvokeAsync<bool>("visaCaseSummaryRecent.save", key, json);
            model.CaseSummaryRecentEntries =
                ApplicationProfilePickerCaseSummaryRecentHelper.ForProfile(
                    nextAll,
                    model.SelectedProfileId,
                    model.SelectedVersionId);
            model.SelectedCaseSummaryRecentId = entry.Id;
        }
        catch (JSException)
        {
        }
        catch (JSDisconnectedException)
        {
        }
    }

    private static string CurrentUserStorageKey()
    {
        try
        {
            var id = SecuritySystem.CurrentUserId;
            if (id is Guid guid && guid != Guid.Empty)
                return guid.ToString("D");
            if (id != null)
                return Convert.ToString(id) ?? "anon";
        }
        catch
        {
        }

        return "anon";
    }
}
