using System.ComponentModel;
using DevExpress.Blazor;
using DevExpress.Data.Filtering;
using DevExpress.ExpressApp;
using DevExpress.ExpressApp.Blazor.Components.Models;
using DevExpress.ExpressApp.Blazor.Editors;
using DevExpress.ExpressApp.Blazor.Editors.Models;
using DevExpress.ExpressApp.Security;
using DevExpress.ExpressApp.SystemModule;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Visa2026.Blazor.Server.Components;
using Visa2026.Module;
using Visa2026.Module.BusinessObjects;
using Visa2026.Module.Services;

namespace Visa2026.Blazor.Server.Controllers;

/// <summary>
/// Employee travel / Family member travel: last travel on the person row,
/// External history as the detail tree, and + to record a country leave or arrival.
/// </summary>
public sealed class PersonTravelListViewController : ObjectViewController<ListView, Person>
{
    private const string ActiveKey = "PersonTravelList";
    private const string WrapCssClass = "visa-travel-wrap";
    private const int DepartmentWrapWidthPx = 160;
    private const int PositionWrapWidthPx = 180;
    private const int LastTravelWrapWidthPx = 280;
    private const int PassportWrapWidthPx = 120;
    private const int VisaWrapWidthPx = 120;
    private const int WorkPermitWrapWidthPx = 120;

    private readonly PersonTravelListHostModel host = new();
    private FilterController? filterController;
    private NewObjectViewController? newObjectController;
    private DeleteObjectsViewController? deleteController;
    private ListViewProcessCurrentObjectController? processController;
    private string selectedKey = PersonTravelListTab.All;
    private bool searchActive;
    private RenderFragment<GridToolbarTemplateContext>? previousToolbarTemplate;
    private bool templateCaptured;
    private Guid editorPersonId;
    private Guid editorTravelId;
    private EventHandler<ComponentInstanceCapturedEventArgs<IGrid>>? gridCapturedHandler;
    private Action<GridCustomizeElementEventArgs>? customizeElementHandler;
    private Action<GridCustomizeElementEventArgs>? previousCustomizeElement;

    public PersonTravelListViewController()
    {
        TargetViewId = PersonRosterListViewIds.EmployeesTravel + ";" + PersonRosterListViewIds.FamilyMembersTravel;
        TargetViewNesting = Nesting.Root;
    }

    protected override void OnActivated()
    {
        base.OnActivated();
        filterController = Frame.GetController<FilterController>();
        if (filterController?.FullTextFilterAction != null)
            filterController.FullTextFilterAction.Executing += OnSearchExecuting;

        newObjectController = Frame.GetController<NewObjectViewController>();
        deleteController = Frame.GetController<DeleteObjectsViewController>();
        processController = Frame.GetController<ListViewProcessCurrentObjectController>();
        HideRosterActions();

        host.Tabs.OnSelect = EventCallback.Factory.Create<string>(this, OnTabSelected);
        host.OnCancel = EventCallback.Factory.Create(this, CloseEditor);
        host.OnSave = EventCallback.Factory.Create<PersonTravelSaveRequest>(this, SaveEditor);
        host.AddCustoms = EventCallback.Factory.Create<string>(this, AddCustoms);
        host.RenameCustoms = EventCallback.Factory.Create<(string Previous, string Next)>(this, RenameCustoms);
        host.AddReason = EventCallback.Factory.Create<string>(this, AddReason);
        host.RenameReason = EventCallback.Factory.Create<(string Previous, string Next)>(this, RenameReason);
        host.OnDeleteCancel = EventCallback.Factory.Create(this, CloseDelete);
        host.OnDeleteConfirm = EventCallback.Factory.Create(this, ConfirmDelete);
        host.Hint = PersonTravelListTab.Hint(string.Equals(View?.Id, PersonRosterListViewIds.FamilyMembersTravel, StringComparison.Ordinal));
        ApplyTabCriteria();
        PublishTabs();
    }

    protected override void OnViewControlsCreated()
    {
        base.OnViewControlsCreated();
        ApplyPresentation();
        PublishTabs();
    }

    protected override void OnDeactivated()
    {
        if (filterController?.FullTextFilterAction != null)
            filterController.FullTextFilterAction.Executing -= OnSearchExecuting;

        RestoreActions();
        RestoreToolbar();
        RestoreGrid();
        CloseEditorState();
        CloseDeleteState();
        base.OnDeactivated();
    }

