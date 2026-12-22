using Microsoft.AspNetCore.Components;
using Visa2026.Module.Services;

namespace Visa2026.Blazor.Server.Components;

public sealed class PersonTravelListTabsModel
{
    public IReadOnlyList<PersonTravelListTab.TabInfo> Tabs { get; set; } =
        Array.Empty<PersonTravelListTab.TabInfo>();

    public string SelectedKey { get; set; } = PersonTravelListTab.All;

    public EventCallback<string> OnSelect { get; set; }

    public event Action? Changed;

    public void NotifyChanged() => Changed?.Invoke();
}