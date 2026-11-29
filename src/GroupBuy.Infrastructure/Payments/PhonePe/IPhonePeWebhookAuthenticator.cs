namespace GroupBuy.Infrastructure.Payments.PhonePe;

public interface IPhonePeWebhookAuthenticator
{
    bool Authenticate(string? authorizationHeader);
}