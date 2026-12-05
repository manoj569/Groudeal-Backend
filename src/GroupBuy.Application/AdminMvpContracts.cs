using GroupBuy.Domain;
using System.Text.Json.Serialization;

namespace GroupBuy.Application;

public record AdminMvpFilter(int? Page = null, int? PageSize = null, string? Search = null,
    Guid? SellerId = null, Guid? CustomerId = null, Guid? ProductId = null, Guid? CategoryId = null,
    Guid? GroupId = null, string? Status = null, string? Locality = null, string? BusinessType = null,
    VerificationStatus? Verification = null, string? Activation = null, SellerMvpOrderSource? OrderSource = null,
    DateTimeOffset? FromUtc = null, DateTimeOffset? UntilUtc = null);
public record AdminReasonRequest(string IdempotencyKey, [property: JsonRequired] long ExpectedVersion, string Reason);
public record AdminAccountRequest(string IdempotencyKey, [property: JsonRequired] int ExpectedVersion, [property: JsonRequired] AccountStatus Status, string Reason);
public record AdminProductModerationRequest(string IdempotencyKey, [property: JsonRequired] long ExpectedVersion, [property: JsonRequired] bool Blocked, string Reason);
public record AdminCategoryVisibilityRequest(string IdempotencyKey, [property: JsonRequired] long ExpectedVersion, [property: JsonRequired] bool Active, string Reason);
public record AdminSupportResponseRequest(string IdempotencyKey, string ExpectedStatus, string Status, string Body, [property: JsonRequired] bool Internal, string Reason);
public record AdminMvpSellerView(Guid Id, Guid OwnerId, string Name, string BusinessType, VerificationStatus Verification,
    ResourceStatus Status, ShopPublication? Publication, long Version, bool Acquirable, DateTimeOffset? ActivationEndsAtUtc,
    DateTimeOffset CreatedAtUtc);
public record AdminMvpCustomerView(Guid Id, string DisplayName, AccountStatus Status, DateTimeOffset RegisteredAtUtc,
    int OrderCount, int SupportTicketCount)
{
    public int Version { get; init; }
}
public record AdminMvpProductView(Guid Id, Guid SellerId, Guid CategoryId, string Name, string Description,
    ResourceStatus Status, bool SaleBlocked, long ModerationVersion, string? ModerationReason,
    DateTimeOffset? ModeratedAtUtc, IReadOnlyList<AdminMvpVariantView> Variants, IReadOnlyList<ImageReference> Images)
{
    public ProductType ProductType { get; init; }
}
public record AdminMvpVariantView(Guid Id, string Name, string? Brand, UnitOfMeasure Unit, decimal UnitQuantity,
    decimal? InstantUnitPrice, string Grade, string Quality, string Storage, DateTimeOffset? ExpiresAtUtc,
    decimal? MinimumQuantity, decimal? QuantityIncrement, decimal AvailableQuantity, string? Origin = null, DateTimeOffset? ManufacturedAtUtc = null);
