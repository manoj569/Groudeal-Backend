namespace GroupBuy.Infrastructure.Payments.PhonePe;

public interface IPhonePeOrderStatusService
{
    Task<PhonePeOrderStatusResponse> GetOrderStatusAsync(
        string merchantOrderId,
        CancellationToken cancellationToken = default);
}