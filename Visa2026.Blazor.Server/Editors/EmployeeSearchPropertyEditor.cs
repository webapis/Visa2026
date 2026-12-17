#nullable enable
using System;
using System.Linq;
using System.Threading.Tasks;
using DevExpress.ExpressApp;
using DevExpress.ExpressApp.Blazor.Components.Models;
using DevExpress.ExpressApp.Blazor.Editors;
using DevExpress.ExpressApp.Editors;
using DevExpress.ExpressApp.Model;
using Microsoft.AspNetCore.Components;
using Visa2026.Module.BusinessObjects;
using Visa2026.Module.BusinessObjects.EmployeeSearch;
using Visa2026.Module.Editors;
using Visa2026.Module.Localization;
using Visa2026.Module.Services.EmployeeSearch;
using Visa2026.Module.Services.PersonDossier;

namespace Visa2026.Blazor.Server.Editors;

[PropertyEditor(typeof(string), EmployeeSearchEditorAliases.Search, false)]
public class EmployeeSearchPropertyEditor : BlazorPropertyEditorBase, IComplexViewItem
{
    private XafApplication? _application;
    private int _generation;
    private Func<string, Task> _removeChip = _ => Task.CompletedTask;
    private Action _reloadColumns = () => { };
    private int _columnsRequest;

    public EmployeeSearchPropertyEditor(Type objectType, IModelMemberViewItem model)
        : base(objectType, model)
    {
    }

    public override EmployeeSearchModel ComponentModel => (EmployeeSearchModel)base.ComponentModel;

    void IComplexViewItem.Setup(IObjectSpace objectSpace, XafApplication application) =>
        _application = application;

    protected override IComponentModel CreateComponentModel()
    {
        var host = CurrentObject as EmployeeSearchHost;
        var entry = host is { IsResults: true } ? EmployeeSearchResultSlot.TryGet(host) : null;
        var results = host?.IsResults == true;
        return new EmployeeSearchModel
        {
            IsLoading = !results,
            ShowResults = results,
            Rows = entry?.Result.Rows ?? Array.Empty<EmployeeSearchRow>(),
            Total = entry?.Result.Total ?? 0,
            Truncated = entry?.Result.Truncated ?? false,
            ResultChips = entry?.Chips ?? Array.Empty<EmployeeSearchChip>(),
            ResultGeneration = entry?.Generation ?? 0,
            Options = new EmployeeSearchOptions(),
            InitialLoadRequested = EventCallback.Factory.Create(this, LoadOptionsAsync),
            SearchRequested = EventCallback.Factory.Create<EmployeeSearchSubmission>(this, SearchAsync),
            EditCriteriaRequested = EventCallback.Factory.Create(this, EditCriteria),
            ConfigureColumnsRequested = EventCallback.Factory.Create(this, ConfigureColumns),
            ColumnsChanged = EventCallback.Factory.Create(this, NotifyResultsColumnsChanged),
            RegisterColumnReload = EventCallback.Factory.Create<Action>(this, RegisterColumnReload),
            ColumnsTabRequest = _columnsRequest,
            OpenDossierRequested = EventCallback.Factory.Create<Guid>(this, OpenDossier),
            ChipRemoved = EventCallback.Factory.Create<string>(this, RemoveChipFromCriteriaAsync),
            RegisterChipRemoval = EventCallback.Factory.Create<Func<string, Task>>(this, RegisterChipRemoval),
        };
    }

    protected override void OnCurrentObjectChanged()
    {
        base.OnCurrentObjectChanged();
        ApplyResult();
        _ = LoadOptionsAsync();
    }

    public void ApplyResult()
    {
        if (CurrentObject is not EmployeeSearchHost host || ComponentModel == null)
            return;

        var entry = EmployeeSearchResultSlot.TryGet(host);
        if (entry == null)
            return;

        var model = ComponentModel;
        model.Rows = entry.Result.Rows;
        model.Total = entry.Result.Total;
        model.Truncated = entry.Result.Truncated;
        model.ResultChips = entry.Chips;
        model.ResultGeneration = entry.Generation;
        model.ShowResults = true;
        model.IsLoading = false;
        model.IsBusy = false;
        model.StatusMessage = null;
        model.IsStatusError = false;
    }

    public Task RemoveChipAsync(string key) => _removeChip(key);

    private void RegisterChipRemoval(Func<string, Task> handler) =>
        _removeChip = handler ?? (_ => Task.CompletedTask);

    private async Task LoadOptionsAsync()
    {
        var generation = ++_generation;
        var model = ComponentModel;
        if (model == null)
            return;

        model.IsLoading = true;
        model.StatusMessage = null;
        model.IsStatusError = false;
        await Task.Yield();
        if (generation != _generation || ComponentModel == null || _application == null)
        {
            if (model.IsLoading && generation == _generation)
                model.IsLoading = false;
            return;
        }

        try
        {
            using var objectSpace = _application.CreateObjectSpace(typeof(Person));
            var options = EmployeeSearchService.LoadOptions(objectSpace);
            if (generation != _generation)
                return;

            model.Options = options;
        }
        catch (Exception ex)
        {
            model.StatusMessage = ex.Message;
            model.IsStatusError = true;
        }
        finally
        {
            if (generation == _generation)
                model.IsLoading = false;
        }
    }

