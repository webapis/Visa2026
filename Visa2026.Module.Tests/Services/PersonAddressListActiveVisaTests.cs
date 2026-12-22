using Visa2026.Module;
using Visa2026.Module.Services;
using Xunit;

namespace Visa2026.Module.Tests.Services;

public sealed class PersonAddressListActiveVisaTests
{
    [Fact]
    public void Criteria_RequiresCurrentVisaAndDashboardClosures()
    {
        Assert.Contains("Passports", PersonAddressListActiveVisa.PersonCriteria, StringComparison.Ordinal);
        Assert.Contains("Visas", PersonAddressListActiveVisa.PersonCriteria, StringComparison.Ordinal);
        Assert.Contains("ExpirationDate", PersonAddressListActiveVisa.VisaCriteria, StringComparison.Ordinal);
        Assert.Contains("LocalDateTimeToday()", PersonAddressListActiveVisa.VisaCriteria, StringComparison.Ordinal);
        Assert.Contains("Cancellation", PersonAddressListActiveVisa.VisaCriteria, StringComparison.Ordinal);
        Assert.Contains("CheckOut", PersonAddressListActiveVisa.VisaCriteria, StringComparison.Ordinal);
        Assert.Contains("PROCESS_ISSUED", PersonAddressListActiveVisa.VisaCriteria, StringComparison.Ordinal);
        Assert.Contains("IsArchived", PersonAddressListActiveVisa.PersonCriteria, StringComparison.Ordinal);
    }

    [Fact]
    public void AddressListCriteria_KeepRoleAndActiveVisa()
    {
        Assert.Contains(PersonRoleHelper.EmployeeCriteria, PersonRosterListViewIds.EmployeesAddressesCriteria, StringComparison.Ordinal);
        Assert.Contains(PersonRoleHelper.FamilyMemberCriteria, PersonRosterListViewIds.FamilyMembersAddressesCriteria, StringComparison.Ordinal);
        Assert.Contains(PersonAddressListActiveVisa.PersonCriteria, PersonRosterListViewIds.EmployeesAddressesCriteria, StringComparison.Ordinal);
        Assert.Contains(PersonAddressListActiveVisa.PersonCriteria, PersonRosterListViewIds.FamilyMembersAddressesCriteria, StringComparison.Ordinal);
    }
}
