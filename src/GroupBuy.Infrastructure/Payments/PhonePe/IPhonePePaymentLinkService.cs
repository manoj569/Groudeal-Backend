using GroupBuy.Domain;

namespace GroupBuy.Infrastructure.Payments.PhonePe;

public interface IPhonePePaymentLinkService
{
    Task<PhonePePaymentLink> CreateForSellerActivationAsync(Guid id,CancellationToken cancellationToken=default)
        => throw new NotSupportedException("Seller activation mapping is not supported by this adapter.");
    Task<PhonePePaymentLink> CreateForInstantOrderAsync(
        Guid instantOrderId,
        CancellationToken cancellationToken = default);

    Task<PhonePePaymentLink> CreateForGroupOrderAsync(
        Guid paymentOrderId,
        CancellationToken cancellationToken = default);

    Task<PhonePePaymentLink?> FindAsync(
        string merchantOrderId,
        CancellationToken cancellationToken = default);

    Task BindProviderOrderAsync(
        string merchantOrderId,
        string providerOrderId,
        CancellationToken cancellationToken = default);
}
