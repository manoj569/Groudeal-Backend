using System.Text.Json;
using GroupBuy.Domain;

namespace GroupBuy.Application;

public record CommercialPoint(decimal Latitude, decimal Longitude);
public record CommercialPrivate(CommercialPoint? Location, long? ExpectedBudgetMinor, string? PrivateInstructions);
public record CommercialDraftRequest(Guid CategoryId, string Description, decimal Quantity, UnitOfMeasure Unit,
    decimal UnitQuantity, string IdempotencyKey, Guid? DefinitionId = null, Guid? ProductId = null,
    Guid? ProductVariantId = null, JsonElement? Specification = null, string? BrandPreference = null,
    CommercialPoint? Location = null, string? ServiceArea = null, int? RadiusKm = null,
    DateTimeOffset? RequiredAtUtc = null, OrderFulfillmentMode? FulfillmentPreference = null,
    long? ExpectedBudgetMinor = null, string? PrivateInstructions = null,
    bool NotifyWhenAvailable = true, bool NotifyBeforeExpiry = false, long? ExpectedVersion = null);
public record CommercialCommand(long ExpectedVersion, string IdempotencyKey, string? Reason = null);
public record CommercialQuoteRequest(long ExpectedVersion, string IdempotencyKey, string Mode);
public record CommercialDefinitionRequest(long ExpectedVersion, string IdempotencyKey, Guid CategoryId,
    string Title, UnitOfMeasure Unit, decimal UnitQuantity, JsonElement Specification, string? Brand = null);
public record CommercialStateRequest(long ExpectedVersion, string IdempotencyKey, bool Active, string? Reason = null);
public record CommercialActivationRequest(long ExpectedVersion, string IdempotencyKey, bool DesiredEnabled,
    string ReviewedEvidenceReference, string Reason);
public record CommercialVerificationRequest(long ExpectedVersion, string IdempotencyKey,
    string CurrentLocationDigest, string ReviewedEvidenceReference, string Reason);
public record CommercialPricingRevisionRequest(long ExpectedVersion, string IdempotencyKey,
    IReadOnlyList<CommercialSlab> Slabs, DateTimeOffset EffectiveFromUtc, DateTimeOffset? EffectiveUntilUtc,
    bool PricesIncludeApplicableTaxes, int QuoteTtlMinutes = 30);
public record CommercialPricingRequest(long ExpectedVersion, string IdempotencyKey, Guid VariantId,
    Guid LocationId, Guid DefinitionId, CommercialPricingRevisionRequest InitialRevision);
public record CommercialWindowRequest(long ExpectedVersion, string IdempotencyKey, Guid LocationId, Guid VariantId,
    DateTimeOffset AcceptFromUtc, DateTimeOffset AcceptUntilUtc, DateTimeOffset FulfillFromUtc,
    DateTimeOffset FulfillUntilUtc, int PreparationMinutes, decimal CapacityQuantity,
    DateTimeOffset AttestedAtUtc, DateTimeOffset ValidUntilUtc, bool Active = true);
public record CommercialManualRequest(long ExpectedDemandVersion, string IdempotencyKey,
    Guid VariantId, Guid LocationId, Guid WindowId, decimal Quantity, UnitOfMeasure Unit, decimal UnitQuantity,
    decimal AvailableQuantity, long UnitPriceGrossMinor, bool PricesIncludeApplicableTaxes,
    int PreparationMinutes, int RequestedTtlMinutes, JsonElement OfferedSpecification,
    string? SellerNotes = null, long? ExpectedQuotationVersion = null);
public record CommercialSelectRequest(long ExpectedDemandVersion, long ExpectedQuotationVersion,
    Guid QuotationRevisionId, string TermsDigest, string IdempotencyKey);
public record CommercialPrepareRequest(string IdempotencyKey, InstantOrderStatus ExpectedOrderStatus = InstantOrderStatus.Paid);

public record CommercialProductView(Guid Id, long Version, Guid CategoryId, string Title, string? Brand,
    UnitOfMeasure Unit, decimal UnitQuantity, JsonElement Specification, string SpecificationDigest, bool Active);
public record CommercialDemandView(Guid Id, long Version, Guid CurrentRevisionId, int CurrentRevisionNumber,
    CommercialDemandState State, string DisplayStatus, CommercialDraftRequest Requirements,
    CommercialMatchingState MatchingState, IReadOnlyList<string> ReasonCodes, DateTimeOffset CreatedAtUtc,
    DateTimeOffset ExpiresAtUtc, DateTimeOffset? ManualDeadlineUtc, DateTimeOffset? LastMatchedAtUtc,
    CommercialOrderRef? OrderRef, DateTimeOffset ServerTimeUtc, bool CanEdit, bool CanCancel)
{
    public bool Replayed { get; init; }
}
public record CommercialPrice(long UnitPriceGrossMinor, long ProductSubtotalMinor, long? TaxMinor,
    long GrossProductMinor, long DeliveryFeeMinor, long? PaymentChargeMinor, long CommissionMinor,
    long PlatformFeeMinor, long TotalMinor, string Currency = "INR",
    string TaxTreatment = "IncludedUnspecified", bool TaxIncluded = true, string TaxBreakdownStatus = "NotCalculated",
    string PaymentChargeStatus = "ProviderConfirmationRequired");
