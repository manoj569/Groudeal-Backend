using System.Text.Json.Serialization;

namespace GroupBuy.Infrastructure.Payments.PhonePe;

public sealed class PhonePeRefundRequest
{
    [JsonPropertyName("merchantRefundId")]
    public string MerchantRefundId { get; init; } = string.Empty;

    [JsonPropertyName("originalMerchantOrderId")]
    public string OriginalMerchantOrderId { get; init; } = string.Empty;

    [JsonPropertyName("amount")]
    public long Amount { get; init; }
}