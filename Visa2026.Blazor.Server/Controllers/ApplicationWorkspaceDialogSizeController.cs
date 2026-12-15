using System;
using DevExpress.ExpressApp;
using DevExpress.ExpressApp.Blazor.Templates;
using Visa2026.Module.BusinessObjects.ApplicationWorkspace;
using Visa2026.Module.BusinessObjects.PersonIntake;

namespace Visa2026.Blazor.Server.Controllers;

/// <summary>
/// Default size for the case dialog and person intake wizard; keeps the popup
/// resizable and movable (drag by header) like a normal XAF popup.
/// Person intake is sized slightly smaller than Case so a second modal clearly
/// stacks on top when opened from the Case people list.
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
        var isCase = viewId == ApplicationWorkspaceViewIds.DetailView;
        var isIntake = viewId == PersonIntakeWizardViewIds.DetailView;
        if (!isCase && !isIntake)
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
        size.MaxHeight = "100vh";
        if (isIntake)
        {
            // Slightly inset vs Case (60vw x 90vh) so the Case chrome stays visible behind.
            size.Width = "72vw";
            size.Height = "86vh";
        }
        else
        {
            size.Width = "60vw";
            size.Height = "90vh";
        }

        _defaultSizeApplied = true;
    }
}