    private async Task SearchAsync(EmployeeSearchSubmission submission)
    {
        var generation = ++_generation;
        var model = ComponentModel;
        if (model == null || _application == null)
            return;

        model.IsBusy = true;
        model.StatusMessage = null;
        model.IsStatusError = false;
        await Task.Yield();
        if (generation != _generation)
            return;

        try
        {
            using var objectSpace = _application.CreateObjectSpace(typeof(Person));
            var result = EmployeeSearchService.Search(objectSpace, submission.Criteria);
            if (generation != _generation)
                return;

            ShowResultsTab(result, submission.Chips);
        }
        catch (Exception ex)
        {
            model.StatusMessage = ex.Message;
            model.IsStatusError = true;
        }
        finally
        {
            if (generation == _generation)
                model.IsBusy = false;
        }
    }

    private void ShowResultsTab(EmployeeSearchResult result, System.Collections.Generic.IReadOnlyList<EmployeeSearchChip> chips)
    {
        if (_application == null)
            return;

        var existing = EmployeeSearchWindows.Find(_application, results: true);
        if (existing?.View is DetailView detail && detail.CurrentObject is EmployeeSearchHost host)
        {
            EmployeeSearchResultSlot.Set(host, result, chips);
            detail.GetItems<EmployeeSearchPropertyEditor>().FirstOrDefault()?.ApplyResult();
            detail.Caption = EmployeeSearchText.Get("ResultsTitle");
            EmployeeSearchWindows.Activate(_application, existing);
            return;
        }

        var objectSpace = _application.CreateObjectSpace(typeof(EmployeeSearchHost));
        var created = objectSpace.CreateObject<EmployeeSearchHost>();
        created.IsResults = true;
        EmployeeSearchResultSlot.Set(created, result, chips);
        var view = _application.CreateDetailView(objectSpace, created);
        view.Caption = EmployeeSearchText.Get("ResultsTitle");
        _application.ShowViewStrategy.ShowView(
            new ShowViewParameters(view) { TargetWindow = TargetWindow.NewWindow },
            new ShowViewSource(_application.MainWindow, null));
    }

    public void RequestColumnsTab()
    {
        _columnsRequest++;
        if (ComponentModel != null)
            ComponentModel.ColumnsTabRequest = _columnsRequest;
    }

    public void ReloadColumnsFromPeer() => _reloadColumns();

    private void RegisterColumnReload(Action action) =>
        _reloadColumns = action ?? (() => { });

    private void ConfigureColumns()
    {
        if (_application == null)
            return;

        var criteriaWindow = EmployeeSearchWindows.Find(_application, results: false);
        if (criteriaWindow != null)
            EmployeeSearchWindows.Activate(_application, criteriaWindow);

        var editor = (criteriaWindow?.View as DetailView)?.GetItems<EmployeeSearchPropertyEditor>().FirstOrDefault();
        editor?.RequestColumnsTab();
    }

    private void NotifyResultsColumnsChanged()
    {
        if (_application == null)
            return;

        var results = EmployeeSearchWindows.Find(_application, results: true);
        var editor = (results?.View as DetailView)?.GetItems<EmployeeSearchPropertyEditor>().FirstOrDefault();
        editor?.ReloadColumnsFromPeer();
    }

    private Task EditCriteria()
    {
        if (_application != null && CurrentObject is EmployeeSearchHost { IsResults: true })
        {
            var criteria = EmployeeSearchWindows.Find(_application, results: false);
            if (criteria != null)
                EmployeeSearchWindows.Activate(_application, criteria);
            return Task.CompletedTask;
        }

        if (ComponentModel != null)
            ComponentModel.ShowResults = false;
        return Task.CompletedTask;
    }

    private async Task RemoveChipFromCriteriaAsync(string key)
    {
        if (_application == null || string.IsNullOrEmpty(key))
            return;

        var criteria = EmployeeSearchWindows.Find(_application, results: false);
        if (criteria?.View is not DetailView detail)
            return;

        var editor = detail.GetItems<EmployeeSearchPropertyEditor>().FirstOrDefault();
        if (editor == null)
            return;

        await editor.RemoveChipAsync(key);
    }

    private void OpenDossier(Guid personId)
    {
        if (_application == null || personId == Guid.Empty)
            return;

        var detailView = PersonDossierOpenHelper.CreateDossierView(_application, personId);
        if (detailView == null)
            return;

        var window = _application.MainWindow;
        if (window == null)
            return;

        _application.ShowViewStrategy.ShowView(
            new ShowViewParameters(detailView) { TargetWindow = TargetWindow.Current },
            new ShowViewSource(window, null));
    }
}
