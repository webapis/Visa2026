using System;
using DevExpress.Blazor;
using DevExpress.ExpressApp;
using DevExpress.ExpressApp.Blazor.Components.Models;
using DevExpress.ExpressApp.Blazor.Services;
using DevExpress.ExpressApp.Blazor.Templates;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Visa2026.Blazor.Server.Editors;
using Visa2026.Module.BusinessObjects.ApplicationWorkspace;
using Visa2026.Module.BusinessObjects.PersonIntake;
using Visa2026.Module.Localization;

namespace Visa2026.Blazor.Server.Controllers;

/// <summary>
/// Default size for the case dialog and person intake wizard; keeps the popup
/// resizable and movable (drag by header) like a normal XAF popup.
/// Case dialog also gets document-preview style maximize / minimize / restore
/// controls to the left of the native close button.
/// Person intake is sized slightly smaller than Case so a second modal clearly
/// stacks on top when opened from the Case people list.
/// </summary>
public sealed class ApplicationWorkspaceDialogSizeController : WindowController
{
    public const string CaseDefaultWidth = "60vw";
    public const string CaseDefaultHeight = "90vh";
    public const string IntakeDefaultWidth = "72vw";
    public const string IntakeDefaultHeight = "86vh";

    private const string CasePopupCssBase = "xafPopup visa-case-workspace-popup";

    private bool _defaultSizeApplied;
    private readonly DocumentPreviewPopupWindowState _caseWindowState = new();

    public ApplicationWorkspaceDialogSizeController()
    {
        TargetWindowType = WindowType.Any;
    }

    protected override void OnActivated()
    {
        base.OnActivated();
        _defaultSizeApplied = false;
        _caseWindowState.Reset();
        _caseWindowState.ApplyManualResize(CaseDefaultWidth, CaseDefaultHeight);
        Window.TemplateChanged += OnTemplateChanged;
        Frame.ViewChanged += OnViewChanged;
        ApplySize();
    }

    protected override void OnDeactivated()
    {
        Window.TemplateChanged -= OnTemplateChanged;
        Frame.ViewChanged -= OnViewChanged;
        _defaultSizeApplied = false;
        _caseWindowState.Reset();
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

        if (isCase)
        {
            ApplyCaseWindowState();
            return;
        }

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
        // Slightly inset vs Case (60vw x 90vh) so the Case chrome stays visible behind.
        size.Width = IntakeDefaultWidth;
        size.Height = IntakeDefaultHeight;
        _defaultSizeApplied = true;
    }

    private void ApplyCaseWindowState()
    {
        if (Window.Template is not IPopupWindowTemplate popupTemplate)
            return;

        var popup = popupTemplate.Popup;
        var size = (IPopupWindowTemplateSize)Window.Template;
        var moveable = (IPopupWindowTemplateMoveable)Window.Template;

        size.MaxWidth = "100vw";
        size.MaxHeight = "100vh";
        size.MinWidth = _caseWindowState.IsMinimized ? DocumentPreviewPopupWindowState.MinimizedWidth : "480px";
        size.MinHeight = _caseWindowState.IsMinimized ? DocumentPreviewPopupWindowState.MinimizedHeight : "360px";
        size.Width = _caseWindowState.Width;
        size.Height = _caseWindowState.Height;

        moveable.AllowDrag = true;
        moveable.AllowResize = _caseWindowState.AllowResize;

        popup.Width = _caseWindowState.Width;
        popup.Height = _caseWindowState.Height;
        popup.MaxWidth = "100vw";
        popup.MaxHeight = "100vh";
        popup.MinWidth = size.MinWidth;
        popup.MinHeight = size.MinHeight;
        popup.AllowDrag = true;
        popup.AllowResize = _caseWindowState.AllowResize;
        popup.VerticalAlignment = _caseWindowState.VerticalAlignment;
        popup.HorizontalAlignment = _caseWindowState.HorizontalAlignment;
        popup.CssClass = BuildCasePopupCssClass();
        popup.ShowCloseButton = true;
        popup.ResizeStarted = EventCallback.Factory.Create<PopupResizeStartedEventArgs>(this, OnCaseResizeStarted);
        popup.ResizeCompleted = EventCallback.Factory.Create<PopupResizeCompletedEventArgs>(this, OnCaseResizeCompleted);

        AttachCaseHeaderChrome(popup);
        _defaultSizeApplied = true;
    }

    private string BuildCasePopupCssClass()
    {
        if (_caseWindowState.IsMinimized)
            return CasePopupCssBase + " visa-case-workspace-popup--minimized";
        if (_caseWindowState.IsMaximized)
            return CasePopupCssBase + " visa-case-workspace-popup--maximized";
        return CasePopupCssBase;
    }

