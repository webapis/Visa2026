using Visa2026.Module.Services.EmployeeSearch;
using Xunit;

namespace Visa2026.Module.Tests.Services.EmployeeSearch;

public class EmployeeSearchColumnLayoutTests
{
    [Fact]
    public void Default_order_follows_the_search_tabs()
    {
        var keys = EmployeeSearchColumns.Visible(EmployeeSearchColumns.DefaultLayout().Groups)
            .Select(column => column.Key)
            .ToList();

        Assert.Equal(
            new[] { "FullName", "Age", "Nationality", "WhyMatched", "Position", "ProjectContract", "Visa" },
            keys);
    }

    [Fact]
    public void Hidden_group_hides_every_property_and_keeps_their_checks()
    {
        var layout = EmployeeSearchColumns.DefaultLayout();
        var personal = layout.Groups.Single(group => group.Id == 1);
        personal.Columns.Single(column => column.Key == "Gender").Included = true;
        personal.Included = false;

        var hidden = EmployeeSearchColumns.Visible(layout.Groups).Select(column => column.Key).ToList();
        Assert.DoesNotContain("FullName", hidden);
        Assert.DoesNotContain("Gender", hidden);
        Assert.Contains("Position", hidden);

        personal.Included = true;
        var shown = EmployeeSearchColumns.Visible(layout.Groups).Select(column => column.Key).ToList();
        Assert.Contains("Gender", shown);
    }

    [Fact]
    public void Property_move_stays_inside_its_group()
    {
        var layout = EmployeeSearchColumns.DefaultLayout();
        var personal = layout.Groups.Single(group => group.Id == 1);
        var age = personal.Columns.FindIndex(column => column.Key == "Age");
        var name = personal.Columns.FindIndex(column => column.Key == "FullName");

        Assert.True(EmployeeSearchColumns.MoveColumn(personal, age, name));
        Assert.Equal("Age", personal.Columns[0].Key);
        Assert.Equal("Age", EmployeeSearchColumns.Visible(layout.Groups)[0].Key);
        Assert.DoesNotContain(layout.Groups.Single(group => group.Id == 4).Columns, column => column.Key == "Age");
    }

    [Fact]
    public void Group_move_changes_the_table_order()
    {
        var groups = EmployeeSearchColumns.DefaultLayout().Groups;
        var visas = groups.FindIndex(group => group.Id == 8);
        var position = groups.FindIndex(group => group.Id == 4);

        Assert.True(EmployeeSearchColumns.MoveGroup(groups, visas, position));

        var keys = EmployeeSearchColumns.Visible(groups).Select(column => column.Key).ToList();
        Assert.Equal("Visa", keys[keys.IndexOf("Position") - 1]);
    }

    [Fact]
    public void Saved_flat_list_keeps_the_old_column_sequence()
    {
        var layout = EmployeeSearchColumns.Read("""[{"k":"Visa","on":true},{"k":"FullName","on":true}]""");
        var groupIds = layout.Groups.Select(group => group.Id).ToList();
        var keys = EmployeeSearchColumns.Visible(layout.Groups).Select(column => column.Key).ToList();

        Assert.Equal(new[] { 8, 1, 4, 5, 9 }, groupIds);
        Assert.Equal("Visa", keys[0]);
        Assert.Equal("FullName", keys[1]);
    }

    [Fact]
    public void Stored_group_flag_round_trips()
    {
        var layout = EmployeeSearchColumns.DefaultLayout();
        layout.Groups.Single(group => group.Id == 8).Included = false;
        var json = System.Text.Json.JsonSerializer.Serialize(new
        {
            groups = layout.Groups.Select(group => new
            {
                id = group.Id,
                on = group.Included,
                columns = group.Columns.Select(column => new { k = column.Key, on = column.Included }),
            }),
        });

        var read = EmployeeSearchColumns.Read(json);
        Assert.False(read.Groups.Single(group => group.Id == 8).Included);
        Assert.DoesNotContain(EmployeeSearchColumns.Visible(read.Groups), column => column.Key == "Visa");
        Assert.True(read.Groups.Single(group => group.Id == 8).Columns.Single(column => column.Key == "Visa").Included);
    }
}
