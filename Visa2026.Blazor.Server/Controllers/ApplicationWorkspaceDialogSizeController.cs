using System;
using DevExpress.ExpressApp;
using DevExpress.ExpressApp.Blazor.Templates;
using Visa2026.Module.BusinessObjects.ApplicationWorkspace;
using Visa2026.Module.BusinessObjects.PersonIntake;

namespace Visa2026.Blazor.Server.Controllers;

/// <summary>
/// Sizes the case dialog and the person intake wizard dialog to the viewport.
/// </summary>
public sealed class ApplicationWorkspaceDialogSizeController : WindowController
{
    public ApplicationWorkspaceDialogSizeController()
    {
        TargetWindowType = WindowType.Any;
    }

    protected override void OnActivated()
    {
        base.OnActivated();
        Window.TemplateChanged += OnTemplateChanged;
        Frame.ViewChanged += OnViewChanged;
        ApplySize();
    }

    protected override void OnDeactivated()
    {
        Window.TemplateChanged -= OnTemplateChanged;
        Frame.ViewChanged -= OnViewChanged;
        base.OnDeactivated();
    }

    private void OnTemplateChanged(object? sender, EventArgs e) => ApplySize();

    private void OnViewChanged(object? sender, ViewChangedEventArgs e) => ApplySize();

    private void ApplySize()
    {
        var viewId = Window.View?.Id;
        if (viewId != ApplicationWorkspaceViewIds.DetailView
            && viewId != PersonIntakeWizardViewIds.DetailView)
            return;

        if (Window.Template is not IPopupWindowTemplateSize size)
            return;

        size.MaxWidth = "100vw";
        size.Width = "96vw";
        size.MaxHeight = "100vh";
        size.Height = "92vh";
    }
}
