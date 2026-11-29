namespace GroupBuy.Infrastructure.Payments.PhonePe;

public interface IPhonePeRefundService
{
    Task<PhonePeRefundResponse> InitiateRefundAsync(
        string merchantRefundId,
        string originalMerchantOrderId,
        long amountInPaise,
        CancellationToken cancellationToken = default);
}