    private void HideRosterActions()
    {
        if (newObjectController?.NewObjectAction != null)
            newObjectController.NewObjectAction.Active[ActiveKey] = false;
        if (deleteController?.DeleteAction != null)
            deleteController.DeleteAction.Active[ActiveKey] = false;
        if (processController?.ProcessCurrentObjectAction != null)
            processController.ProcessCurrentObjectAction.Active[ActiveKey] = false;
    }

    private void RestoreActions()
    {
        newObjectController?.NewObjectAction?.Active.RemoveItem(ActiveKey);
        deleteController?.DeleteAction?.Active.RemoveItem(ActiveKey);
        processController?.ProcessCurrentObjectAction?.Active.RemoveItem(ActiveKey);
    }

    private void ApplyPresentation()
    {
        if (View?.Editor is not DxGridListEditor editorGrid)
            return;

        editorGrid.GridModel.TextWrapEnabled = true;
        editorGrid.GridModel.PageSize = 50;
        editorGrid.GridModel.PagerVisible = true;
        editorGrid.GridModel.DetailRowDisplayMode = GridDetailRowDisplayMode.Auto;
        editorGrid.GridModel.DetailExpandButtonDisplayMode = GridDetailExpandButtonDisplayMode.Auto;
        editorGrid.GridModel.AutoCollapseDetailRow = true;
        editorGrid.GridModel.DetailRowTemplate = context => builder =>
            RenderHistory(builder, context.DataItem as Person);

        foreach (var column in editorGrid.GridDataColumnModels)
        {
            if (IsWrapColumn(column.FieldName))
            {
                var width = WrapWidthPx(column.FieldName);
                column.Width = width + "px";
                column.MinWidth = width;
                if (string.Equals(column.FieldName, nameof(Person.AddressListLastTravel), StringComparison.Ordinal)
                    || string.Equals(column.FieldName, nameof(Person.AddressListPassport), StringComparison.Ordinal)
                    || string.Equals(column.FieldName, nameof(Person.AddressListVisa), StringComparison.Ordinal)
                    || string.Equals(column.FieldName, nameof(Person.AddressListWorkPermit), StringComparison.Ordinal))
                    column.AllowSort = false;
            }

            if (string.Equals(column.FieldName, nameof(Person.TravelListRecord), StringComparison.Ordinal))
            {
                column.AllowSort = false;
                column.Width = "90px";
                column.MinWidth = 90;
                column.CellDisplayTemplate = context => builder =>
                    RenderRecordCell(builder, context.DataItem as Person);
            }
        }

        WireWrapGrid(editorGrid);

        if (templateCaptured)
            return;

        previousToolbarTemplate = editorGrid.GridModel.ToolbarTemplate;
        templateCaptured = true;
        editorGrid.GridModel.ToolbarTemplate = _ => builder =>
        {
            builder.OpenComponent<PersonTravelListHost>(0);
            builder.AddAttribute(1, "Model", host);
            builder.CloseComponent();
        };
    }

    private void WireWrapGrid(DxGridListEditor editorGrid)
    {
        gridCapturedHandler ??= (_, e) => FitWrapColumns(e.ComponentInstance);
        editorGrid.GridModel.ComponentInstanceCaptured -= gridCapturedHandler;
        editorGrid.GridModel.ComponentInstanceCaptured += gridCapturedHandler;
        if (editorGrid.GridModel.ComponentInstance != null)
            FitWrapColumns(editorGrid.GridModel.ComponentInstance);

        if (customizeElementHandler != null)
            return;

        previousCustomizeElement = editorGrid.GridModel.CustomizeElement;
        customizeElementHandler = e =>
        {
            previousCustomizeElement?.Invoke(e);
            MarkWrapColumn(e);
            PersonLastTravelCellAppearance.Apply(e);
        };
        editorGrid.GridModel.CustomizeElement = customizeElementHandler;
    }

    private void RestoreGrid()
    {
        if (View?.Editor is not DxGridListEditor gridListEditor)
            return;

        if (gridCapturedHandler != null)
            gridListEditor.GridModel.ComponentInstanceCaptured -= gridCapturedHandler;
        if (customizeElementHandler != null)
            gridListEditor.GridModel.CustomizeElement = previousCustomizeElement;

        gridCapturedHandler = null;
        customizeElementHandler = null;
        previousCustomizeElement = null;
    }

