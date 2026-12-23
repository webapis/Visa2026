using System.ComponentModel;
using System.IO;
using DevExpress.Blazor;
using DevExpress.Data.Filtering;
using DevExpress.ExpressApp;
using DevExpress.ExpressApp.Blazor.Components.Models;
using DevExpress.ExpressApp.Blazor.Editors;
using DevExpress.ExpressApp.Blazor.Editors.Models;
using DevExpress.ExpressApp.Blazor.SystemModule;
using DevExpress.ExpressApp.Security;
using DevExpress.ExpressApp.SystemModule;
using DevExpress.Persistent.Base;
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
/// Employee addresses / Family member addresses: first column is Address 1.
/// Empty cells show +. Clicking + or the saved text opens the address autocomplete editor.
/// Save writes Person Intake Saved data Address 1 and leaves open cases unchanged.
/// </summary>
public sealed class PersonAddressListViewController : ObjectViewController<ListView, Person>
{
    private const string ActiveKey = "PersonAddressList";
    private const string WrapCssClass = "visa-travel-wrap";
    private const int Address1ColumnWidthPx = 260;
    private const int DepartmentWrapWidthPx = 160;
    private const int PositionWrapWidthPx = 180;
    private const int LastTravelWrapWidthPx = 280;
    private const int DocumentWrapWidthPx = 120;
    private const int ListPageSize = 50;
    private static readonly int[] ListPageSizeOptions = [50];

    private readonly PersonAddress1ListHostModel host = new();
    private FilterController? filterController;
    private NewObjectViewController? newObjectController;
    private DeleteObjectsViewController? deleteController;
    private ListViewProcessCurrentObjectController? processController;
    private string selectedKey = PersonAddressListTab.All;
    private bool searchActive;
    private RenderFragment<GridToolbarTemplateContext>? previousToolbarTemplate;
    private bool templateCaptured;
    private Guid editorPersonId;
    private EventHandler<ComponentInstanceCapturedEventArgs<IGrid>>? gridCapturedHandler;
    private Action<GridCustomizeElementEventArgs>? customizeElementHandler;
    private Action<GridCustomizeElementEventArgs>? previousCustomizeElement;
    private int loadingTicket;
    private DateTime loadingStartedUtc;

    public PersonAddressListViewController()
    {
        TargetViewId = PersonRosterListViewIds.EmployeesAddresses + ";" + PersonRosterListViewIds.FamilyMembersAddresses;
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
        ApplyPaging();

        host.Tabs.OnSelect = EventCallback.Factory.Create<string>(this, OnTabSelected);
        host.OnCancel = EventCallback.Factory.Create(this, CloseEditor);
        host.OnSave = EventCallback.Factory.Create<string?>(this, SaveEditor);
        host.AddSaved = EventCallback.Factory.Create<string>(this, AddSavedAddress);
        host.RenameSaved = EventCallback.Factory.Create<(string Previous, string Next)>(this, RenameSavedAddress);
        host.OnExport = EventCallback.Factory.Create(this, ExportExcelAsync);
        host.ExportLabel = PersonAddressAktivExport.ButtonLabel();
        host.ExportBusyLabel = PersonAddressAktivExport.BusyLabel();
        host.ExportBusy = false;
        host.ExportError = null;
        host.Hint = PersonAddressListTab.Hint(string.Equals(View?.Id, PersonRosterListViewIds.FamilyMembersAddresses, StringComparison.Ordinal));
        WireLoading();
        BeginLoading();
        ApplyTabCriteria();
        PublishTabs();
    }

    protected override void OnViewControlsCreated()
    {
        base.OnViewControlsCreated();
        ApplyPresentation();
        PrefetchRows();
        PublishTabs();
        _ = EndLoadingAsync();
    }

