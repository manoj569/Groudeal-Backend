using System.Text.Json.Serialization;

namespace GroupBuy.Infrastructure.Payments.PhonePe;

public sealed class PhonePeWebhookPayload
{
    [JsonPropertyName("event")]
    public string Event { get; init; } = string.Empty;

    [JsonPropertyName("payload")]
    public PhonePeWebhookEventData? Payload { get; init; }
}

public sealed class PhonePeWebhookEventData
{
    [JsonPropertyName("merchantId")]
    public string? MerchantId { get; init; }

    [JsonPropertyName("merchantOrderId")]
    public string? MerchantOrderId { get; init; }

    [JsonPropertyName("orderId")]
    public string? OrderId { get; init; }

    [JsonPropertyName("merchantRefundId")]
    public string? MerchantRefundId { get; init; }

    [JsonPropertyName("originalMerchantOrderId")]
    public string? OriginalMerchantOrderId { get; init; }

    [JsonPropertyName("refundId")]
    public string? RefundId { get; init; }

    [JsonPropertyName("state")]
    public string? State { get; init; }

    [JsonPropertyName("amount")]
    public long? Amount { get; init; }

    [JsonPropertyName("expireAt")]
    public long? ExpireAt { get; init; }

    [JsonPropertyName("timestamp")]
    public long? Timestamp { get; init; }

    [JsonPropertyName("errorCode")]
    public string? ErrorCode { get; init; }

    [JsonPropertyName("detailedErrorCode")]
    public string? DetailedErrorCode { get; init; }

    [JsonPropertyName("paymentDetails")]
    public List<PhonePePaymentDetail>? PaymentDetails
    {
        get;
        init;
    }
}

public static class PhonePeWebhookEvents
{
    public const string OrderCompleted =
        "checkout.order.completed";

    public const string OrderFailed =
        "checkout.order.failed";

    public const string RefundCompleted =
        "pg.refund.completed";

    public const string RefundFailed =
        "pg.refund.failed";

    public static bool IsSupported(string? eventName)
    {
        return eventName is
            OrderCompleted or
            OrderFailed or
            RefundCompleted or
            RefundFailed;
    }
}