public record CommercialSeller(Guid Id, string DisplayName, bool Approved);
public record CommercialProduct(Guid ProductId, Guid VariantId, string Description, string VariantName,
    JsonElement Specification, string SpecificationDigest);
public record CommercialStock(bool Available, decimal AvailableQuantity, DateTimeOffset CheckedAtUtc);
public record CommercialEligibility(bool CanSelect, IReadOnlyList<string> ReasonCodes, DateTimeOffset CheckedAtUtc);
// Stored immutable terms contain only actual business pickup/product and price facts, no customer point/budget/notes.
public record CommercialTerms(CommercialSeller Seller, PickupResponse SellerLocation, CommercialProduct Product,
    decimal Quantity, UnitOfMeasure Unit, decimal UnitQuantity, CommercialPrice Price, int DistanceMetres,
    int PreparationMinutes, DateTimeOffset RequiredAtUtc, decimal QuantityAvailableSnapshot,
    string LocationDigest, string AvailabilityDigest, string? SellerNotes);
public record CommercialQuoteView(Guid QuotationId, long HeaderVersion, Guid QuotationRevisionId, int Revision,
    Guid DemandId, long DemandVersion, CommercialQuoteSource Source, string State,
    CommercialSeller Seller, PickupResponse SellerLocation, CommercialProduct Product,
    decimal Quantity, UnitOfMeasure Unit, decimal UnitQuantity, CommercialPrice Price, int DistanceMetres,
    string DistanceBasis, OrderFulfillmentMode FulfillmentMode, int PreparationMinutes,
    DateTimeOffset IssuedAtUtc, DateTimeOffset ExpiresAtUtc, DateTimeOffset ServerTimeUtc,
    string TermsDigest, CommercialEligibility SelectionEligibility, CommercialStock StockAvailability,
    string? SellerNotes)
{
    public bool? AboveExpectedBudget { get; init; }
}
public record CommercialComparison(Guid DemandId, long DemandVersion, PageResponse<CommercialQuoteView> Quotations,
    CommercialMatchingState MatchingState, string OverallOutcome, IReadOnlyList<string> ReasonCodes,
    IReadOnlyList<string> AvailableActions, DateTimeOffset? ManualDeadlineUtc,
    DateTimeOffset? LastMatchedAtUtc, DateTimeOffset ServerTimeUtc, bool Complete);
public record CommercialOrderRef(Guid Id, string Source = "Demand");
public record CommercialHold(DateTimeOffset ExpiresAtUtc, string Status = "PendingPayment");
public record CommercialAcceptedSnapshot(CommercialPrice Price, string SpecificationDigest,
    decimal Quantity, UnitOfMeasure Unit, decimal UnitQuantity);
public record CommercialSelectionResult(Guid SelectionId, Guid DemandId, long DemandVersion,
    Guid QuotationId, Guid QuotationRevisionId, CommercialOrderRef OrderRef,
    CommercialAcceptedSnapshot AcceptedSnapshot, CommercialHold Hold, DateTimeOffset ServerTimeUtc,
    bool Replayed, long AppliedVersion);
public record CommercialOrderView(CommercialOrderRef OrderRef, Guid DemandId, Guid QuotationRevisionId,
    InstantOrderResponse Order, CommercialAcceptedSnapshot AcceptedSnapshot, DateTimeOffset RequiredAtUtc,
    string DisplayStatus, string FulfillmentPhase, DateTimeOffset ServerTimeUtc);
public record CommercialOpportunity(Guid DemandId, Guid CurrentRevisionId, long Version, Guid CategoryId,
    Guid? DefinitionId, string Description, JsonElement Specification, decimal Quantity, UnitOfMeasure Unit,
    decimal UnitQuantity, string? BrandPreference, DateTimeOffset RequiredAtUtc, string ServiceArea,
    int RadiusKm, OrderFulfillmentMode FulfillmentPreference, DateTimeOffset ManualDeadlineUtc);
public record CommercialPricingView(Guid Id, long Version, Guid SellerId, Guid VariantId, Guid LocationId,
    Guid DefinitionId, bool Active, Guid CurrentRevisionId, int RevisionNumber,
    CommercialPricingRevisionRequest Terms, DateTimeOffset ServerTimeUtc);
public record CommercialWindowView(Guid Id, long Version, CommercialWindowRequest Terms,
    decimal CommittedQuantity, decimal ConsumedQuantity, decimal RemainingCapacity, DateTimeOffset ServerTimeUtc);
public record CommercialPricingRevisionView(Guid Id, Guid RuleId, int RevisionNumber, bool IsCurrent,
    IReadOnlyList<CommercialSlab> Slabs, DateTimeOffset EffectiveFromUtc, DateTimeOffset? EffectiveUntilUtc,
    bool PricesIncludeApplicableTaxes, int QuoteTtlMinutes, DateTimeOffset CreatedAtUtc, DateTimeOffset ServerTimeUtc);
