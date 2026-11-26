using System.Text.Json.Serialization;

namespace GroupBuy.Infrastructure.Payments.PhonePe;

public sealed class PhonePePaymentResponse
{
    [JsonPropertyName("orderId")]
    public string OrderId { get; init; } = string.Empty;

    [JsonPropertyName("state")]
    public string State { get; init; } = string.Empty;

    [JsonPropertyName("expireAt")]
    public long ExpireAt { get; init; }

    [JsonPropertyName("redirectUrl")]
    public string RedirectUrl { get; init; } = string.Empty;
}