    private static void FitWrapColumns(IGrid grid)
    {
        grid.BeginUpdate();
        try
        {
            grid.AutoFitColumnWidths();
            foreach (var column in grid.GetDataColumns())
            {
                if (!IsWrapColumn(column.FieldName))
                    continue;

                var width = WrapWidthPx(column.FieldName);
                column.Width = width + "px";
                column.MinWidth = width;
            }
        }
        finally
        {
            grid.EndUpdate();
        }
    }

    private static void MarkWrapColumn(GridCustomizeElementEventArgs e)
    {
        if (e.ElementType != GridElementType.DataCell && e.ElementType != GridElementType.HeaderCell)
            return;
        if (e.Column is not IGridDataColumn column || !IsWrapColumn(column.FieldName))
            return;

        e.CssClass = string.IsNullOrEmpty(e.CssClass) ? WrapCssClass : $"{e.CssClass} {WrapCssClass}";
    }

    private static bool IsWrapColumn(string? fieldName) =>
        string.Equals(fieldName, nameof(Person.AddressListProject), StringComparison.Ordinal)
        || string.Equals(fieldName, nameof(Person.AddressListPosition), StringComparison.Ordinal)
        || string.Equals(fieldName, nameof(Person.AddressListLastTravel), StringComparison.Ordinal)
        || string.Equals(fieldName, nameof(Person.AddressListPassport), StringComparison.Ordinal)
        || string.Equals(fieldName, nameof(Person.AddressListVisa), StringComparison.Ordinal)
        || string.Equals(fieldName, nameof(Person.AddressListWorkPermit), StringComparison.Ordinal);

    private static int WrapWidthPx(string? fieldName)
    {
        if (string.Equals(fieldName, nameof(Person.AddressListProject), StringComparison.Ordinal))
            return DepartmentWrapWidthPx;
        if (string.Equals(fieldName, nameof(Person.AddressListLastTravel), StringComparison.Ordinal))
            return LastTravelWrapWidthPx;
        if (string.Equals(fieldName, nameof(Person.AddressListPassport), StringComparison.Ordinal))
            return PassportWrapWidthPx;
        if (string.Equals(fieldName, nameof(Person.AddressListVisa), StringComparison.Ordinal))
            return VisaWrapWidthPx;
        if (string.Equals(fieldName, nameof(Person.AddressListWorkPermit), StringComparison.Ordinal))
            return WorkPermitWrapWidthPx;
        return PositionWrapWidthPx;
    }

    private void RestoreToolbar()
    {
        if (templateCaptured && View?.Editor is DxGridListEditor { GridModel: { } gridModel })
            gridModel.ToolbarTemplate = previousToolbarTemplate;
        previousToolbarTemplate = null;
        templateCaptured = false;
    }

