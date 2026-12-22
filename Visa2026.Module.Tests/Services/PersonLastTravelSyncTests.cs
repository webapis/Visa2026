using Visa2026.Module.BusinessObjects;
using Visa2026.Module.Services;
using Xunit;

namespace Visa2026.Module.Tests.Services;

public sealed class PersonLastTravelSyncTests
{
    [Fact]
    public void Apply_UsesLatestExternalLeaveOrArrival()
    {
        var person = new Person();
        person.TravelHistories.Add(new ExternalArrival
        {
            ID = Guid.NewGuid(),
            Person = person,
            TravelDate = new DateTime(2026, 1, 10),
            TravelType = TravelType.External,
            MovementType = MovementType.Entry,
            Notes = "Return",
        });
        person.TravelHistories.Add(new ExternalDeparture
        {
            ID = Guid.NewGuid(),
            Person = person,
            TravelDate = new DateTime(2026, 3, 2),
            TravelType = TravelType.External,
            MovementType = MovementType.Exit,
            Notes = "  Home leave  ",
        });
        person.TravelHistories.Add(new InternalDeparture
        {
            ID = Guid.NewGuid(),
            Person = person,
            TravelDate = new DateTime(2026, 4, 1),
            TravelType = TravelType.Internal,
            MovementType = MovementType.Exit,
            Notes = "City trip",
        });

        PersonLastTravelSync.Apply(person);

        Assert.Equal(new DateTime(2026, 3, 2), person.LastTravelDate);
        Assert.Equal(MovementType.Exit, person.LastTravelMovement);
        Assert.Equal("Home leave", person.LastTravelReason);
    }

    [Fact]
    public void Apply_ClearsWhenNoExternalTravelRemains()
    {
        var person = new Person
        {
            LastTravelDate = new DateTime(2026, 3, 2),
            LastTravelMovement = MovementType.Exit,
            LastTravelReason = "Home leave",
        };

        PersonLastTravelSync.Apply(person);

        Assert.Null(person.LastTravelDate);
        Assert.Null(person.LastTravelMovement);
        Assert.Null(person.LastTravelReason);
    }

    [Fact]
    public void Apply_ExcludesDeletedRow()
    {
        var person = new Person();
        var older = new ExternalArrival
        {
            ID = Guid.NewGuid(),
            Person = person,
            TravelDate = new DateTime(2026, 1, 10),
            TravelType = TravelType.External,
            MovementType = MovementType.Entry,
        };
        var latest = new ExternalDeparture
        {
            ID = Guid.NewGuid(),
            Person = person,
            TravelDate = new DateTime(2026, 3, 2),
            TravelType = TravelType.External,
            MovementType = MovementType.Exit,
        };
        person.TravelHistories.Add(older);
        person.TravelHistories.Add(latest);

        PersonLastTravelSync.Apply(person, excluding: latest);

        Assert.Equal(new DateTime(2026, 1, 10), person.LastTravelDate);
        Assert.Equal(MovementType.Entry, person.LastTravelMovement);
    }

    [Fact]
    public void Summary_JoinsLastTravelWithCommas()
    {
        var person = new Person
        {
            LastTravelDate = new DateTime(2026, 3, 2),
            LastTravelMovement = MovementType.Exit,
            LastTravelCustomsText = "Farap MGP",
            LastTravelReason = "Home leave",
        };

        Assert.Equal(
            "02.03.2026, " + PersonLastTravelSync.MovementLabel(MovementType.Exit) + ", Farap MGP, Home leave",
            PersonTravelListColumns.Summary(person));
        Assert.Equal(string.Empty, PersonTravelListColumns.Summary(new Person()));
    }
}