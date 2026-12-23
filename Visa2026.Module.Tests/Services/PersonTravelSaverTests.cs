using Visa2026.Module.BusinessObjects;
using Visa2026.Module.Services;
using Xunit;

namespace Visa2026.Module.Tests.Services;

public sealed class PersonTravelSaverTests
{
    [Fact]
    public void Validate_RequiresDateMovementAndCustoms()
    {
        Assert.Equal(PersonBulkListUi.EnterTravelDate(), PersonTravelSaver.Validate(DateTime.MinValue, MovementType.Exit, new CheckPoint(), "x"));
        Assert.Equal(PersonBulkListUi.ChooseEntryOrLeave(), PersonTravelSaver.Validate(DateTime.Today, null, new CheckPoint(), "x"));
        Assert.Equal(PersonBulkListUi.ChooseCustoms(), PersonTravelSaver.Validate(DateTime.Today, MovementType.Entry, null, "x"));
        Assert.Null(PersonTravelSaver.Validate(DateTime.Today, MovementType.Exit, new CheckPoint(), "Home leave"));
    }

    [Fact]
    public void ApplyFields_UpdatesDateCustomsAndReason()
    {
        var checkPoint = new CheckPoint { NameTm = "Farap MGP" };
        var row = new ExternalDeparture
        {
            TravelDate = new DateTime(2026, 3, 2),
            TravelType = TravelType.External,
            MovementType = MovementType.Exit,
            Notes = "Home leave",
        };

        PersonTravelSaver.ApplyFields(row, new DateTime(2026, 3, 8, 15, 0, 0), MovementType.Exit, checkPoint, "  Family visit  ");

        Assert.Equal(new DateTime(2026, 3, 8), row.TravelDate);
        Assert.Equal(TravelType.External, row.TravelType);
        Assert.Equal(MovementType.Exit, row.MovementType);
        Assert.Same(checkPoint, row.CheckPoint);
        Assert.Equal("Family visit", row.Notes);
    }
}