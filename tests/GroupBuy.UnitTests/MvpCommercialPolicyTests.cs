using GroupBuy.Domain;

namespace GroupBuy.UnitTests;

public class MvpCommercialPolicyTests
{
    [Fact]
    public void Groudeal_charges_zero_commission_and_zero_customer_platform_fee()
    {
        Assert.Equal(0m, MvpCommercialPolicy.CommissionPercent);
        Assert.Equal(0L, MvpCommercialPolicy.CustomerPlatformFeeMinor);
    }
}
