using Visa2026.Module.BusinessObjects;
using Visa2026.Module.Services.ApplicationPersonRoster;
using Xunit;

namespace Visa2026.Module.Tests.Services.ApplicationPersonRoster;

public class RequestedBorderZoneMergeLineTests
{
    [Fact]
    public void Linked_border_zone_prints_the_person_requested_location()
    {
        var line = new ApplicationRosterMergeLine();
        ApplicationProfileInstancePersonPdfPackageLineHydrator.ApplyRequestedBorderZone(line, "Garabogaz şäheri");

        Assert.Equal("Garabogaz şäheri", line.BorderZoneLocation_NameTm);
    }

    [Fact]
    public void Empty_requested_border_zone_does_not_invent_a_place()
    {
        var line = new ApplicationRosterMergeLine();
        ApplicationProfileInstancePersonPdfPackageLineHydrator.ApplyRequestedBorderZone(line, "  —  ");

        Assert.Equal("Ýok", line.BorderZoneLocation_NameTm);
    }
}