    private void RenderRecordCell(RenderTreeBuilder builder, Person? person)
    {
        if (person == null || !CanRecordTravel())
        {
            builder.AddContent(0, string.Empty);
            return;
        }

        builder.OpenElement(1, "button");
        builder.AddAttribute(2, "type", "button");
        builder.AddAttribute(3, "class", "visa-addr1-plus no-loading-indicator");
        builder.AddAttribute(4, "title", "Record travel");
        builder.AddAttribute(5, "aria-label", "Record travel");
        builder.AddAttribute(6, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => OpenEditor(person)));
        builder.AddEventStopPropagationAttribute(7, "onclick", true);
        builder.AddContent(8, "+");
        builder.CloseElement();
    }

    private void RenderHistory(RenderTreeBuilder builder, Person? person)
    {
        if (person == null)
            return;

        var rows = PersonTravelHistoryQuery.Load(View?.ObjectSpace, person.ID);
        builder.OpenElement(0, "div");
        builder.AddAttribute(1, "class", "visa-travel-history");
        if (rows.Count == 0)
        {
            builder.OpenElement(2, "p");
            builder.AddAttribute(3, "class", "visa-travel-history__empty");
            builder.AddContent(4, "No country leave or arrival recorded yet.");
            builder.CloseElement();
            builder.CloseElement();
            return;
        }

        builder.OpenElement(5, "table");
        builder.AddAttribute(6, "class", "visa-travel-history__table");
        builder.OpenElement(7, "thead");
        builder.OpenElement(8, "tr");
        foreach (var caption in new[] { "", "Travel date", "Entry or leave", "Customs", "Reason" })
        {
            builder.OpenElement(9, "th");
            builder.AddContent(10, caption);
            builder.CloseElement();
        }
        builder.CloseElement();
        builder.CloseElement();
        builder.OpenElement(11, "tbody");
        var seq = 12;
        foreach (var row in rows)
        {
            builder.OpenElement(seq++, "tr");
            builder.OpenElement(seq++, "td");
            var travelId = row.Id;
            var personId = person.ID;
            if (CanRecordTravel())
            {
                builder.OpenElement(seq++, "button");
                builder.AddAttribute(seq++, "type", "button");
                builder.AddAttribute(seq++, "class", "visa-addr1-text no-loading-indicator");
                builder.AddAttribute(seq++, "title", "Edit travel");
                builder.AddAttribute(seq++, "aria-label", "Edit travel");
                builder.AddAttribute(seq++, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => OpenExisting(personId, travelId)));
                builder.AddEventStopPropagationAttribute(seq++, "onclick", true);
                builder.AddContent(seq++, "Edit");
                builder.CloseElement();
            }
            if (CanDeleteTravel())
            {
                builder.OpenElement(seq++, "button");
                builder.AddAttribute(seq++, "type", "button");
                builder.AddAttribute(seq++, "class", "visa-travel-history__delete no-loading-indicator");
                builder.AddAttribute(seq++, "title", "Delete travel");
                builder.AddAttribute(seq++, "aria-label", "Delete travel");
                builder.AddAttribute(seq++, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => AskDelete(personId, travelId)));
                builder.AddEventStopPropagationAttribute(seq++, "onclick", true);
                builder.AddContent(seq++, "Delete");
                builder.CloseElement();
            }
            builder.CloseElement();
            builder.OpenElement(seq++, "td");
            builder.AddContent(seq++, row.TravelDate.ToString("dd.MM.yyyy"));
            builder.CloseElement();
            builder.OpenElement(seq++, "td");
            builder.AddContent(seq++, row.Movement);
            builder.CloseElement();
            builder.OpenElement(seq++, "td");
            builder.AddContent(seq++, row.Customs);
            builder.CloseElement();
            builder.OpenElement(seq++, "td");
            builder.AddContent(seq++, row.Reason);
            builder.CloseElement();
            builder.CloseElement();
        }
        builder.CloseElement();
        builder.CloseElement();
        builder.CloseElement();
    }

    private void OpenEditor(Person person)
    {
        editorPersonId = person.ID;
        editorTravelId = Guid.Empty;
        host.EditorOpen = true;
        host.EditorTitle = "Record travel";
        host.PersonName = person.FullName ?? string.Empty;
        host.PersonalNumber = person.PersonalNumber ?? string.Empty;
        host.TravelDate = DateTime.Today;
        host.Movement = person.LastTravelMovement == MovementType.Exit ? MovementType.Entry : MovementType.Exit;
        host.Reason = null;
        host.CanEdit = CanRecordTravel();
        host.Error = null;
        host.CustomsSuggestions = LoadCustomsSuggestions();
        host.ReasonSuggestions = LoadReasonSuggestions();
        host.Customs = DefaultCustoms();
        host.NotifyChanged();
    }

    private void OpenExisting(Guid personId, Guid travelId)
    {
        if (View?.ObjectSpace == null)
            return;

        var person = View.ObjectSpace.GetObjectByKey<Person>(personId);
        var row = View.ObjectSpace.GetObjectByKey<TravelHistory>(travelId);
        if (person == null || row == null || row.Person?.ID != person.ID)
        {
            editorPersonId = personId;
            editorTravelId = Guid.Empty;
            host.EditorOpen = true;
            host.EditorTitle = "Edit travel";
            host.PersonName = person?.FullName ?? string.Empty;
            host.PersonalNumber = person?.PersonalNumber ?? string.Empty;
            host.CanEdit = false;
            host.Error = "This travel record is no longer on the list.";
            host.NotifyChanged();
            return;
        }

        editorPersonId = person.ID;
        editorTravelId = row.ID;
        host.EditorOpen = true;
        host.EditorTitle = "Edit travel";
        host.PersonName = person.FullName ?? string.Empty;
        host.PersonalNumber = person.PersonalNumber ?? string.Empty;
        host.TravelDate = row.TravelDate.Year > 1900 ? row.TravelDate.Date : DateTime.Today;
        host.Movement = row.MovementType is MovementType.Entry or MovementType.Exit
            ? row.MovementType.Value
            : MovementType.Exit;
        host.Reason = string.IsNullOrWhiteSpace(row.Notes) ? null : row.Notes.Trim();
        host.CanEdit = CanRecordTravel();
        host.Error = null;
        host.CustomsSuggestions = LoadCustomsSuggestions();
        host.ReasonSuggestions = LoadReasonSuggestions();
        var customs = PersonLastTravelSync.LookupName(row.CheckPoint);
        host.Customs = string.IsNullOrWhiteSpace(customs) ? DefaultCustoms() : customs;
        host.NotifyChanged();
    }

    private void CloseEditor()
    {
        CloseEditorState();
        host.NotifyChanged();
    }

    private void CloseEditorState()
    {
        editorPersonId = Guid.Empty;
        editorTravelId = Guid.Empty;
        host.EditorOpen = false;
        host.EditorTitle = "Record travel";
        host.Error = null;
    }

    private bool CanRecordTravel()
    {
        if (View?.ObjectSpace == null)
            return false;
        return SecuritySystem.IsGranted(new PermissionRequest(View.ObjectSpace, typeof(TravelHistory), SecurityOperations.Write))
            && SecuritySystem.IsGranted(new PermissionRequest(View.ObjectSpace, typeof(Person), SecurityOperations.Write));
    }

    private bool CanDeleteTravel()
    {
        if (View?.ObjectSpace == null)
            return false;
        return SecuritySystem.IsGranted(new PermissionRequest(View.ObjectSpace, typeof(TravelHistory), SecurityOperations.Delete))
            && SecuritySystem.IsGranted(new PermissionRequest(View.ObjectSpace, typeof(Person), SecurityOperations.Write));
    }

    private Guid deletePersonId;
    private Guid deleteTravelId;

    private void AskDelete(Guid personId, Guid travelId)
    {
        if (View?.ObjectSpace == null || !CanDeleteTravel())
            return;

        var person = View.ObjectSpace.GetObjectByKey<Person>(personId);
        var row = View.ObjectSpace.GetObjectByKey<TravelHistory>(travelId);
        if (person == null || row == null || row.Person?.ID != person.ID)
            return;

        deletePersonId = person.ID;
        deleteTravelId = row.ID;
        var date = row.TravelDate.Year > 1900 ? row.TravelDate.ToString("dd.MM.yyyy") : string.Empty;
        var movement = PersonLastTravelSync.MovementLabel(row.MovementType);
        host.DeleteOpen = true;
        host.DeleteError = null;
        host.DeleteSummary = string.Join(" · ", new[] { person.FullName, date, movement }.Where(part => !string.IsNullOrWhiteSpace(part)));
        host.NotifyChanged();
    }

    private void CloseDelete()
    {
        CloseDeleteState();
        host.NotifyChanged();
    }

    private void CloseDeleteState()
    {
        deletePersonId = Guid.Empty;
        deleteTravelId = Guid.Empty;
        host.DeleteOpen = false;
        host.DeleteError = null;
        host.DeleteSummary = string.Empty;
    }

    private void ConfirmDelete()
    {
        if (View?.ObjectSpace == null || deleteTravelId == Guid.Empty)
            return;

        if (!CanDeleteTravel())
        {
            host.DeleteError = "Your role cannot delete travel.";
            host.NotifyChanged();
            return;
        }

        try
        {
            var person = View.ObjectSpace.GetObjectByKey<Person>(deletePersonId);
            var row = View.ObjectSpace.GetObjectByKey<TravelHistory>(deleteTravelId);
            if (person == null || row == null || row.Person?.ID != person.ID)
            {
                host.DeleteError = "This travel record is no longer on the list.";
                host.NotifyChanged();
                return;
            }

            PersonLastTravelSync.Apply(person, excluding: row);
            View.ObjectSpace.Delete(row);
            View.ObjectSpace.CommitChanges();
            View.ObjectSpace.Refresh();
            CloseDelete();
            PublishTabs();
            View.CollectionSource?.Reload();
            host.NotifyChanged();
        }
        catch (Exception ex)
        {
            host.DeleteError = ex.Message;
            host.NotifyChanged();
        }
    }

    private async Task SaveEditor(PersonTravelSaveRequest request)
    {
        if (editorPersonId == Guid.Empty || View?.ObjectSpace == null)
            return;

        if (!CanRecordTravel())
        {
            host.Error = "Your role cannot record travel.";
            host.NotifyChanged();
            return;
        }

        await Task.Yield();

        try
        {
            var person = View.ObjectSpace.GetObjectByKey<Person>(editorPersonId);
            if (person == null)
            {
                host.Error = "This person is no longer on the list.";
                host.NotifyChanged();
                return;
            }

            var checkPoint = FindCheckPoint(request.Customs);
            var error = PersonTravelSaver.Validate(request.TravelDate, request.Movement, checkPoint, request.Reason);
            if (error != null)
            {
                host.Error = error;
                host.NotifyChanged();
                return;
            }

            if (editorTravelId != Guid.Empty)
            {
                var row = View.ObjectSpace.GetObjectByKey<TravelHistory>(editorTravelId);
                if (row == null || row.Person?.ID != person.ID)
                {
                    host.Error = "This travel record is no longer on the list.";
                    host.NotifyChanged();
                    return;
                }

                PersonTravelSaver.Update(View.ObjectSpace, row, request.TravelDate, request.Movement, checkPoint!, request.Reason);
            }
            else
            {
                PersonTravelSaver.Add(View.ObjectSpace, person, request.TravelDate, request.Movement, checkPoint!, request.Reason);
            }

            RememberReason(request.Reason);
            View.ObjectSpace.CommitChanges();
            View.ObjectSpace.Refresh();
            CloseEditorState();
            PublishTabs();
            host.NotifyChanged();
        }
        catch (Exception ex)
        {
            host.Error = ex.Message;
            host.NotifyChanged();
        }
    }

    private CheckPoint? FindCheckPoint(string? customs)
    {
        var text = CaseAddressAutocomplete.NormalizeDisplay(customs, 200);
        if (text.Length == 0 || View?.ObjectSpace == null)
            return null;

        var key = CaseAddressAutocomplete.FoldKey(text);
        using var catalog = CreateCatalogObjectSpace();
        var match = catalog.GetObjectsQuery<CheckPoint>()
            .AsEnumerable()
            .FirstOrDefault(point => CheckPointMatches(point, key));
        return match == null ? null : View.ObjectSpace.GetObjectByKey<CheckPoint>(match.ID);
    }

    private IReadOnlyList<CaseAddressAutocomplete.SavedEntry> LoadCustomsSuggestions()
    {
        try
        {
            using var objectSpace = CreateCatalogObjectSpace();
            return objectSpace.GetObjectsQuery<CheckPoint>()
                .AsEnumerable()
                .Select(point => PersonLastTravelSync.LookupName(point))
                .Where(name => !string.IsNullOrWhiteSpace(name))
                .Distinct(StringComparer.CurrentCultureIgnoreCase)
                .OrderBy(name => name, StringComparer.CurrentCultureIgnoreCase)
                .Select(name => new CaseAddressAutocomplete.SavedEntry(name, 1, DateTime.UtcNow))
                .ToList();
        }
        catch
        {
            return Array.Empty<CaseAddressAutocomplete.SavedEntry>();
        }
    }

    private string? DefaultCustoms()
    {
        try
        {
            using var objectSpace = CreateCatalogObjectSpace();
            var preferred = objectSpace.GetObjectsQuery<CheckPoint>().FirstOrDefault(point => point.IsDefault);
            if (preferred != null)
            {
                var name = PersonLastTravelSync.LookupName(preferred);
                if (!string.IsNullOrWhiteSpace(name))
                    return name;
            }
        }
        catch
        {
            // Fall through to the first suggestion.
        }

        return host.CustomsSuggestions.Count > 0 ? host.CustomsSuggestions[0].Text : null;
    }

    private void AddCustoms(string text)
    {
        try
        {
            var display = CaseAddressAutocomplete.NormalizeDisplay(text, 200);
            if (display.Length == 0)
                throw new InvalidOperationException("Enter a customs post.");

            using var objectSpace = CreateCatalogObjectSpace();
            var key = CaseAddressAutocomplete.FoldKey(display);
            var existing = objectSpace.GetObjectsQuery<CheckPoint>()
                .AsEnumerable()
                .FirstOrDefault(point => CheckPointMatches(point, key));
            if (existing == null)
            {
                var created = objectSpace.CreateObject<CheckPoint>();
                created.NameTm = display;
#pragma warning disable CS0618
                created.Name = display;
#pragma warning restore CS0618
                objectSpace.CommitChanges();
            }

            host.CustomsSuggestions = LoadCustomsSuggestions();
            host.Error = null;
            host.NotifyChanged();
        }
        catch (Exception ex)
        {
            host.Error = ex.Message;
            host.NotifyChanged();
            throw;
        }
    }

    private void RenameCustoms((string Previous, string Next) pair)
    {
        try
        {
            var next = CaseAddressAutocomplete.NormalizeDisplay(pair.Next, 200);
            if (next.Length == 0)
                throw new InvalidOperationException("Enter a customs post.");

            using var objectSpace = CreateCatalogObjectSpace();
            var fromKey = CaseAddressAutocomplete.FoldKey(pair.Previous);
            var source = objectSpace.GetObjectsQuery<CheckPoint>()
                .AsEnumerable()
                .FirstOrDefault(point => CheckPointMatches(point, fromKey));
            if (source == null)
                throw new InvalidOperationException("This customs post is no longer in the list.");

            var toKey = CaseAddressAutocomplete.FoldKey(next);
            var clash = objectSpace.GetObjectsQuery<CheckPoint>()
                .AsEnumerable()
                .Any(point => point.ID != source.ID && CheckPointMatches(point, toKey));
            if (clash)
                throw new InvalidOperationException("\u201c" + next + "\u201d already exists in this list. Close this dialog and search for it.");

            source.NameTm = next;
            source.LocalizationKey = null!;
#pragma warning disable CS0618
            source.Name = next;
#pragma warning restore CS0618
            objectSpace.CommitChanges();
            host.CustomsSuggestions = LoadCustomsSuggestions();
            host.Error = null;
            host.NotifyChanged();
        }
        catch (Exception ex)
        {
            host.Error = ex.Message;
            host.NotifyChanged();
            throw;
        }
    }

    private IReadOnlyList<CaseAddressAutocomplete.SavedEntry> LoadReasonSuggestions()
    {
        try
        {
            using var objectSpace = CreateCatalogObjectSpace();
            return CaseSavedAddress.List(objectSpace, ApplicationProfileSavedAddressField.TravelReason);
        }
        catch
        {
            return Array.Empty<CaseAddressAutocomplete.SavedEntry>();
        }
    }

    private void AddReason(string text)
    {
        try
        {
            using var objectSpace = CreateCatalogObjectSpace();
            var profile = FirstProfile(objectSpace);
            if (profile == null)
                throw new InvalidOperationException("No application profile is available to save this reason.");
            if (!CaseSavedAddress.TryAdd(objectSpace, profile, ApplicationProfileSavedAddressField.TravelReason, text, out var error))
                throw new InvalidOperationException(error ?? CaseSavedAddress.DuplicateError);
            objectSpace.CommitChanges();
            host.ReasonSuggestions = LoadReasonSuggestions();
            host.Error = null;
            host.NotifyChanged();
        }
        catch (Exception ex)
        {
            host.Error = ex.Message;
            host.NotifyChanged();
            throw;
        }
    }

    private void RenameReason((string Previous, string Next) pair)
    {
        try
        {
            using var objectSpace = CreateCatalogObjectSpace();
            var profile = FirstProfile(objectSpace);
            if (profile == null)
                throw new InvalidOperationException("No application profile is available to save this reason.");
            if (!CaseSavedAddress.TryRename(
                    objectSpace, profile, ApplicationProfileSavedAddressField.TravelReason, pair.Previous, pair.Next, out var error))
                throw new InvalidOperationException(error ?? CaseSavedAddress.DuplicateError);
            objectSpace.CommitChanges();
            host.ReasonSuggestions = LoadReasonSuggestions();
            host.Error = null;
            host.NotifyChanged();
        }
        catch (Exception ex)
        {
            host.Error = ex.Message;
            host.NotifyChanged();
            throw;
        }
    }

    private void RememberReason(string? value)
    {
        var text = CaseAddressAutocomplete.NormalizeDisplay(value, PersonTravelSaver.ReasonMaxLength);
        if (text.Length == 0)
            return;

        using var objectSpace = CreateCatalogObjectSpace();
        var profile = FirstProfile(objectSpace);
        if (profile == null)
            return;
        CaseSavedAddress.Remember(objectSpace, profile, ApplicationProfileSavedAddressField.TravelReason, text);
        if (objectSpace.IsModified)
            objectSpace.CommitChanges();
    }

    private IObjectSpace CreateCatalogObjectSpace()
    {
        var factory = Application?.ServiceProvider?.GetService<INonSecuredObjectSpaceFactory>();
        if (factory != null)
            return factory.CreateNonSecuredObjectSpace<ApplicationProfile>();
        return Application!.CreateObjectSpace(typeof(ApplicationProfile));
    }

    private static ApplicationProfile? FirstProfile(IObjectSpace objectSpace) =>
        objectSpace.GetObjectsQuery<ApplicationProfile>().OrderBy(profile => profile.Name).FirstOrDefault();

    private static bool CheckPointMatches(CheckPoint point, string foldedKey)
    {
        if (string.Equals(CaseAddressAutocomplete.FoldKey(PersonLastTravelSync.LookupName(point)), foldedKey, StringComparison.Ordinal))
            return true;
        if (string.Equals(CaseAddressAutocomplete.FoldKey(point.NameTm), foldedKey, StringComparison.Ordinal))
            return true;
#pragma warning disable CS0618
        return string.Equals(CaseAddressAutocomplete.FoldKey(point.Name), foldedKey, StringComparison.Ordinal);
#pragma warning restore CS0618
    }

    private void OnTabSelected(string key)
    {
        selectedKey = PersonTravelListTab.Normalize(key);
        searchActive = PersonTravelListTab.IsSearch(selectedKey);
        ApplyTabCriteria();
        PublishTabs();
        View?.CollectionSource?.Reload();
    }

    private void OnSearchExecuting(object sender, CancelEventArgs e)
    {
        selectedKey = PersonTravelListTab.Search;
        searchActive = true;
        ApplyTabCriteria();
        PublishTabs();
    }

    private void ApplyTabCriteria()
    {
        if (View?.CollectionSource == null)
            return;

        View.CollectionSource.Criteria.Remove(PersonTravelListTab.CriteriaKey);
        if (searchActive)
            return;

        var extra = PersonTravelListTab.CriteriaFor(selectedKey);
        if (!ReferenceEquals(extra, null))
            View.CollectionSource.Criteria[PersonTravelListTab.CriteriaKey] = extra;
    }

    private void PublishTabs()
    {
        host.Tabs.SelectedKey = selectedKey;
        var tabs = new List<PersonTravelListTab.TabInfo>
        {
            PersonTravelListTab.Describe(PersonTravelListTab.All, CountFor(PersonTravelListTab.All)),
            PersonTravelListTab.Describe(PersonTravelListTab.Abroad, CountFor(PersonTravelListTab.Abroad)),
            PersonTravelListTab.Describe(PersonTravelListTab.InCountry, CountFor(PersonTravelListTab.InCountry)),
        };
        if (searchActive)
            tabs.Add(PersonTravelListTab.Describe(PersonTravelListTab.Search, View?.CollectionSource?.GetCount() ?? 0));

        host.Tabs.Tabs = tabs;
        host.Tabs.NotifyChanged();
        host.NotifyChanged();
    }

    private int CountFor(string key)
    {
        if (View?.ObjectSpace == null)
            return 0;

        var role = string.Equals(View.Id, PersonRosterListViewIds.EmployeesTravel, StringComparison.Ordinal)
            ? PersonRosterListViewIds.EmployeesTravelCriteria
            : PersonRosterListViewIds.FamilyMembersTravelCriteria;
        var extra = PersonTravelListTab.CriteriaFor(key);
        var criteria = ReferenceEquals(extra, null)
            ? CriteriaOperator.Parse(role)
            : CriteriaOperator.And(CriteriaOperator.Parse(role), extra);
        return View.ObjectSpace.GetObjectsCount(typeof(Person), criteria);
    }
}