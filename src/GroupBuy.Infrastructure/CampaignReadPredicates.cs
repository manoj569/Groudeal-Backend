using System.Linq.Expressions;
using GroupBuy.Domain;

namespace GroupBuy.Infrastructure;

public static class CampaignReadPredicates
{
    // Dashboard classification only. Payment and lifecycle predicates have separate semantics.
    public static Expression<Func<GroupBuyCampaign, bool>> ActiveSummary => c =>
        c.Status == CampaignStatus.Scheduled || c.Status == CampaignStatus.Open ||
        c.Status == CampaignStatus.TargetReached || c.Status == CampaignStatus.MinimumReached ||
        c.Status == CampaignStatus.AwaitingSellerConfirmation || c.Status == CampaignStatus.Confirmed ||
        c.Status == CampaignStatus.FulfillmentInProgress;
}