    private void AttachCaseHeaderChrome(DxPopupModel popup)
    {
        if (Window.Template is not IWindowCaption windowCaption)
            return;

        var captionTemplate = Window.Template as PopupWindowTemplateBase;
        var isMinimized = _caseWindowState.IsMinimized;
        var isMaximized = _caseWindowState.IsMaximized;
        var controlsLabel = Msg("ApplicationDocumentPreview.Window.Controls");
        var minimizeLabel = Msg("ApplicationDocumentPreview.Window.Minimize");
        var maximizeLabel = Msg("ApplicationDocumentPreview.Window.Maximize");
        var restoreLabel = Msg("ApplicationDocumentPreview.Window.Restore");

        popup.HeaderContentTemplate = _ => builder =>
        {
            builder.OpenElement(0, "div");
            builder.AddAttribute(1, "class", "visa-case-popup-header");

            builder.OpenElement(2, "div");
            builder.AddAttribute(3, "class", "visa-case-popup-header__caption");
            builder.OpenComponent<ViewCaptionComponent>(4);
            builder.AddAttribute(5, nameof(ViewCaptionComponent.WindowCaption), windowCaption);
            builder.AddAttribute(6, nameof(ViewCaptionComponent.UpdatePageTitle), false);
            if (captionTemplate != null)
            {
                builder.AddAttribute(7, nameof(ViewCaptionComponent.ViewCaptionLabelId), captionTemplate.ViewCaptionLabelId);
                builder.AddAttribute(8, nameof(ViewCaptionComponent.ObjectCaptionLabelId), captionTemplate.ObjectCaptionLabelId);
            }
            builder.CloseComponent();
            builder.CloseElement();

            builder.OpenElement(9, "div");
            builder.AddAttribute(10, "class", "visa-case-popup-header__chrome");
            builder.OpenComponent<DocumentPreviewPopupWindowButtons>(11);
            builder.AddAttribute(12, nameof(DocumentPreviewPopupWindowButtons.IsMinimized), isMinimized);
            builder.AddAttribute(13, nameof(DocumentPreviewPopupWindowButtons.IsMaximized), isMaximized);
            builder.AddAttribute(14, nameof(DocumentPreviewPopupWindowButtons.AriaLabel), controlsLabel);
            builder.AddAttribute(15, nameof(DocumentPreviewPopupWindowButtons.MinimizeLabel), minimizeLabel);
            builder.AddAttribute(16, nameof(DocumentPreviewPopupWindowButtons.MaximizeLabel), maximizeLabel);
            builder.AddAttribute(17, nameof(DocumentPreviewPopupWindowButtons.RestoreLabel), restoreLabel);
            builder.AddAttribute(18, nameof(DocumentPreviewPopupWindowButtons.OnMinimize),
                EventCallback.Factory.Create(this, OnCaseMinimize));
            builder.AddAttribute(19, nameof(DocumentPreviewPopupWindowButtons.OnMaximizeToggle),
                EventCallback.Factory.Create(this, OnCaseMaximizeToggle));
            builder.AddAttribute(20, nameof(DocumentPreviewPopupWindowButtons.OnRestore),
                EventCallback.Factory.Create(this, OnCaseMinimize));
            builder.CloseComponent();
            builder.CloseElement();

            builder.CloseElement();
        };
    }

    private void OnCaseResizeStarted(PopupResizeStartedEventArgs args) =>
        _caseWindowState.ApplyManualResize($"{args.Size.Width}px", $"{args.Size.Height}px");

    private void OnCaseResizeCompleted(PopupResizeCompletedEventArgs args)
    {
        _caseWindowState.ApplyManualResize($"{args.Size.Width}px", $"{args.Size.Height}px");
        ApplyCaseWindowState();
    }

    private void OnCaseMinimize()
    {
        _caseWindowState.ToggleMinimize(_caseWindowState.Width, _caseWindowState.Height);
        ApplyCaseWindowState();
    }

    private void OnCaseMaximizeToggle()
    {
        _caseWindowState.ToggleMaximize(_caseWindowState.Width, _caseWindowState.Height);
        ApplyCaseWindowState();
    }

    private string Msg(string key)
    {
        var culture = Application?.ServiceProvider?.GetService<IXafCultureInfoService>()?.CurrentUICulture.Name;
        return VisaUiMessages.Get(key, VisaUiMessages.NormalizeCultureName(culture));
    }
}
