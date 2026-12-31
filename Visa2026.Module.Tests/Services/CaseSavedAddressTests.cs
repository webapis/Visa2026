using Visa2026.Module.BusinessObjects;
using Visa2026.Module.Services;
using Xunit;

namespace Visa2026.Module.Tests.Services;

public class CaseSavedAddressTests
{
    [Fact]
    public void Cap_IsPositiveTenantWideLimit()
    {
        Assert.True(CaseSavedAddress.Cap >= 1);
    }

    [Fact]
    public void MaxTextLength_PurposeIs700_AddressesStay500()
    {
        Assert.Equal(700, CaseSavedAddress.MaxTextLength(ApplicationProfileSavedAddressField.Purpose));
        Assert.Equal(500, CaseSavedAddress.MaxTextLength(ApplicationProfileSavedAddressField.Address1));
        Assert.Equal(500, CaseSavedAddress.MaxTextLength(ApplicationProfileSavedAddressField.Address2));
        Assert.Equal(500, CaseSavedAddress.MaxTextLength(ApplicationProfileSavedAddressField.TravelReason));
        Assert.Equal(200, CaseSavedAddress.MaxTextLength(ApplicationProfileSavedAddressField.ContractorMinistry));
    }
}