using DevExpress.Blazor;
using Visa2026.Module.BusinessObjects;

namespace Visa2026.Blazor.Server.Controllers;

/// <summary>
/// Last travel cell tint: Exit uses the abroad tab orange, Entry uses the in-country tab green.
/// Empty last travel keeps the normal row background.
/// </summary>
internal static class PersonLastTravelCellAppearance
{
    public const string ExitCssClass = "visa-last-travel--exit";
    public const string EntryCssClass = "visa-last-travel--entry";

    public static void Apply(GridCustomizeElementEventArgs e)
    {
        if (e.ElementType != GridElementType.DataCell || e.VisibleIndex < 0)
            return;
        if (e.Column is not IGridDataColumn column
            || !string.Equals(column.FieldName, nameof(Person.AddressListLastTravel), StringComparison.Ordinal))
            return;
        if (e.Grid.GetDataItem(e.VisibleIndex) is not Person person)
            return;
        if (string.IsNullOrWhiteSpace(person.AddressListLastTravel))
            return;

        var css = person.LastTravelMovement switch
        {
            MovementType.Exit => ExitCssClass,
            MovementType.Entry => EntryCssClass,
            _ => null,
        };
        if (css == null)
            return;

        e.CssClass = string.IsNullOrEmpty(e.CssClass) ? css : $"{e.CssClass} {css}";
    }
}
