using Visa2026.Module;
using Visa2026.Module.Services;
using Xunit;

namespace Visa2026.Module.Tests.Services;

public sealed class PersonTravelListTabTests
{
    [Fact]
    public void AllAndSearch_HaveNoExtraCriteria()
    {
        Assert.Null(PersonTravelListTab.CriteriaFor(PersonTravelListTab.All));
        Assert.Null(PersonTravelListTab.CriteriaFor(PersonTravelListTab.Search));
        Assert.Null(PersonTravelListTab.CriteriaFor(null));
    }

    [Fact]
    public void AbroadAndInCountry_FilterLastTravelMovement()
    {
        Assert.Contains("LastTravelMovement", PersonTravelListTab.CriteriaFor(PersonTravelListTab.Abroad)!.ToString(), StringComparison.Ordinal);
        Assert.Contains("1", PersonTravelListTab.CriteriaFor(PersonTravelListTab.Abroad)!.ToString(), StringComparison.Ordinal);
        Assert.Contains("LastTravelMovement", PersonTravelListTab.CriteriaFor(PersonTravelListTab.InCountry)!.ToString(), StringComparison.Ordinal);
        Assert.Contains("0", PersonTravelListTab.CriteriaFor(PersonTravelListTab.InCountry)!.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public void TravelListCriteria_KeepRoleAndActiveVisa()
    {
        Assert.Contains(PersonRoleHelper.EmployeeCriteria, PersonRosterListViewIds.EmployeesTravelCriteria, StringComparison.Ordinal);
        Assert.Contains(PersonRoleHelper.FamilyMemberCriteria, PersonRosterListViewIds.FamilyMembersTravelCriteria, StringComparison.Ordinal);
        Assert.Contains(PersonAddressListActiveVisa.PersonCriteria, PersonRosterListViewIds.EmployeesTravelCriteria, StringComparison.Ordinal);
        Assert.True(PersonRosterListViewIds.IsTravelList(PersonRosterListViewIds.EmployeesTravel));
        Assert.True(PersonRosterListViewIds.IsTravelList(PersonRosterListViewIds.FamilyMembersTravel));
    }
}