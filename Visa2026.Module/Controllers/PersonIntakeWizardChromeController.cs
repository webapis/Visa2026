using DevExpress.ExpressApp;
using DevExpress.ExpressApp.Editors;
using DevExpress.ExpressApp.SystemModule;
using Visa2026.Module.BusinessObjects.PersonIntake;

namespace Visa2026.Module.Controllers;

/// <summary>
/// The intake wizard owns save. Hide the standard XAF Modifications toolbar, same as the Application Profile wizard.
/// </summary>
public sealed class PersonIntakeWizardChromeController : ViewController
{
    private const string Reason = "PersonIntakeWizard";

    protected override void OnActivated()
    {
        base.OnActivated();
        HideCrudChrome();
    }

    protected override void OnViewControlsCreated()
    {
        base.OnViewControlsCreated();
        HideCrudChrome();
    }

    private void HideCrudChrome()
    {
        if (View is not DetailView detailView || detailView.Id != PersonIntakeWizardViewIds.DetailView)
            return;

        // Custom wizard, same as the case workspace. The native popup must not take the fields.
        detailView.ViewEditMode = ViewEditMode.Edit;
        detailView.AllowEdit.SetItemValue(Reason, false);
        detailView.AllowDelete.SetItemValue(Reason, false);
        detailView.AllowNew.SetItemValue(Reason, false);

        var modifications = Frame.GetController<ModificationsController>();
        if (modifications != null)
        {
            modifications.SaveAction.Active.SetItemValue(Reason, false);
            modifications.SaveAndCloseAction.Active.SetItemValue(Reason, false);
            modifications.SaveAndNewAction.Active.SetItemValue(Reason, false);
        }

        Frame.GetController<DeleteObjectsViewController>()?
            .DeleteAction.Active.SetItemValue(Reason, false);

        var dialog = Frame.GetController<DialogController>();
        if (dialog != null)
        {
            dialog.SaveOnAccept = false;
            dialog.AcceptAction.Shortcut = string.Empty;
            dialog.CancelAction.Shortcut = string.Empty;
            dialog.AcceptAction.Active.SetItemValue(Reason, false);
            dialog.CancelAction.Active.SetItemValue(Reason, false);
        }
    }
}
