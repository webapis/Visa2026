using System;
using System.Threading.Tasks;
using DevExpress.Blazor;
using DevExpress.ExpressApp;
using DevExpress.ExpressApp.Blazor.Services;
using DevExpress.ExpressApp.Blazor.Templates;
using DevExpress.Utils.CommonDialogs.Internal;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Visa2026.Module.BusinessObjects.PersonIntake;
using Visa2026.Module.Services.PersonIntake;

namespace Visa2026.Blazor.Server.Controllers;

/// <summary>
/// The dialog X is not the ribbon Close button. Ask before that close throws away an edited person.
/// </summary>
public sealed class PersonIntakeWizardPopupCloseController : ViewController<DetailView>
{
    public PersonIntakeWizardPopupCloseController() =>
        TargetViewId = PersonIntakeWizardViewIds.DetailView;

    protected override void OnActivated()
    {
        base.OnActivated();
        if (Frame is Window window)
            window.TemplateChanged += Window_TemplateChanged;
        Attach();
    }

    protected override void OnViewControlsCreated()
    {
        base.OnViewControlsCreated();
        Attach();
    }

    protected override void OnDeactivated()
    {
        if (Frame is Window window)
            window.TemplateChanged -= Window_TemplateChanged;
        ClearModified();
        base.OnDeactivated();
    }

    private void Window_TemplateChanged(object? sender, EventArgs e)
    {
        Attach();
        _ = ReattachAfterOtherHandlersAsync();
    }

    private async Task ReattachAfterOtherHandlersAsync()
    {
        await Task.Yield();
        Attach();
    }

    private void Attach()
    {
        if (Frame?.Template is not IPopupWindowTemplateCloseable popup)
            return;

        popup.Closing = EventCallback.Factory.Create<PopupClosingEventArgs>(this, OnPopupClosing);
    }

    private async Task OnPopupClosing(PopupClosingEventArgs args)
    {
        var host = View?.CurrentObject as PersonIntakeWizardHost;
        if (host == null || host.AllowCloseWithoutPrompt || !host.HasUnsavedEdits)
        {
            args.Cancel = !TryCloseWindow();
            return;
        }

        var dialog = Application?.ServiceProvider?.GetService<IConfirmationDialogService>();
        if (dialog == null)
        {
            args.Cancel = true;
            return;
        }

        var result = await dialog.ConfirmationRequest(
            PersonIntakeText.Get("Leave.Body"),
            PersonIntakeText.Get("Leave.Title"),
            PersonIntakeText.Get("Leave.Leave"),
            ButtonRenderStyle.Danger,
            PersonIntakeText.Get("Leave.Stay"));

        if (result != DialogResult.Yes)
        {
            args.Cancel = true;
            return;
        }

        host.AllowCloseWithoutPrompt = true;
        host.HasUnsavedEdits = false;
        ClearModified();
        args.Cancel = !TryCloseWindow();
    }

    private bool TryCloseWindow() => Frame is Window window && window.Close();

    private void ClearModified()
    {
        if (Application?.ServiceProvider == null || View == null)
            return;

        Application.ServiceProvider
            .GetService<IUnsavedChangesConfirmationService>()
            ?.SetModified(View, false);
    }
}