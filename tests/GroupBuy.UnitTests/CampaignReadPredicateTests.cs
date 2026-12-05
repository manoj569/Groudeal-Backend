using GroupBuy.Domain;
using GroupBuy.Infrastructure;

namespace GroupBuy.UnitTests;

public class CampaignReadPredicateTests
{
    public static IEnumerable<object[]> Statuses => Enum.GetValues<CampaignStatus>().Select(s => new object[] { s });

    [Theory]
    [MemberData(nameof(Statuses))]
    public void Summary_adds_MinimumReached_and_preserves_all_other_classifications(CampaignStatus status)
    {
        var expected = status is CampaignStatus.Scheduled or CampaignStatus.Open or CampaignStatus.TargetReached
            or CampaignStatus.MinimumReached or CampaignStatus.AwaitingSellerConfirmation or CampaignStatus.Confirmed
            or CampaignStatus.FulfillmentInProgress;
        Assert.Equal(expected, CampaignReadPredicates.ActiveSummary.Compile()(new GroupBuyCampaign { Status = status }));
    }
}
