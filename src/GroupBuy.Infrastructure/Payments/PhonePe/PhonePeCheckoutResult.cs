using GroupBuy.Domain;

namespace GroupBuy.Infrastructure.Payments.PhonePe;

public sealed record PhonePeCheckoutResult(
    Guid LocalOrderId,
    string MerchantOrderId,
    PhonePeCheckoutState State,
    string? CheckoutUrl,
    DateTimeOffset? ExpiresAtUtc,
    long AmountMinor,
    string Currency,
    bool IsInstantOrder);