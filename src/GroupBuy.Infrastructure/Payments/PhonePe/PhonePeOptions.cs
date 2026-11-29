namespace GroupBuy.Infrastructure.Payments.PhonePe;

public sealed class PhonePeOptions
{
    public const string SectionName = "PhonePe";

    public bool Enabled { get; set; }

    public string Environment { get; set; } = "UAT";

    public string ClientId { get; set; } = string.Empty;

    public string ClientSecret { get; set; } = string.Empty;

    public int ClientVersion { get; set; } = 1;

    public string RedirectUrl { get; set; } = string.Empty;

    public int PaymentExpirySeconds { get; set; } = 600;

    public string GetTokenUrl()
    {
        return Environment.Trim().ToUpperInvariant() switch
        {
            "PRODUCTION" =>
                "https://api.phonepe.com/apis/identity-manager/v1/oauth/token",

            "UAT" =>
                "https://api-preprod.phonepe.com/apis/pg-sandbox/v1/oauth/token",

            _ => throw new InvalidOperationException(
                "Invalid PhonePe environment.")
        };
    }

    public string GetCreatePaymentUrl()
    {
        return Environment.Trim().ToUpperInvariant() switch
        {
            "PRODUCTION" =>
                "https://api.phonepe.com/apis/pg/checkout/v2/pay",

            "UAT" =>
                "https://api-preprod.phonepe.com/apis/pg-sandbox/checkout/v2/pay",

            _ => throw new InvalidOperationException(
                "Invalid PhonePe environment.")
        };
    }

    public void Validate()
    {
        if (!Enabled)
            return;

        if (string.IsNullOrWhiteSpace(ClientId) ||
            string.IsNullOrWhiteSpace(ClientSecret) ||
            ClientId == "PENDING" ||
            ClientSecret == "PENDING" ||
            ClientVersion <= 0)
        {
            throw new InvalidOperationException(
                "PhonePe credentials are not configured.");
        }

        _ = GetTokenUrl();

        _ = GetCreatePaymentUrl();
    }

    public void ValidatePaymentConfiguration()
    {
        Validate();

        if (!Enabled)
        {
            throw new InvalidOperationException(
                "PhonePe integration is disabled.");
        }

        if (PaymentExpirySeconds is < 300 or > 3600)
        {
            throw new InvalidOperationException(
                "Invalid PhonePe payment expiry.");
        }

        if (!Uri.TryCreate(
                RedirectUrl,
                UriKind.Absolute,
                out var redirectUri) ||
            redirectUri.Scheme != Uri.UriSchemeHttps ||
            !string.IsNullOrEmpty(redirectUri.UserInfo) ||
            !string.IsNullOrEmpty(redirectUri.Fragment))
        {
            throw new InvalidOperationException(
                "Configure a valid HTTPS payment redirect URL.");
        }
    }
}