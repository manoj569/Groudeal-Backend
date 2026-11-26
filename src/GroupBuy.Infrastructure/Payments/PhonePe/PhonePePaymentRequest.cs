using System.Text.Json.Serialization;

namespace GroupBuy.Infrastructure.Payments.PhonePe;

public sealed class PhonePePaymentRequest
{
    [JsonPropertyName("merchantOrderId")]
    public string MerchantOrderId { get; init; } = string.Empty;

    [JsonPropertyName("amount")]
    public long Amount { get; init; }

    [JsonPropertyName("expireAfter")]
    public int ExpireAfter { get; init; } = 600;

    [JsonPropertyName("paymentFlow")]
    public PhonePePaymentFlow PaymentFlow { get; init; } = new();

    [JsonPropertyName("disablePaymentRetry")]
    public bool DisablePaymentRetry { get; init; } = true;
}

public sealed class PhonePePaymentFlow
{
    [JsonPropertyName("type")]
    public string Type { get; init; } = "PG_CHECKOUT";

    [JsonPropertyName("merchantUrls")]
    public PhonePeMerchantUrls MerchantUrls { get; init; } = new();
}

public sealed class PhonePeMerchantUrls
{
    [JsonPropertyName("redirectUrl")]
    public string RedirectUrl { get; init; } = string.Empty;
}