    protected override void OnDeactivated()
    {
        if (filterController?.FullTextFilterAction != null)
            filterController.FullTextFilterAction.Executing -= OnSearchExecuting;

        RestoreActions();
        RestoreToolbar();
        RestoreGrid();
        UnwireLoading();
        CloseEditorState();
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

    private void ApplyPaging()
    {
        if (View?.Model is not IModelListViewBlazor blazorModel)
            return;

        blazorModel.ShowAllRows = false;
        blazorModel.VirtualScrollingEnabled = false;
        blazorModel.PageSize = ListPageSize;
    }

    private void ApplyPresentation()
    {
        if (View?.Editor is not DxGridListEditor editorGrid)
            return;

        editorGrid.GridModel.TextWrapEnabled = true;
        editorGrid.GridModel.ShowAllRows = false;
        editorGrid.GridModel.VirtualScrollingEnabled = false;
        editorGrid.GridModel.PageSize = ListPageSize;
        editorGrid.GridModel.PagerVisible = true;
        editorGrid.GridModel.PageSizeSelectorVisible = true;
        editorGrid.GridModel.PageSizeSelectorAllRowsItemVisible = false;
        editorGrid.GridModel.PageSizeSelectorItems = ListPageSizeOptions;
        editorGrid.GridModel.SkeletonRowsEnabled = true;
        editorGrid.GridModel.CssClass = AppendCssClass(editorGrid.GridModel.CssClass, "visa-bulk-list");

        foreach (var column in editorGrid.GridDataColumnModels)
        {
            if (IsWrapColumn(column.FieldName))
            {
                var width = WrapWidthPx(column.FieldName);
                column.Width = width + "px";
                column.MinWidth = width;
                if (IsDocumentWrapColumn(column.FieldName)
                    || string.Equals(column.FieldName, nameof(Person.AddressListLastTravel), StringComparison.Ordinal))
                    column.AllowSort = false;
                continue;
            }

            if (!string.Equals(column.FieldName, nameof(Person.Address1Text), StringComparison.Ordinal))
                continue;

            column.AllowSort = true;
            column.Width = Address1ColumnWidthPx + "px";
            column.MinWidth = Address1ColumnWidthPx;
            column.CellDisplayTemplate = context => builder =>
                RenderAddress1Cell(builder, context.DataItem as Person);
        }

        WireWrapGrid(editorGrid);

        if (templateCaptured)
            return;

        previousToolbarTemplate = editorGrid.GridModel.ToolbarTemplate;
        templateCaptured = true;
        editorGrid.GridModel.ToolbarTemplate = _ => builder =>
        {
            builder.OpenComponent<PersonAddress1ListHost>(0);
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

    private static string AppendCssClass(string? existing, string cssClass)
    {
        if (string.IsNullOrWhiteSpace(existing))
            return cssClass;
        if (existing.Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Any(part => string.Equals(part, cssClass, StringComparison.Ordinal)))
            return existing;
        return existing + " " + cssClass;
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
        || IsDocumentWrapColumn(fieldName);

    private static bool IsDocumentWrapColumn(string? fieldName) =>
        string.Equals(fieldName, nameof(Person.AddressListPassport), StringComparison.Ordinal)
        || string.Equals(fieldName, nameof(Person.AddressListVisa), StringComparison.Ordinal)
        || string.Equals(fieldName, nameof(Person.AddressListWorkPermit), StringComparison.Ordinal);

    private static int WrapWidthPx(string? fieldName)
    {
        if (string.Equals(fieldName, nameof(Person.AddressListProject), StringComparison.Ordinal))
            return DepartmentWrapWidthPx;
        if (string.Equals(fieldName, nameof(Person.AddressListPosition), StringComparison.Ordinal))
            return PositionWrapWidthPx;
        if (string.Equals(fieldName, nameof(Person.AddressListLastTravel), StringComparison.Ordinal))
            return LastTravelWrapWidthPx;
        return DocumentWrapWidthPx;
    }

    private void RestoreToolbar()
    {
        if (templateCaptured && View?.Editor is DxGridListEditor { GridModel: { } gridModel })
            gridModel.ToolbarTemplate = previousToolbarTemplate;
        previousToolbarTemplate = null;
        templateCaptured = false;
    }

    private void RenderAddress1Cell(RenderTreeBuilder builder, Person? person)
    {
        if (person == null)
            return;

        var text = PersonAddress1Saver.Normalize(person.Address1Text);
        var canEdit = CanChangeAddress1();
        if (string.IsNullOrEmpty(text))
        {
            if (!canEdit)
            {
                builder.AddContent(0, string.Empty);
                return;
            }

            builder.OpenElement(1, "button");
            builder.AddAttribute(2, "type", "button");
            builder.AddAttribute(3, "class", "visa-addr1-plus no-loading-indicator");
            builder.AddAttribute(4, "title", PersonBulkListUi.SetAddress1());
            builder.AddAttribute(5, "aria-label", PersonBulkListUi.SetAddress1());
            builder.AddAttribute(6, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => OpenEditor(person)));
            builder.AddEventStopPropagationAttribute(7, "onclick", true);
            builder.AddContent(8, "+");
            builder.CloseElement();
            return;
        }

        builder.OpenElement(9, "button");
        builder.AddAttribute(10, "type", "button");
        builder.AddAttribute(11, "class", "visa-addr1-text no-loading-indicator");
        builder.AddAttribute(12, "title", canEdit ? PersonBulkListUi.ChangeAddress1() : text);
        builder.AddAttribute(13, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => OpenEditor(person)));
        builder.AddEventStopPropagationAttribute(14, "onclick", true);
        builder.AddContent(15, text);
        builder.CloseElement();
    }

    private void OpenEditor(Person person)
    {
        editorPersonId = person.ID;
        host.EditorOpen = true;
        host.PersonName = person.FullName ?? string.Empty;
        host.PersonalNumber = person.PersonalNumber ?? string.Empty;
        host.Address1 = person.Address1Text;
        host.CanEdit = CanChangeAddress1();
        host.Error = null;
        host.Suggestions = LoadSuggestions();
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
        host.EditorOpen = false;
        host.Error = null;
    }

    /// <summary>
    /// ListViews stay read-only, so View.AllowEdit is false. Address 1 still saves when the role can write Person.
    /// </summary>
    private bool CanChangeAddress1()
    {
        if (View?.ObjectSpace == null)
            return false;
        return SecuritySystem.IsGranted(new PermissionRequest(View.ObjectSpace, typeof(Person), SecurityOperations.Write));
    }

    private async Task SaveEditor(string? value)
    {
        if (editorPersonId == Guid.Empty || View?.ObjectSpace == null)
            return;

        if (!CanChangeAddress1())
        {
            host.Error = PersonBulkListUi.CannotChangeAddress();
            host.NotifyChanged();
            return;
        }

        await Task.Yield();

        try
        {
            var person = View.ObjectSpace.GetObjectByKey<Person>(editorPersonId);
            if (person == null)
            {
                host.Error = PersonBulkListUi.PersonGone();
                host.NotifyChanged();
                return;
            }

            PersonAddress1Saver.Apply(person, value);
            RememberAddress(value);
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

    private void AddSavedAddress(string text)
    {
        try
        {
            using var objectSpace = CreateCatalogObjectSpace();
            var profile = FirstProfile(objectSpace);
            if (profile == null)
                throw new InvalidOperationException(PersonBulkListUi.NoProfileForAddress());
            if (!CaseSavedAddress.TryAdd(objectSpace, profile, ApplicationProfileSavedAddressField.Address1, text, out var error))
                throw new InvalidOperationException(error ?? CaseSavedAddress.DuplicateError);
            objectSpace.CommitChanges();
            host.Suggestions = LoadSuggestions();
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

    private void RenameSavedAddress((string Previous, string Next) pair)
    {
        try
        {
            using var objectSpace = CreateCatalogObjectSpace();
            var profile = FirstProfile(objectSpace);
            if (profile == null)
                throw new InvalidOperationException(PersonBulkListUi.NoProfileForAddress());
            if (!CaseSavedAddress.TryRename(
                    objectSpace, profile, ApplicationProfileSavedAddressField.Address1, pair.Previous, pair.Next, out var error))
                throw new InvalidOperationException(error ?? CaseSavedAddress.DuplicateError);
            objectSpace.CommitChanges();
            host.Suggestions = LoadSuggestions();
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

    private void RememberAddress(string? value)
    {
        var text = PersonAddress1Saver.Normalize(value);
        if (text.Length == 0)
            return;

        using var objectSpace = CreateCatalogObjectSpace();
        var profile = FirstProfile(objectSpace);
        if (profile == null)
            return;
        CaseSavedAddress.Remember(objectSpace, profile, ApplicationProfileSavedAddressField.Address1, text);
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

    private IReadOnlyList<CaseAddressAutocomplete.SavedEntry> LoadSuggestions()
    {
        try
        {
            using var objectSpace = CreateCatalogObjectSpace();
            return CaseSavedAddress.List(objectSpace, ApplicationProfileSavedAddressField.Address1);
        }
        catch
        {
            return Array.Empty<CaseAddressAutocomplete.SavedEntry>();
        }
    }

    private async Task ExportExcelAsync()
    {
        if (host.ExportBusy || View?.ObjectSpace == null)
            return;

        host.ExportBusy = true;
        host.ExportError = null;
        host.NotifyChanged();
        await Task.Yield();
        try
        {
            var bytes = PersonAddressAktivExport.BuildBoth(
                LoadPeopleForExport(familyMembers: false),
                LoadPeopleForExport(familyMembers: true));
            var downloader = Application?.ServiceProvider?.GetService<IFileDownloader>();
            if (downloader == null)
                throw new InvalidOperationException(PersonBulkListUi.ExcelDownloadUnavailable());

            await using var stream = new MemoryStream(bytes, writable: false);
            await downloader.DownloadAsync(PersonAddressAktivExport.FileName(), stream, PersonAddressAktivExport.ContentType);
        }
        catch (Exception ex)
        {
            host.ExportError = ex.Message;
        }
        finally
        {
            host.ExportBusy = false;
            host.NotifyChanged();
        }
    }

    private IReadOnlyList<Person> LoadPeopleForExport(bool familyMembers)
    {
        if (View?.ObjectSpace == null)
            return Array.Empty<Person>();

        var criteria = ExportCriteria(familyMembers);
        var loaded = View.ObjectSpace.GetObjects<Person>(criteria);

        IEnumerable<Person> people = loaded;
        if (View.Editor is DxGridListEditor { GridModel.ComponentInstance: { } grid })
        {
            var gridCriteria = grid.GetFilterCriteria();
            if (!ReferenceEquals(gridCriteria, null))
            {
                people = people.Where(person =>
                    View.ObjectSpace.IsObjectFitForCriteria(person, gridCriteria) ?? false);
            }

            var search = grid.SearchText?.Trim();
            if (!string.IsNullOrEmpty(search))
                people = people.Where(person => MatchesGridSearch(person, search));
        }

        var fullText = (filterController?.FullTextFilterAction?.Value as string)?.Trim();
        if (searchActive && !string.IsNullOrEmpty(fullText))
            people = people.Where(person => MatchesGridSearch(person, fullText));

        return people.ToList();
    }

    private CriteriaOperator ExportCriteria(bool familyMembers)
    {
        var parts = new List<CriteriaOperator>
        {
            CriteriaOperator.Parse(familyMembers
                ? PersonRosterListViewIds.FamilyMembersAddressesCriteria
                : PersonRosterListViewIds.EmployeesAddressesCriteria),
        };

        if (!searchActive)
        {
            var tab = PersonAddressListTab.CriteriaFor(selectedKey);
            if (!ReferenceEquals(tab, null))
                parts.Add(tab);
        }

        return CriteriaOperator.And(parts);
    }

    private static bool MatchesGridSearch(Person person, string search)
    {
        foreach (var value in SearchValues(person))
        {
            if (!string.IsNullOrEmpty(value)
                && value.Contains(search, StringComparison.CurrentCultureIgnoreCase))
                return true;
        }

        return false;
    }

    private static IEnumerable<string> SearchValues(Person person)
    {
        yield return person.FullName ?? string.Empty;
        yield return person.PersonalNumber ?? string.Empty;
        yield return person.AddressListProject;
        yield return person.AddressListFirmasi;
        yield return person.AddressListPassport;
        yield return person.AddressListPassportNumber;
        yield return person.AddressListPassportEnd;
        yield return person.AddressListPosition;
        yield return person.AddressListWorkPermit;
        yield return person.AddressListWorkPermitEnd;
        yield return person.AddressListVisa;
        yield return person.AddressListVisaNumber;
        yield return person.AddressListVisaEnd;
        yield return person.AddressListLastTravel;
        yield return person.Address1Text ?? string.Empty;
    }

    private void OnTabSelected(string key)
    {
        selectedKey = PersonAddressListTab.Normalize(key);
        searchActive = PersonAddressListTab.IsSearch(selectedKey);
        ApplyTabCriteria();
        PublishTabs();
        BeginLoading();
        View?.CollectionSource?.Reload();
    }

    private void OnSearchExecuting(object sender, CancelEventArgs e)
    {
        selectedKey = PersonAddressListTab.Search;
        searchActive = true;
        ApplyTabCriteria();
        PublishTabs();
        BeginLoading();
    }

    private void WireLoading()
    {
        if (View?.CollectionSource == null)
            return;

        View.CollectionSource.CollectionReloading -= OnCollectionReloading;
        View.CollectionSource.CollectionReloaded -= OnCollectionReloaded;
        View.CollectionSource.CollectionReloading += OnCollectionReloading;
        View.CollectionSource.CollectionReloaded += OnCollectionReloaded;
    }

    private void UnwireLoading()
    {
        loadingTicket++;
        if (View?.CollectionSource == null)
            return;

        View.CollectionSource.CollectionReloading -= OnCollectionReloading;
        View.CollectionSource.CollectionReloaded -= OnCollectionReloaded;
        host.ListLoading = false;
    }

    private void OnCollectionReloading(object? sender, EventArgs e) => BeginLoading();

    private void OnCollectionReloaded(object? sender, EventArgs e)
    {
        PrefetchRows();
        _ = EndLoadingAsync();
    }

    private void PrefetchRows() =>
        PersonBulkListPrefetch.Load(View?.ObjectSpace, View?.CollectionSource?.List);

    private void BeginLoading()
    {
        loadingTicket++;
        loadingStartedUtc = DateTime.UtcNow;
        host.ListLoading = true;
        host.ListLoadingLabel = PersonBulkListUi.LoadingLabel();
        host.NotifyChanged();
    }

    private async Task EndLoadingAsync()
    {
        var ticket = loadingTicket;
        var elapsed = (int)(DateTime.UtcNow - loadingStartedUtc).TotalMilliseconds;
        if (elapsed < 450)
            await Task.Delay(450 - elapsed);
        if (ticket != loadingTicket)
            return;

        host.ListLoading = false;
        host.NotifyChanged();
    }

    private void ApplyTabCriteria()
    {
        if (View?.CollectionSource == null)
            return;

        View.CollectionSource.Criteria.Remove(PersonAddressListTab.CriteriaKey);
        if (searchActive)
            return;

        var extra = PersonAddressListTab.CriteriaFor(selectedKey);
        if (!ReferenceEquals(extra, null))
            View.CollectionSource.Criteria[PersonAddressListTab.CriteriaKey] = extra;
    }

    private void PublishTabs()
    {
        host.Tabs.SelectedKey = selectedKey;
        var tabs = new List<PersonAddressListTab.TabInfo>
        {
            PersonAddressListTab.Describe(PersonAddressListTab.All, CountFor(PersonAddressListTab.All)),
            PersonAddressListTab.Describe(PersonAddressListTab.Empty, CountFor(PersonAddressListTab.Empty)),
            PersonAddressListTab.Describe(PersonAddressListTab.Filled, CountFor(PersonAddressListTab.Filled)),
        };
        if (searchActive)
            tabs.Add(PersonAddressListTab.Describe(PersonAddressListTab.Search, View?.CollectionSource?.GetCount() ?? 0));

        host.Tabs.Tabs = tabs;
        host.Tabs.NotifyChanged();
        host.NotifyChanged();
    }

    private int CountFor(string key)
    {
        if (View?.ObjectSpace == null)
            return 0;

        var role = string.Equals(View.Id, PersonRosterListViewIds.EmployeesAddresses, StringComparison.Ordinal)
            ? PersonRosterListViewIds.EmployeesAddressesCriteria
            : PersonRosterListViewIds.FamilyMembersAddressesCriteria;
        var extra = PersonAddressListTab.CriteriaFor(key);
        var criteria = ReferenceEquals(extra, null)
            ? CriteriaOperator.Parse(role)
            : CriteriaOperator.And(CriteriaOperator.Parse(role), extra);
        return View.ObjectSpace.GetObjectsCount(typeof(Person), criteria);
    }
}