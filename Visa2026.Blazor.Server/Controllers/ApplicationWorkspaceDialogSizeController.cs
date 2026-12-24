using System;
using DevExpress.ExpressApp;
using DevExpress.ExpressApp.Blazor.Templates;
using Visa2026.Module.BusinessObjects.ApplicationWorkspace;
using Visa2026.Module.BusinessObjects.PersonIntake;

namespace Visa2026.Blazor.Server.Controllers;

/// <summary>
/// Popup sizing for Person intake (and Case only if it is still opened as a dialog).
/// Case normally opens as a Tabbed MDI tab — no popup size applies then.
/// </summary>
public sealed class ApplicationWorkspaceDialogSizeController : WindowController
{
    public const string CaseDefaultWidth = "60vw";
    public const string CaseDefaultHeight = "90vh";
    public const string IntakeDefaultWidth = "min(72vw, calc(100vw - 1.25rem))";
    public const string IntakeDefaultHeight = "min(86vh, calc(100vh - 1.25rem))";
    public const string IntakeMinWidth = "min(28rem, calc(100vw - 1.25rem))";
    public const string IntakeMinHeight = "min(22rem, calc(100vh - 1.25rem))";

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

        // Tab-hosted Case has no popup template — nothing to size.
        if (Window.Template is not IPopupWindowTemplateSize size)
            return;

        if (Window.Template is IPopupWindowTemplateMoveable moveable)
        {
            moveable.AllowDrag = true;
            moveable.AllowResize = true;
        }

        if (_defaultSizeApplied)
            return;

        size.MaxWidth = "100vw";
        size.MaxHeight = "100vh";
        if (isIntake)
        {
            size.MinWidth = IntakeMinWidth;
            size.MinHeight = IntakeMinHeight;
            size.Width = IntakeDefaultWidth;
            size.Height = IntakeDefaultHeight;
        }
        else
        {
            // Fallback only if Case is still shown as a dialog.
            size.Width = CaseDefaultWidth;
            size.Height = CaseDefaultHeight;
        }

        _defaultSizeApplied = true;
    }
}