public record AdminMvpGroupView
{
    public Guid Id { get; init; }
    public Guid SellerId { get; init; }
    public Guid ProductId { get; init; }
    public Guid VariantId { get; init; }
    public Guid LocationId { get; init; }
    public string SellerName { get; init; } = "";
    public string ProductName { get; init; } = "";
    public CampaignStatus Status { get; init; }
    public decimal UnitPrice { get; init; }
    public decimal MinimumQuantity { get; init; }
    public decimal CommittedQuantity { get; init; }
    public decimal RemainingQuantity { get; init; }
    public int OnlineParticipants { get; init; }
    public int WalkInParticipants { get; init; }
    public int TentativeEntries { get; init; }
    public DateTimeOffset CreatedAtUtc { get; init; }
    public DateTimeOffset ExpiresAtUtc { get; init; }
    public DateTimeOffset? FulfillByUtc { get; init; }
}
public record AdminMvpOrderView(SellerMvpOrderView Order, Guid SellerId, Guid? CustomerId, Guid? OriginalPickupLocationId);
public record AdminMvpInventoryView
{
    public Guid VariantId { get; init; }
    public Guid SellerId { get; init; }
    public string ProductName { get; init; } = "";
    public UnitOfMeasure Unit { get; init; }
    public long Version { get; init; }
    public decimal PhysicalQuantity { get; init; }
    public decimal FreeQuantity { get; init; }
    public decimal PendingQuantity { get; init; }
    public decimal ConfirmedAllocation { get; init; }
    public decimal OpeningQuantity { get; init; }
    public decimal RestockedQuantity { get; init; }
    public decimal DamagedQuantity { get; init; }
    public decimal AdjustedDelta { get; init; }
    public decimal FulfilledQuantity { get; init; }
}
public record AdminMvpPaymentView
{
    public Guid Id { get; init; }
    public Guid? OrderId { get; init; }
    public Guid SellerId { get; init; }
    public Guid? CustomerId { get; init; }
    public string Purpose { get; init; } = "";
    public string Provider { get; init; } = "";
    public string State { get; init; } = "";
    public long AmountMinor { get; init; }
    public long DeliveryFeeMinor { get; init; }
    public long RefundedMinor { get; init; }
    public long RefundRequestedMinor { get; init; }
    public bool Captured { get; init; }
    public bool QualifiedGateway { get; init; }
    public bool Synthetic { get; init; }
    public bool SellerCash { get; init; }
    public bool SellerUpi { get; init; }
    public bool Fulfilled { get; init; }
    public DateTimeOffset CreatedAtUtc { get; init; }
    public DateTimeOffset? CapturedAtUtc { get; init; }
    public DateTimeOffset? PaymentExpiresAtUtc { get; init; }
    public bool UnknownCheckout { get; init; }
}
public record AdminMvpRefundView
{
    public Guid Id { get; init; }
    public Guid PaymentId { get; init; }
    public Guid? OrderId { get; init; }
    public Guid SellerId { get; init; }
    public string Source { get; init; } = "";
    public string Purpose { get; init; } = "";
    public long AmountMinor { get; init; }
    public string State { get; init; } = "";
    public string Reason { get; init; } = "";
    public string? ProviderReference { get; init; }
    public DateTimeOffset RequestedAtUtc { get; init; }
    public DateTimeOffset? CompletedAtUtc { get; init; }
    public bool ProviderVerified { get; init; }
    public bool Synthetic { get; init; }
}
public record AdminMvpPickupView(Guid Id, string Source, Guid OrderId, Guid SellerId, Guid LocationId,
    string State, bool ChoiceConfirmed, DateTimeOffset? DeadlineUtc, DateTimeOffset? ReadyAtUtc, DateTimeOffset? CompletedAtUtc);
public record AdminMvpSupportView(Guid Id, string Source, Guid OwnerId, Guid? OrderId, string? OrderSource,
    string Category, string Subject, string Description, string Status, DateTimeOffset CreatedAtUtc, DateTimeOffset UpdatedAtUtc);
public record AdminSupportMessageView(Guid Id, Guid AuthorId, bool Internal, string Body, DateTimeOffset CreatedAtUtc);
public record AdminMvpPerformanceView
{
    public Guid Id { get; init; }
    public string Name { get; init; } = "";
    public int Orders { get; init; }
    public int CompletedOrders { get; init; }
    public decimal Quantity { get; init; }
    public long RecordedProductMinor { get; init; }
    public long SyntheticProductMinor { get; init; }
}
public record AdminMvpSettlementView(Guid SellerId, string SellerName, long VerifiedProductCollectionsMinor,
    long SellerDirectCollectionsMinor, long SyntheticCollectionsMinor, long RefundObligationsMinor,
    long FulfilledProductEntitlementEstimateMinor, long UnfulfilledWithheldMinor, bool PayoutExecutionEnabled,
    bool CompletedSettlementLedgerAvailable, string Dependency);
