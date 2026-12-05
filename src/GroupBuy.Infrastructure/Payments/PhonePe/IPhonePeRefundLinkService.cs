using GroupBuy.Domain;

namespace GroupBuy.Infrastructure.Payments.PhonePe;

public interface IPhonePeRefundLinkService
{
    Task<PhonePeRefundLink> CreateForSellerActivationAsync(Guid id,CancellationToken ct=default)
        =>throw new NotSupportedException("Activation refunds are unavailable.");
    Task<PhonePeRefundLink> CreateForGroupRefundAsync(
        Guid paymentRefundId,
        CancellationToken cancellationToken = default);

    Task<PhonePeRefundLink> CreateForInstantRefundAsync(
        Guid instantOrderId,
        string idempotencyKey,
        CancellationToken cancellationToken = default);

    Task<PhonePeRefundLink?> FindAsync(
        string merchantRefundId,
        CancellationToken cancellationToken = default);
}
