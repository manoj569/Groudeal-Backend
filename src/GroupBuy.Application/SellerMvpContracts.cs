using System.Text.Json;
using GroupBuy.Domain;

namespace GroupBuy.Application;

public record SellerMvpIntent(string IdempotencyKey);
public record SellerShopDraftRequest(string IdempotencyKey, long ExpectedVersion, string ShopName, string Description,
    string BusinessType, ShopMobility Mobility, string PreferredLanguage="en", SellerTradeType TradeType=SellerTradeType.Retailer,SellerType? SellerType=null);
public record SellerShopContactRequest(string IdempotencyKey,long ExpectedVersion,string ContactPhone,string ContactEmail="",string? FssaiRegistrationNumber=null);
public record SellerShopContactView(long Version,SellerType SellerType,string ContactPhone,string ContactEmail,string? FssaiRegistrationNumber);
public record SellerShopSubmitRequest(string IdempotencyKey,long ExpectedVersion,string TermsVersion,JsonElement VerificationReferences);
public record SellerShopReviewRequest(string IdempotencyKey,long ExpectedVersion,ShopPublication Decision,string EvidenceReference,string Reason);
public record SellerShopOpenRequest(string IdempotencyKey,long ExpectedVersion,bool Open,DateTimeOffset? OpensAtUtc,DateTimeOffset? ClosesAtUtc);
public record SellerShopLocationRequest(string IdempotencyKey,long ExpectedVersion,LocationRequest Location,bool AcknowledgeExistingCommitments,string Reason);
public record SellerActivationSettingsRequest(string IdempotencyKey,long ExpectedVersion,long DailyFeeMinor,int DurationMinutes,int TrialMinutes,string Reason,
    decimal? MaximumPurchaseQuantity=null,int? MaximumGroupMinutes=null,int? MaximumFulfillmentHours=null);
public record SellerFeatureRequest(string IdempotencyKey,long ExpectedVersion,bool Enabled,string Reason);
public record SellerActivationRequest(string IdempotencyKey,SellerActivationSource Source);
public record SellerActivationGrantRequest(string IdempotencyKey,SellerActivationSource Source,int DurationMinutes,string ReviewReference,string Reason);
public record SellerVariantPolicyRequest(string IdempotencyKey,long ExpectedVersion,SellerProductPublication Publication,
    decimal MinimumQuantity,decimal QuantityIncrement,long? PrivateUnitCostMinor,string Grade="",string Quality="",string Storage="",
    DateTimeOffset? ManufacturedAtUtc=null,DateTimeOffset? ExpiresAtUtc=null,bool PickupEnabled=true);
public record SellerStockChangeRequest(string IdempotencyKey,long ExpectedVersion,string Kind,decimal Quantity,string Reason);
public record SellerFixedGroupRequest(string IdempotencyKey,Guid VariantId,Guid LocationId,decimal MinimumGroupQuantity,
    long GroupUnitPriceMinor,DateTimeOffset EndsAtUtc,string ServiceArea,DateTimeOffset FulfillByUtc,DateTimeOffset? StartsAtUtc=null);
public record SellerCounterRequest(string IdempotencyKey,Guid VariantId,decimal Quantity,CounterEvidence Evidence,
    bool AttestActualCollection,Guid? GroupId=null,Guid? CustomerId=null,string? PaymentReference=null,string? PrivateCustomerReference=null,
    long? OfflineUnitPriceMinor=null,Guid? ExistingFulfillmentId=null,Guid? LocationId=null);
public record SellerManualRefundRequest(string IdempotencyKey,bool AttestMoneyReturned,string PaymentReference);
public record SellerIssueRequest(string IdempotencyKey,string Type,string Description,Guid? OrderId=null);
public record SellerIssueStateRequest(string IdempotencyKey,string ExpectedState,string State,string Reason);

