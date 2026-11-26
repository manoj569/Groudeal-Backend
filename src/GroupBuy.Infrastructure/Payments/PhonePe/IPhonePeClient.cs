namespace GroupBuy.Infrastructure.Payments.PhonePe;

public interface IPhonePeClient
{
    Task<PhonePePaymentResponse> CreatePaymentAsync(
        string merchantOrderId,
        long amountInPaise,
        int expirySeconds,
        CancellationToken cancellationToken = default);
}