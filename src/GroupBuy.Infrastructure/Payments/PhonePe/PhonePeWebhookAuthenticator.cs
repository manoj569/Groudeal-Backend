using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;

namespace GroupBuy.Infrastructure.Payments.PhonePe;

public sealed class PhonePeWebhookAuthenticator(
    IOptions<PhonePeWebhookOptions> options)
    : IPhonePeWebhookAuthenticator
{
    private readonly PhonePeWebhookOptions _options =
        options.Value;

    public bool Authenticate(string? authorizationHeader)
    {
        if (!_options.WebhookEnabled)
            return false;

        _options.Validate();

        if (string.IsNullOrWhiteSpace(authorizationHeader))
            return false;

        var suppliedHash = authorizationHeader.Trim();

        if (suppliedHash.Length != 64)
            return false;

        byte[] suppliedBytes;

        try
        {
            suppliedBytes = Convert.FromHexString(
                suppliedHash);
        }
        catch (FormatException)
        {
            return false;
        }

        var credentials = Encoding.UTF8.GetBytes(
            $"{_options.WebhookUsername}:" +
            $"{_options.WebhookPassword}");

        try
        {
            var expectedHash = SHA256.HashData(credentials);

            return CryptographicOperations.FixedTimeEquals(
                expectedHash,
                suppliedBytes);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(credentials);
        }
    }
}