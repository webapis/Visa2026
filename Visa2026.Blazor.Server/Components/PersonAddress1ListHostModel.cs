using Microsoft.AspNetCore.Components;
using Visa2026.Module.Services;

namespace Visa2026.Blazor.Server.Components;

public sealed class PersonAddress1ListHostModel
{
    public PersonAddressListTabsModel Tabs { get; } = new();

    public bool EditorOpen { get; set; }
    public string PersonName { get; set; } = string.Empty;
    public string PersonalNumber { get; set; } = string.Empty;
    public string? Address1 { get; set; }
    public bool CanEdit { get; set; } = true;
    public string? Error { get; set; }
    public string Hint { get; set; } = string.Empty;
    public string ExportLabel { get; set; } = string.Empty;
    public string ExportBusyLabel { get; set; } = string.Empty;
    public bool ExportBusy { get; set; }
    public string? ExportError { get; set; }
    public bool ListLoading { get; set; } = true;
    public string ListLoadingLabel { get; set; } = string.Empty;
    public IReadOnlyList<CaseAddressAutocomplete.SavedEntry> Suggestions { get; set; } =
        Array.Empty<CaseAddressAutocomplete.SavedEntry>();

    public EventCallback OnCancel { get; set; }
    public EventCallback<string?> OnSave { get; set; }
    public EventCallback<string> AddSaved { get; set; }
    public EventCallback<(string Previous, string Next)> RenameSaved { get; set; }
    public EventCallback OnExport { get; set; }

    public event Action? Changed;

    public void NotifyChanged() => Changed?.Invoke();
}