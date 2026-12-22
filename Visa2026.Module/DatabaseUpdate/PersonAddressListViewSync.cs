using DevExpress.ExpressApp;
using DevExpress.ExpressApp.Model;
using DevExpress.ExpressApp.Model.Core;
using DevExpress.ExpressApp.Model.NodeGenerators;
using Visa2026.Module.BusinessObjects;

namespace Visa2026.Module.DatabaseUpdate;

/// <summary>
/// Employee addresses match aktiv personeller columns, minus notes, birth date, visa period, visa days remaining, and current address.
/// Family member addresses match aktiv aile üyeleri the same way, and omit work-permit end.
/// Department replaces PROJECT. Last travel is one comma-separated column. Address 1 is the last column.
/// Only people with an active visa are listed. Captions come from the model and localization, not this updater.
/// </summary>
public sealed class PersonAddressListViewSync : ModelNodesGeneratorUpdater<ModelViewsNodesGenerator>
{
    public override void UpdateNode(ModelNode node) => EnsureAll((IModelViews)node);

    public static void EnsureAll(IModelViews views)
    {
        Ensure(
            views,
            PersonRosterListViewIds.Employees,
            PersonRosterListViewIds.EmployeesAddresses,
            PersonRosterListViewIds.EmployeesAddressesCriteria,
            "Employee addresses");
        Ensure(
            views,
            PersonRosterListViewIds.FamilyMembers,
            PersonRosterListViewIds.FamilyMembersAddresses,
            PersonRosterListViewIds.FamilyMembersAddressesCriteria,
            "Family member addresses");
    }

    public static void Ensure(
        IModelViews views,
        string sourceViewId,
        string addressViewId,
        string criteria,
        string caption)
    {
        if (views[sourceViewId] is not IModelListView source)
            return;

        var familyMembers = string.Equals(addressViewId, PersonRosterListViewIds.FamilyMembersAddresses, StringComparison.Ordinal);
        if (views[addressViewId] is IModelListView existing)
        {
            Apply(existing, criteria, caption, source.DetailView, familyMembers);
            return;
        }

        var cloneSource = views["Person_ListView"] as IModelListView ?? source;
        if (((ModelNode)cloneSource).Clone(addressViewId) is not IModelListView target)
            return;

        target.Id = addressViewId;
        Apply(target, criteria, caption, source.DetailView, familyMembers);
    }

    private static void Apply(
        IModelListView listView,
        string criteria,
        string caption,
        IModelDetailView? detailView,
        bool familyMembers = false)
    {
        listView.Criteria = criteria;
        listView.Caption = caption;
        listView.DataAccessMode = CollectionSourceDataAccessMode.Server;
        if (detailView != null)
            listView.DetailView = detailView;

        var keep = ColumnSpecs(familyMembers).Select(spec => spec.Property).ToHashSet(StringComparer.Ordinal);
        foreach (IModelColumn column in listView.Columns)
        {
            var name = string.IsNullOrEmpty(column.PropertyName) ? column.Id : column.PropertyName;
            if (keep.Contains(name))
                continue;
            column.Index = -1;
        }

        foreach (var spec in ColumnSpecs(familyMembers))
            EnsureColumn(listView, spec.Property, spec.Index, spec.Width);
    }

    private readonly record struct ColumnSpec(string Property, int Index, int Width);

    private static ColumnSpec[] ColumnSpecs(bool familyMembers)
    {
        var specs = new List<ColumnSpec>
        {
            new(nameof(Person.AddressListProject), 0, 140),
            new(nameof(Person.AddressListFirmasi), 1, 140),
            new(nameof(Person.FullName), 2, 180),
            new(nameof(Person.AddressListPassportNumber), 3, 130),
            new(nameof(Person.AddressListPassportEnd), 4, 130),
            new(nameof(Person.AddressListPosition), 5, 180),
        };
        var index = 6;
        if (!familyMembers)
            specs.Add(new(nameof(Person.AddressListWorkPermitEnd), index++, 130));

        specs.Add(new(nameof(Person.AddressListVisaNumber), index++, 120));
        specs.Add(new(nameof(Person.AddressListVisaEnd), index++, 120));
        specs.Add(new(nameof(Person.AddressListLastTravel), index++, 280));
        specs.Add(new(nameof(Person.Address1Text), index, 260));
        return specs.ToArray();
    }

    private static void EnsureColumn(
        IModelListView listView,
        string propertyName,
        int index,
        int width)
    {
        var column = listView.Columns[propertyName] ?? listView.Columns.AddNode<IModelColumn>(propertyName);
        column.PropertyName = propertyName;
        column.Index = index;
        column.Width = width;
    }
}
