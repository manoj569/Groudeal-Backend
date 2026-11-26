namespace GroupBuy.Infrastructure.Payments.PhonePe;

public sealed class PhonePeWebhookOptions
{
    public bool WebhookEnabled { get; set; }

    public string WebhookUsername { get; set; } = string.Empty;

    public string WebhookPassword { get; set; } = string.Empty;

    public void Validate()
    {
        if (!WebhookEnabled)
            return;

        if (string.IsNullOrWhiteSpace(WebhookUsername) ||
            string.IsNullOrWhiteSpace(WebhookPassword) ||
            WebhookUsername == "PENDING" ||
            WebhookPassword == "PENDING" ||
            WebhookUsername.Contains(':'))
        {
            throw new InvalidOperationException(
                "PhonePe webhook credentials are invalid.");
        }
    }
}