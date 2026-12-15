using System.Collections;
using System.Reflection;
using DevExpress.ExpressApp;
using DevExpress.ExpressApp.Editors;
using Visa2026.Module;
using Visa2026.Module.Services;
using Visa2026.Module.BusinessObjects;
using Visa2026.Module.BusinessObjects.ApplicationWorkspace;
using Visa2026.Module.BusinessObjects.PersonIntake;

namespace Visa2026.Module.Services.PersonIntake;

public static class PersonIntakeWizardOpenHelper
{
    public static DetailView? OpenNew(XafApplication application, PersonRecordRole role)
    {
        if (application == null)
            return null;

        var personSpace = application.CreateObjectSpace(typeof(Person));
        var person = personSpace.CreateObject<Person>();
        PersonRoleHelper.ApplyRole(person, role);
        if (role == PersonRecordRole.Employee)
            VisaFamilyMemberLinesHelper.ApplyEmployeeDefaultIfEmpty(person);

        return CreateHostView(application, personSpace, person, role);
    }

    public static DetailView? OpenExisting(XafApplication application, Person person, bool openedFromIncompleteList = false)
    {
        if (application == null || person == null)
            return null;

        var personSpace = application.CreateObjectSpace(typeof(Person));
        var loaded = personSpace.GetObject(person);
        if (loaded == null)
            return null;

        return CreateHostView(application, personSpace, loaded, loaded.PersonRole, openedFromIncompleteList);
    }

    /// <summary>Classic Person form for roles without Read on <see cref="PersonIntakeWizardHost"/>.</summary>
    public static DetailView? OpenNativeNew(XafApplication application, PersonRecordRole role)
    {
        if (application == null)
            return null;

        var personSpace = application.CreateObjectSpace(typeof(Person));
        var person = personSpace.CreateObject<Person>();
        PersonRoleHelper.ApplyRole(person, role);
        if (role == PersonRecordRole.Employee)
            VisaFamilyMemberLinesHelper.ApplyEmployeeDefaultIfEmpty(person);

        return application.CreateDetailView(personSpace, NativeDetailViewId(application, role), true, person);
    }

    public static DetailView? OpenNativeExisting(XafApplication application, Person person)
    {
        if (application == null || person == null)
            return null;

        var personSpace = application.CreateObjectSpace(typeof(Person));
        var loaded = personSpace.GetObject(person);
        if (loaded == null)
            return null;

        return application.CreateDetailView(personSpace, NativeDetailViewId(application, loaded.PersonRole), true, loaded);
    }

    private static string NativeDetailViewId(XafApplication application, PersonRecordRole role)
    {
        var id = role == PersonRecordRole.Employee ? PersonDetailViewIds.Employee : PersonDetailViewIds.FamilyMember;
        return PersonDetailViewModelHelper.CanUseDetailView(application, id) ? id : PersonDetailViewIds.Default;
    }

    private static DetailView CreateHostView(
        XafApplication application,
        IObjectSpace personSpace,
        Person person,
        PersonRecordRole role,
        bool openedFromIncompleteList = false)
    {
        var hostSpace = application.CreateObjectSpace(typeof(PersonIntakeWizardHost));
        var host = hostSpace.CreateObject<PersonIntakeWizardHost>();
        host.Person = person;
        host.PersonObjectSpace = personSpace;
        host.Role = role;
        host.PersonId = person.ID;
        host.OpenedFromIncompleteList = openedFromIncompleteList && person.IsDataIncomplete;

        var detailView = application.CreateDetailView(hostSpace, host);
        detailView.ViewEditMode = ViewEditMode.Edit;
        return detailView;
    }

    public static bool IsCustomWizard(View? view) =>
        string.Equals(view?.Id, PersonIntakeWizardViewIds.DetailView, StringComparison.Ordinal);

    /// <summary>
    /// Opens Person intake for a linked person. The case stays behind the dialog.
    /// Without Read on the intake host, the native person form opens in a dialog instead.
    /// </summary>
    public static bool TryShowExisting(XafApplication? application, Guid personId)
    {
        if (application == null || personId == Guid.Empty)
            return false;

        using var lookup = application.CreateObjectSpace(typeof(Person));
        var person = lookup.GetObjectByKey<Person>(personId);
        if (person == null)
            return false;

        var wizard = PersonIntakeWizardAccess.IsWizardEnabled(lookup)
            ? OpenExisting(application, person)
            : OpenNativeExisting(application, person);
        if (wizard == null)
            return false;

        if (IsCustomWizard(wizard))
        {
            Show(application, wizard);
            return true;
        }

        return ShowDialog(application, wizard);
    }

    /// <summary>
    /// Shows the custom Employee / Family member wizard in its own modal dialog.
    /// When the Case tab (or dialog) is already open, that frame is the ShowView source so
    /// XAF stacks a modal on top instead of replacing the Case view.
    /// </summary>
    public static void Show(XafApplication? application, DetailView? wizardView)
    {
        if (application?.ShowViewStrategy == null || wizardView == null)
            return;

        if (!ShowDialog(application, wizardView))
            wizardView.Dispose();
    }

    private static bool ShowDialog(XafApplication application, View view)
    {
        var source = ResolveDialogSource(application);
        if (source == null)
            return false;

        application.ShowViewStrategy!.ShowView(
            new ShowViewParameters(view)
            {
                TargetWindow = TargetWindow.NewModalWindow,
                NewWindowTarget = NewWindowTarget.Separate,
            },
            source);
        return true;
    }

    /// <summary>
    /// Prefer the open Case window (Tabbed MDI tab or dialog) as source so Person intake
    /// opens as a modal above it. Fall back to MainWindow when Case is not open.
    /// </summary>
    private static ShowViewSource? ResolveDialogSource(XafApplication application)
    {
        var caseWindow = FindOpenWindowByViewId(application, ApplicationWorkspaceViewIds.DetailView);
        if (caseWindow != null)
            return new ShowViewSource(caseWindow, null);

        if (application.MainWindow != null)
            return new ShowViewSource(application.MainWindow, null);

        return null;
    }

    private static Window? FindOpenWindowByViewId(XafApplication application, string viewId)
    {
        var strategy = application.ShowViewStrategy;
        if (strategy == null || string.IsNullOrEmpty(viewId))
            return null;

        var windows = strategy.GetType()
            .GetProperty("Windows", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
            ?.GetValue(strategy) as IEnumerable;
        if (windows == null)
            return null;

        foreach (var item in windows)
        {
            if (item is Window window
                && window.View != null
                && !window.View.IsDisposed
                && string.Equals(window.View.Id, viewId, StringComparison.Ordinal))
                return window;
        }

        return null;
    }
}