public record SellerFeatureView(string Key,bool Enabled,long Version);
public record SellerShopView(Guid SellerId,long Version,string ShopName,string Description,string BusinessType,ShopMobility Mobility,
    string PreferredLanguage,ShopPublication RegistrationStatus,VerificationStatus VerificationStatus,ResourceStatus Status,
    bool Open,DateTimeOffset? OpensAtUtc,DateTimeOffset? ClosesAtUtc,DateTimeOffset? ActivationEndsAtUtc,
    bool CanReceiveNewPurchases,string ShopPath,string? PublicShopUrl,DateTimeOffset ServerTimeUtc)
{
    public IReadOnlyList<PickupResponse> PickupLocations { get; init; }=[];
}
public record SellerActivationView(Guid Id,Guid SellerId,SellerActivationSource Source,SellerActivationState State,
    long AmountMinor,string Currency,int DurationMinutes,DateTimeOffset PaymentExpiresAtUtc,DateTimeOffset? VerifiedAtUtc,
    DateTimeOffset? StartsAtUtc,DateTimeOffset? EndsAtUtc,bool CurrentlyActive,string ReceiptKind="ActivationRecord")
{
    public string EffectiveStatus { get; init; }="";
    public DateTimeOffset ServerTimeUtc { get; init; }
}
public record SellerVariantPolicyView(Guid VariantId,long Version,SellerProductPublication Publication,decimal MinimumQuantity,
    decimal QuantityIncrement,long? PrivateUnitCostMinor,string Grade,string Quality,string Storage,DateTimeOffset? ManufacturedAtUtc,
    DateTimeOffset? ExpiresAtUtc,bool PickupEnabled);
public record SellerFixedGroupView(Guid Id,Guid VariantId,Guid LocationId,string Status,decimal MinimumQuantity,
    decimal CommittedQuantity,decimal QuantityStillRequired,long GroupUnitPriceMinor,DateTimeOffset EndsAtUtc,
    bool AcceptingParticipants,int OnlineParticipants,int CounterParticipants,DateTimeOffset ServerTimeUtc)
{
    public DateTimeOffset StartsAtUtc { get; init; }
}
public record SellerCounterReceiptView(Guid Id,long Version,Guid SellerId,Guid? GroupId,Guid? PaymentOrderId,Guid? InstantOrderId,
    Guid VariantId,decimal Quantity,long UnitPriceMinor,long AmountMinor,string Currency,CounterEvidence PaymentEvidence,
    string Status,bool IsGatewayVerified,string? GuestReceiptToken,PickupResponse Pickup,DateTimeOffset CreatedAtUtc)
{
    public string? GroupStatus { get; init; }
    public Guid? FulfillmentId { get; init; }
    public FulfillmentState? FulfillmentState { get; init; }
    public bool CanRequestPickupPass { get; init; }
    public string? PrivateCustomerReference { get; init; }
}

// Presentation sources over existing records; this is not another order/payment authority.
public enum SellerMvpOrderSource { GroupBuy, InstantBuy, Demand, OfflineSale, TentativeWalkIn, LegacyReservation }
public sealed record SellerMvpOrderView
{
    public Guid Id { get; init; }
    public SellerMvpOrderSource Source { get; init; }
    public Guid VariantId { get; init; }
    public Guid? GroupId { get; init; }
    public Guid? PaymentOrderId { get; init; }
    public Guid? ReservationId { get; init; }
    public Guid? InstantOrderId { get; init; }
    public Guid? CounterReceiptId { get; init; }
    public Guid? FulfillmentId { get; init; }
    public Guid? PickupId { get; init; }
    public string ProductName { get; init; }="";
    public string VariantName { get; init; }="";
    public UnitOfMeasure Unit { get; init; }
    public decimal UnitQuantity { get; init; }
    public decimal Quantity { get; init; }
    public long UnitPriceMinor { get; init; }
    public long AmountMinor { get; init; }
    public long DeliveryFeeMinor { get; init; }
    public long RefundedMinor { get; init; }
    public string Currency { get; init; }="INR";
    public string Status { get; init; }="";
    public string PaymentStatus { get; init; }="";
    public string PaymentEvidence { get; init; }="";
    public string FulfillmentKind { get; init; }="";
    public bool IsGuest { get; init; }
    public bool IsGatewayVerified { get; init; }
    public bool IsSandbox { get; init; }
    public bool IsCancelled { get; init; }
    public bool CountsAsCommitted { get; init; }
    public bool IsBulkBuy { get; init; }
    public DateTimeOffset CreatedAtUtc { get; init; }
}
