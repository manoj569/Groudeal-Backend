using System.Text.Json.Serialization;

namespace GroupBuy.Infrastructure.Payments.PhonePe;

public sealed class PhonePeOrderStatusResponse
{
    [JsonPropertyName("orderId")]
    public string OrderId { get; init; } = string.Empty;

    [JsonPropertyName("state")]
    public string State { get; init; } = string.Empty;

    [JsonPropertyName("amount")]
    public long Amount { get; init; }

    [JsonPropertyName("expireAt")]
    public long ExpireAt { get; init; }

    [JsonPropertyName("paymentDetails")]
    public List<PhonePePaymentDetail> PaymentDetails { get; init; } = [];

    [JsonIgnore]
    public bool IsCompleted =>
        string.Equals(State, "COMPLETED",
            StringComparison.Ordinal);

    [JsonIgnore]
    public bool IsPending =>
        string.Equals(State, "PENDING",
            StringComparison.Ordinal);

    [JsonIgnore]
    public bool IsFailed =>
        string.Equals(State, "FAILED",
            StringComparison.Ordinal);
}

public sealed class PhonePePaymentDetail
{
    [JsonPropertyName("transactionId")]
    public string? TransactionId { get; init; }

    [JsonPropertyName("paymentMode")]
    public string? PaymentMode { get; init; }

    [JsonPropertyName("state")]
    public string? State { get; init; }

    [JsonPropertyName("amount")]
    public long Amount { get; init; }

    [JsonPropertyName("timestamp")]
    public long Timestamp { get; init; }

    [JsonPropertyName("errorCode")]
    public string? ErrorCode { get; init; }

    [JsonPropertyName("detailedErrorCode")]
    public string? DetailedErrorCode { get; init; }
}