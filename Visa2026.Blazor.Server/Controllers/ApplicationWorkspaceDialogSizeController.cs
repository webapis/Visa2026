using System;
using DevExpress.ExpressApp;
using DevExpress.ExpressApp.Blazor.Templates;
using Visa2026.Module.BusinessObjects.ApplicationWorkspace;
using Visa2026.Module.BusinessObjects.PersonIntake;

namespace Visa2026.Blazor.Server.Controllers;

/// <summary>
/// Default size for the case dialog and person intake wizard; keeps the popup
/// resizable and movable (drag by header) like a normal XAF popup.
/// </summary>
public sealed class ApplicationWorkspaceDialogSizeController : WindowController
{
    private bool _defaultSizeApplied;

    public ApplicationWorkspaceDialogSizeController()
    {
        TargetWindowType = WindowType.Any;
    }

    protected override void OnActivated()
    {
        base.OnActivated();
        _defaultSizeApplied = false;
        Window.TemplateChanged += OnTemplateChanged;
        Frame.ViewChanged += OnViewChanged;
        ApplySize();
    }

    protected override void OnDeactivated()
    {
        Window.TemplateChanged -= OnTemplateChanged;
        Frame.ViewChanged -= OnViewChanged;
        _defaultSizeApplied = false;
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

        if (Window.Template is IPopupWindowTemplateMoveable moveable)
        {
            moveable.AllowDrag = true;
            moveable.AllowResize = true;
        }

        if (_defaultSizeApplied)
            return;

        if (Window.Template is not IPopupWindowTemplateSize size)
            return;

        size.MaxWidth = "100vw";
        size.Width = "60vw";
        size.MaxHeight = "100vh";
        size.Height = "90vh";
        _defaultSizeApplied = true;
    }
}
