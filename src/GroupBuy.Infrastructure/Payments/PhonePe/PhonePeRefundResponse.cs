using System.Text.Json.Serialization;

namespace GroupBuy.Infrastructure.Payments.PhonePe;

public sealed class PhonePeRefundResponse
{
    [JsonPropertyName("refundId")]
    public string RefundId { get; init; } = string.Empty;

    [JsonPropertyName("amount")]
    public long Amount { get; init; }

    [JsonPropertyName("state")]
    public string State { get; init; } = string.Empty;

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