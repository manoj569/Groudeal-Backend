namespace GroupBuy.Infrastructure.Payments.PhonePe;

public interface IPhonePeTokenService
{
    Task<string> GetAccessTokenAsync(
        CancellationToken cancellationToken = default);
}