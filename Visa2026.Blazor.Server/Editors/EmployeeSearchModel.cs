#nullable enable
using System;
using System.Collections.Generic;
using DevExpress.ExpressApp.Blazor.Components.Models;
using Microsoft.AspNetCore.Components;
using Visa2026.Module.Services.EmployeeSearch;

namespace Visa2026.Blazor.Server.Editors;

public sealed class EmployeeSearchModel : ComponentModelBase
{
    public override Type ComponentType => typeof(EmployeeSearchComponent);

    public bool IsLoading
    {
        get => GetPropertyValue<bool>();
        set => SetPropertyValue(value);
    }

    public bool IsBusy
    {
        get => GetPropertyValue<bool>();
        set => SetPropertyValue(value);
    }

    public bool IsStatusError
    {
        get => GetPropertyValue<bool>();
        set => SetPropertyValue(value);
    }

    public string? StatusMessage
    {
        get => GetPropertyValue<string?>();
        set => SetPropertyValue(value);
    }

    public bool ShowResults
    {
        get => GetPropertyValue<bool>();
        set => SetPropertyValue(value);
    }

    public int Total
    {
        get => GetPropertyValue<int>();
        set => SetPropertyValue(value);
    }

    public bool Truncated
    {
        get => GetPropertyValue<bool>();
        set => SetPropertyValue(value);
    }

    public IReadOnlyList<EmployeeSearchRow> Rows
    {
        get => GetPropertyValue<IReadOnlyList<EmployeeSearchRow>>() ?? Array.Empty<EmployeeSearchRow>();
        set => SetPropertyValue(value);
    }

    public IReadOnlyList<EmployeeSearchChip> ResultChips
    {
        get => GetPropertyValue<IReadOnlyList<EmployeeSearchChip>>() ?? Array.Empty<EmployeeSearchChip>();
        set => SetPropertyValue(value);
    }

    public int ResultGeneration
    {
        get => GetPropertyValue<int>();
        set => SetPropertyValue(value);
    }

    public EmployeeSearchOptions? Options
    {
        get => GetPropertyValue<EmployeeSearchOptions>();
        set => SetPropertyValue(value);
    }

    public EventCallback InitialLoadRequested
    {
        get => GetPropertyValue<EventCallback>();
        set => SetPropertyValue(value);
    }

    public EventCallback<EmployeeSearchSubmission> SearchRequested
    {
        get => GetPropertyValue<EventCallback<EmployeeSearchSubmission>>();
        set => SetPropertyValue(value);
    }

    public EventCallback EditCriteriaRequested
    {
        get => GetPropertyValue<EventCallback>();
        set => SetPropertyValue(value);
    }

    public EventCallback ConfigureColumnsRequested
    {
        get => GetPropertyValue<EventCallback>();
        set => SetPropertyValue(value);
    }

    public EventCallback ColumnsChanged
    {
        get => GetPropertyValue<EventCallback>();
        set => SetPropertyValue(value);
    }

    public EventCallback<Action> RegisterColumnReload
    {
        get => GetPropertyValue<EventCallback<Action>>();
        set => SetPropertyValue(value);
    }

    public int ColumnsTabRequest
    {
        get => GetPropertyValue<int>();
        set => SetPropertyValue(value);
    }

    public EventCallback<string> ChipRemoved
    {
        get => GetPropertyValue<EventCallback<string>>();
        set => SetPropertyValue(value);
    }

    public EventCallback<Func<string, Task>> RegisterChipRemoval
    {
        get => GetPropertyValue<EventCallback<Func<string, Task>>>();
        set => SetPropertyValue(value);
    }

    public EventCallback<Guid> OpenDossierRequested
    {
        get => GetPropertyValue<EventCallback<Guid>>();
        set => SetPropertyValue(value);
    }
}
