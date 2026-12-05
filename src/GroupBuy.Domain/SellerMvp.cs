namespace GroupBuy.Domain;

public enum ShopMobility { Fixed, Mobile }
public enum ShopPublication { Draft, VerificationPending, Approved, Rejected, Suspended }
public enum SellerProductPublication { Draft, Published, Paused, Archived }
public enum SellerActivationState { PendingPayment, Active, Failed, RefundRequired, Refunded }
public enum SellerActivationSource { Paid, Trial, Promotion }
public enum CounterEvidence { Tentative, SellerRecordedCash, SellerRecordedUpi, GatewayVerified }

public sealed class SellerShop : TrackedEntity
{
    public Guid SellerId { get; set; }
    public long Version { get; set; } = 1;
    public ShopMobility Mobility { get; set; }
    public ShopPublication Publication { get; set; }
    public string BusinessType { get; set; } = "Other";
    public string PreferredLanguage { get; set; } = "en";
    public string TermsVersion { get; set; } = "";
    public DateTimeOffset? TermsAcceptedAtUtc { get; set; }
    public string VerificationCiphertext { get; set; } = "";
    public string? ReviewedEvidenceReference { get; set; }
    public bool IsOpen { get; set; }
    public DateTimeOffset? OpenFromUtc { get; set; }
    public DateTimeOffset? OpenUntilUtc { get; set; }
    public bool SellerDeliveryEnabled { get; set; }
    public bool GroudealDeliveryEnabled { get; set; }
}

public sealed class SellerMvpSettings : Entity
{
    public static readonly Guid Singleton = Guid.Parse("9ced2347-204e-4c71-862d-c99eb093fab0");
    public long Version { get; set; }
    public long DailyFeeMinor { get; set; } = 10000;
    public int DurationMinutes { get; set; } = 1440;
    public int TrialMinutes { get; set; } = 1440;
    public decimal MaximumPurchaseQuantity { get; set; } = 1000000;
    public int MaximumGroupMinutes { get; set; } = 44640;
    public int MaximumFulfillmentHours { get; set; } = 168;
}
public sealed class SellerFeature : TrackedEntity
{
    public string Key { get; set; } = "";
    public bool Enabled { get; set; }
    public long Version { get; set; }
}
public sealed class SellerActivation : TrackedEntity
{
    public Guid SellerId { get; set; }
    public Guid RequestedByUserId { get; set; }
    public SellerActivationSource Source { get; set; }
    public SellerActivationState State { get; set; }
    public long AmountMinor { get; set; }
    public int DurationMinutes { get; set; }
    public DateTimeOffset PaymentExpiresAtUtc { get; set; }
    public DateTimeOffset? VerifiedAtUtc { get; set; }
    public DateTimeOffset? StartsAtUtc { get; set; }
    public DateTimeOffset? EndsAtUtc { get; set; }
    public string? ReviewReference { get; set; }
}
public sealed class SellerVariantPolicy : TrackedEntity
{
    public Guid SellerId { get; set; }
    public Guid VariantId { get; set; }
    public long Version { get; set; } = 1;
    public SellerProductPublication Publication { get; set; }
    public decimal MinimumQuantity { get; set; } = 1;
    public decimal QuantityIncrement { get; set; } = 1;
    public string? PrivateCostCiphertext { get; set; }
    public string Grade { get; set; } = "";
    public string Quality { get; set; } = "";
    public string Storage { get; set; } = "";
    public DateTimeOffset? ManufacturedAtUtc { get; set; }
    public DateTimeOffset? ExpiresAtUtc { get; set; }
    public bool PickupEnabled { get; set; } = true;
}
public sealed class InventoryMovement : Entity
{
    public Guid SellerId { get; set; }
    public Guid VariantId { get; set; }
    public Guid? ActorUserId { get; set; }
    public Guid? ReferenceId { get; set; }
    public string Kind { get; set; } = "";
    public decimal BeforeQuantity { get; set; }
    public decimal Delta { get; set; }
    public decimal AfterQuantity { get; set; }
    public long Version { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; }
}
public sealed class SellerCounterReceipt : TrackedEntity
{
    public Guid SellerId { get; set; }
    public Guid? CampaignId { get; set; }
    public Guid? PaymentOrderId { get; set; }
    public Guid? InstantOrderId { get; set; }
    public Guid? CustomerId { get; set; }
    public Guid VariantId { get; set; }
    public decimal Quantity { get; set; }
    public long UnitPriceMinor { get; set; }
    public long AmountMinor { get; set; }
    public CounterEvidence Evidence { get; set; }
    public string? PaymentReference { get; set; }
    public string? PrivateReferenceCiphertext { get; set; }
    public string AccessTokenHash { get; set; } = "";
    public string AccessTokenCiphertext { get; set; } = "";
    public string PickupSnapshotJson { get; set; } = "{}";
    public long Version { get; set; } = 1;
}
public sealed class SellerSupportIssue : TrackedEntity
{
    public Guid SellerId { get; set; }
    public Guid? OrderId { get; set; }
    public string Type { get; set; } = "";
    public string DescriptionCiphertext { get; set; } = "";
    public string State { get; set; } = "Open";
}
