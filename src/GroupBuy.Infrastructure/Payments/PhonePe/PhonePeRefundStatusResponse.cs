using System.Text.Json.Serialization;

namespace GroupBuy.Infrastructure.Payments.PhonePe;

public sealed class PhonePeRefundStatusResponse
{
    [JsonPropertyName("refundId")]
    public string RefundId { get; init; } = string.Empty;

    [JsonPropertyName("originalMerchantOrderId")]
    public string? OriginalMerchantOrderId { get; init; }

    [JsonPropertyName("amount")]
    public long Amount { get; init; }

    [JsonPropertyName("state")]
    public string State { get; init; } = string.Empty;

    [JsonPropertyName("timestamp")]
    public long? Timestamp { get; init; }

    [JsonPropertyName("errorCode")]
    public string? ErrorCode { get; init; }

    [JsonPropertyName("detailedErrorCode")]
    public string? DetailedErrorCode { get; init; }

    [JsonIgnore]
    public bool IsCompleted =>
        string.Equals(
            State,
            "COMPLETED",
            StringComparison.Ordinal);

    [JsonIgnore]
    public bool IsPending =>
        string.Equals(
            State,
            "PENDING",
            StringComparison.Ordinal);

    [JsonIgnore]
    public bool IsFailed =>
        string.Equals(
            State,
            "FAILED",
            StringComparison.Ordinal);
}