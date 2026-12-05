namespace GroupBuy.Domain;

public sealed class PhonePePaymentLink
{
    public Guid? SellerActivationId { get; set; }
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid? PaymentOrderId { get; set; }

    public Guid? InstantOrderId { get; set; }

    public string Environment { get; set; } = "";

    public string MerchantAccountId { get; set; } = "";

    public string MerchantOrderId { get; set; } = "";

    public string? ProviderOrderId { get; set; }

    public long ExpectedAmountMinor { get; set; }

    public string Currency { get; set; } = "INR";

    public DateTimeOffset CreatedAtUtc { get; set; }

    public DateTimeOffset? ProviderOrderCreatedAtUtc
    {
        get;
        set;
    }

    public PhonePeCheckoutState CheckoutState
    {
        get;
        set;
    } = PhonePeCheckoutState.NotStarted;

    public string? CheckoutUrl { get; set; }

    public DateTimeOffset? CheckoutExpiresAtUtc
    {
        get;
        set;
    }

    public DateTimeOffset? InitiationStartedAtUtc
    {
        get;
        set;
    }

    public DateTimeOffset? InitiationCompletedAtUtc
    {
        get;
        set;
    }
}
