using Visa2026.Module.Services;
using Xunit;

namespace Visa2026.Module.Tests.Services;

public sealed class PersonAddressListTabTests
{
    [Fact]
    public void AllAndSearch_HaveNoExtraCriteria()
    {
        Assert.Null(PersonAddressListTab.CriteriaFor(PersonAddressListTab.All));
        Assert.Null(PersonAddressListTab.CriteriaFor(PersonAddressListTab.Search));
        Assert.Null(PersonAddressListTab.CriteriaFor(null));
    }

    [Fact]
    public void EmptyAndFilled_FilterAddress1Text()
    {
        Assert.Contains("Address1Text", PersonAddressListTab.CriteriaFor(PersonAddressListTab.Empty)!.ToString(), StringComparison.Ordinal);
        Assert.Contains("Address1Text", PersonAddressListTab.CriteriaFor(PersonAddressListTab.Filled)!.ToString(), StringComparison.Ordinal);
        Assert.Contains("Not", PersonAddressListTab.CriteriaFor(PersonAddressListTab.Filled)!.ToString(), StringComparison.Ordinal);
    }
}