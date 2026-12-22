using Microsoft.AspNetCore.Components;
using Visa2026.Module.Services;

namespace Visa2026.Blazor.Server.Components;

public sealed class PersonAddressListTabsModel
{
    public IReadOnlyList<PersonAddressListTab.TabInfo> Tabs { get; set; } =
        Array.Empty<PersonAddressListTab.TabInfo>();

    public string SelectedKey { get; set; } = PersonAddressListTab.All;

    public EventCallback<string> OnSelect { get; set; }

    public event Action? Changed;

    public void NotifyChanged() => Changed?.Invoke();
}