using Microsoft.AspNetCore.Components;
using Visa2026.Module.BusinessObjects;
using Visa2026.Module.Services;

namespace Visa2026.Blazor.Server.Components;

public sealed class PersonTravelListHostModel
{
    public PersonTravelListTabsModel Tabs { get; } = new();

    public bool EditorOpen { get; set; }
    public string EditorTitle { get; set; } = PersonBulkListUi.RecordTravel();
    public string PersonName { get; set; } = string.Empty;
    public string PersonalNumber { get; set; } = string.Empty;
    public DateTime TravelDate { get; set; } = DateTime.Today;
    public MovementType Movement { get; set; } = MovementType.Exit;
    public string? Customs { get; set; }
    public string? Reason { get; set; }
    public bool CanEdit { get; set; } = true;
    public string? Error { get; set; }
    public string Hint { get; set; } = string.Empty;
    public bool ListLoading { get; set; } = true;
    public string ListLoadingLabel { get; set; } = string.Empty;
    public bool DeleteOpen { get; set; }
    public string DeleteSummary { get; set; } = string.Empty;
    public string? DeleteError { get; set; }
    public IReadOnlyList<CaseAddressAutocomplete.SavedEntry> CustomsSuggestions { get; set; } =
        Array.Empty<CaseAddressAutocomplete.SavedEntry>();
    public IReadOnlyList<CaseAddressAutocomplete.SavedEntry> ReasonSuggestions { get; set; } =
        Array.Empty<CaseAddressAutocomplete.SavedEntry>();

    public EventCallback OnCancel { get; set; }
    public EventCallback<PersonTravelSaveRequest> OnSave { get; set; }
    public EventCallback<string> AddCustoms { get; set; }
    public EventCallback<(string Previous, string Next)> RenameCustoms { get; set; }
    public EventCallback<string> AddReason { get; set; }
    public EventCallback<(string Previous, string Next)> RenameReason { get; set; }
    public EventCallback OnDeleteCancel { get; set; }
    public EventCallback OnDeleteConfirm { get; set; }

    public event Action? Changed;

    public void NotifyChanged() => Changed?.Invoke();
}

public readonly record struct PersonTravelSaveRequest(
    DateTime TravelDate,
    MovementType Movement,
    string? Customs,
    string? Reason);