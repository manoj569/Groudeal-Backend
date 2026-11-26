namespace GroupBuy.Infrastructure.Payments.PhonePe;

public interface IPhonePeRefundStatusService
{
    Task<PhonePeRefundStatusResponse> GetRefundStatusAsync(
        string merchantRefundId,
        CancellationToken cancellationToken = default);
}