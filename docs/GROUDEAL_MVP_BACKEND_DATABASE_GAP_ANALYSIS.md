# Groudeal MVP backend database gap analysis

Audit date: 2026-12-02 (Asia/Calcutta). Branch feature/physical-market; commit 0be9194246cba2af923013515b3108023010c3f1; initial working tree clean. Origin matches github.com/manoj569/Groudeal-Backend. Static audit/planning only: no build/test rerun, DB connection, migration generation/execution, worker start, frontend edit, production/config change, commit, push or deployment. Only the eight named Markdown reports are deliverables.

EXISTING means mapped in source, not deployed/provider-approved. PROPOSED means unimplemented planning. Source links refer to this frozen baseline. Historical passes are not new qualification. Full 521-case gate remains deferred: 357 passed, one setup/registration failure spanning Windows sleep, 163 incomplete. Never classified passed.

## Existing schema and latest migration

24 migration source/designer pairs exist, ending 20261130155328_AddInstantPickupPass; this is source order, not production application evidence. MarketplaceDb inherits IdentityDbContext; built-in Identity user/role/claim/login/token relationships supplement the explicit configurations below. Static entity/configuration register is not production introspection.

Latest migration adds exactly ReadyAtUtc, PickupTokenHash, PickupCodeHash, PickupCodeVersion, PickupIssuedAtUtc, PickupExpiresAtUtc, PickupFailedAttempts, PickupLockedUntilUtc to instant_orders: six nullable fields, two zero counters, hashes varchar(64). Names occur in domain, migration and snapshot. Prior migration AddCatalogImages. Down throws to preserve security history. Retained focused upgrade test proves old-order identity/quantity/amount/times/state and safe defaults, not production compatibility.

[src/GroupBuy.Infrastructure/Migrations/20261130155328_AddInstantPickupPass.cs:12](../src/GroupBuy.Infrastructure/Migrations/20261130155328_AddInstantPickupPass.cs#L12); [src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs:937](../src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs#L937); [tests/GroupBuy.IntegrationTests/CustomerFinalRegressionTests.cs:78](../tests/GroupBuy.IntegrationTests/CustomerFinalRegressionTests.cs#L78)

## Transactions/ownership/precision

Compound seller/variant/location/campaign keys prevent cross-seller references. Inventory uses Version and campaign xmin/row version plus seller/campaign locks. Customer/key, provider event/order/payment, refund operation indexes protect identities. The exact constraints/FKs/indexes below remain authoritative.

Quantity decimal(18,3), price/instant total decimal(18,2), coordinates decimal(10,7), group money checked integer minor units. Piece/Pack whole count. Gram/ml enum/conversion absent; fractional kilogram package alone is not generic conversion. Proposed exact canonical kg/litre factors and explicit package relationships must bound precision/rounding, never exchange Piece/Pack arbitrarily.

Seller-first locks serialize allocation/capture/cancellation/redemption. Persist local money/order/inventory/audit/notification atomically; provider calls require durable identity/lease/reconciliation, not a claimed ACID transaction over remote gateway. Existing free-stock formula must count new demand/cart once.

| Module | Existing | PROPOSED structures/columns | FK/unique/check/index/transaction | Backfill/compatibility risk | Package |
|---|---|---|---|---|---|
| Commercial request | DiscoveryDemand/CustomerInterest | DemandRequest: owner, community FK?, product/custom spec, category, canonical qty/unit, brand/spec version, private location/radius, requiredAt, preference/budget, status/version/expiry | Owner/community FKs, qty/time/state checks; owner/status/expiry indexes | Never convert old free interests into paid requests; no fake historic values | 02 |
| Authorized pricing/availability | Campaign tiers only | SellerPricingRule/Revision/Slab and Hours/Capacity/Exceptions | Seller/variant ownership; unique rule/version; non-overlap validated under lock; radius bounding query | No illustrative slabs seeded; name-only product equality insufficient | 01/02 |
| Quotations/selection | Campaign protected quote token | DemandQuote/Revision: source, seller/rule/spec/qty/unit/price/delivery/total/INR/validity/prep snapshot; Selection/order/idempotency | Demand/seller/owner FKs; unique revisions/active selection policy; expiry index; immutable accepted terms | Existing campaign tokens unchanged; hold starts only at approved selection/checkout point | 02 |
| Order source/cart/lines | InstantOrder and campaign PaymentOrder | SourceKind + nullable DemandQuoteId on existing instant header; approved InstantOrderLine/cart | Unique quote-&gt;order; source checks; one provider identity; sorted variant locks; no double hold | One-line backfill/reconcile before line availability enabled; old clients/header compatibility retained | 02/03 |
| Units/master/movements | Seller products, variant AttributesJson, Inventory Version, audit | Canonical units/spec/brand identity and append movement provenance | Unique original source/effect; variant/order FKs; exact decimal factors; no second mutable stock balance | Do not invent prior movement detail; reconciled opening balance with provenance | 01/03 |
| Sharing | Public entity projections | ShareLink: opaque public ID/source/creator/expiry; Attribution; Conversion | Unique public ID/defined attribution+order conversion; availability/expiry/self/duplicate guards | No fabricated historic visits/referrers; no PII or rewards | 04 |
| Private KYC/bank | FSSAI string/basic approval | SellerDocument(private object ref/type/owner/review/expiry/retention); OnboardingReview; BankAccount(provider token/masked details/verification) | Owner/reviewer permission; private/encrypted refs; versioned active verified bank destination | Old manual approval != provider KYC; collect only approved necessary data | 05 |
| Ledger/settlement/payout | Payment/PhonePe/Webhook/Refund/AuditLog | SellerLedgerEntry; Settlement; Item; PayoutTransaction/Event; eligibility/calendar/net/deductions | Append-only effects; unique source item/provider operation; minor-unit/currency checks; bank version FK; fenced lease | No fictitious past payable; reconcile paid/refunded/fulfilled opening facts after approved fund flow | 07 |
| Manual delivery | Group OrderFulfillment/admin transitions; instant pickup | DeliveryAssignment with existing source/order/fulfillment/operator/scheduled window/version | Customer owner read/admin writes; OTP attempts/expiry retained; no seller delivered bypass | Approved area only; services remain redemption; no logistics marketplace | 03/07 |
| Governance/support/privacy | Coarse Admin; customer SupportTicket; audit | Permission/Dispute/SupportMessage/OrderReview/ErasureRequest/ModerationDecision | Unique completed-order review; owner FK; reason/version; retention/financial hold checks | No blanket cascade deletion of financial/legal evidence; policy-driven pseudonymization | 05/06/08 |
| Notifications/metrics | InternalNotification unique dedupe; basic counts; PilotJob | Preference/consent + DeliveryAttempt; quote/share/settlement facts; bounded indexes | Recipient ownership, dedupe/retry/opt-in; defined denominators/provenance | Commerce retry ledger is not external notification outbox; no warehouse needed | 02/06/07 |

## Additive migration sequence and rollback

1. Preserve latest pickup columns/security history. Add source/unit/private request/rule structures before dependent quotes.
2. Add accepted quote/order binding; one-line historic backfill/reconcile totals and holds before switching readers/availability.
3. Add share/KYC/admin tables after identity/permission/privacy contracts.
4. Add ledger/payout after approved provider fund flow and reconciled opening balance; never assume captured equals payable.
5. Review each new table/sequence grant, append-only audit/ledger and private document access; runtime gets no DDL or blanket DELETE.
6. Rehearse upgrade/backfill/old-version reads/rollback and restore on verified disposable resources. Keep additive schema; define handling of new source orders/payables during rollback, not destructive Down.
7. Separately approve production target identity/restorable backup/direct migrator/runtime TLS/grants. No database queried and no migration generated or executed in audit.

## Existing entity/column register

Entity contributes Id; TrackedEntity also CreatedAt/UpdatedAt. Partial classes combined. Identity framework model plus explicit overrides supplies account tables. Sensitive property names, never values, appear below.

### AcceptedMfaCode — admin_mfa_accepted_codes

[src/GroupBuy.Domain/AdminSecurity.cs:1](../src/GroupBuy.Domain/AdminSecurity.cs#L1)

Guid UserId, string CodeHash, DateTimeOffset AcceptedAtUtc

### AdminMfaChallenge — admin_mfa_challenges

[src/GroupBuy.Domain/AdminSecurity.cs:1](../src/GroupBuy.Domain/AdminSecurity.cs#L1)

Guid UserId, string TokenHash, int TokenVersion, string SecurityStamp, bool Enrollment, DateTimeOffset ExpiresAtUtc, DateTimeOffset? ConsumedAtUtc, int FailedAttempts

### AuditLog — audit_logs

[src/GroupBuy.Domain/Models.cs:1](../src/GroupBuy.Domain/Models.cs#L1)

Guid? ActorUserId, string Action, string EntityType, Guid EntityId, DateTimeOffset TimestampUtc, string CorrelationId, string SafeMetadataJson

### CampaignPriceTier — campaign_price_tiers

[src/GroupBuy.Domain/PhaseOne.cs:1](../src/GroupBuy.Domain/PhaseOne.cs#L1)

Guid CampaignId, decimal Quantity, decimal UnitPrice

### CatalogImage — catalog_images

[src/GroupBuy.Domain/CatalogImage.cs:1](../src/GroupBuy.Domain/CatalogImage.cs#L1)

Guid? SellerId, Guid? ProductId, Guid? CategoryId, string Kind, int SortOrder, string StorageKey, string AltText, int Width, int Height, int ByteLength, bool IsActive

### Category — categories

[src/GroupBuy.Domain/Models.cs:1](../src/GroupBuy.Domain/Models.cs#L1)

Guid? ParentCategoryId, string Name, string Slug, string Description, bool IsActive, int SortOrder, DateTimeOffset CreatedAt

### CustomerAddress — customer_addresses

[src/GroupBuy.Domain/CustomerProfile.cs:1](../src/GroupBuy.Domain/CustomerProfile.cs#L1)

Guid CustomerId, CustomerAddressLabel Label, string? CustomLabel, bool IsDefault, string AddressCiphertext

### CustomerChallenge — customer_auth_challenges

[src/GroupBuy.Infrastructure/CustomerAuthenticationDatabase.cs:1](../src/GroupBuy.Infrastructure/CustomerAuthenticationDatabase.cs#L1)

Guid Id, string Channel, string Destination, string Purpose, Guid? UserId, int? TokenVersion, string CodeHash, DateTimeOffset CreatedAtUtc, DateTimeOffset ExpiresAtUtc, DateTimeOffset? ConsumedAtUtc, int FailedAttempts

### CustomerInterest — customer_interests

[src/GroupBuy.Domain/PhaseOne.cs:1](../src/GroupBuy.Domain/PhaseOne.cs#L1)

decimal? RequestedQuantity, string? RequestedUnit, string? RequirementText, string? RequirementDetails, Guid CustomerId, Guid? ProductId, Guid? DemandId, string ServiceArea, decimal DesiredQuantity, bool Active

### DiscoveryDemand — discovery_demands

[src/GroupBuy.Domain/DiscoveryDemand.cs:1](../src/GroupBuy.Domain/DiscoveryDemand.cs#L1)

string Title, string NormalizedTitle, string ServiceArea, Guid? CategoryId, DemandType DemandType, Guid? ProductId, Guid? CreatedBy, bool LegacyIdentity, bool IsCancelled, string? ClosureReason, DateTimeOffset? ClosedAtUtc, bool IsOpen

### GroupBuyCampaign — group_buy_campaigns

[src/GroupBuy.Domain/GroupDeals.cs:1](../src/GroupBuy.Domain/GroupDeals.cs#L1); [src/GroupBuy.Domain/Models.cs:1](../src/GroupBuy.Domain/Models.cs#L1); [src/GroupBuy.Domain/PhaseOne.cs:1](../src/GroupBuy.Domain/PhaseOne.cs#L1)

Guid? OriginatingDemandId, DateTimeOffset? DemandOfferNotifiedAtUtc, string OfferTerms, Guid SellerId, Guid ProductVariantId, string Title, string Description, decimal ReferenceUnitPrice, decimal GroupUnitPrice, decimal TargetQuantity, decimal ReservedQuantity, decimal MinimumReservationQuantity, decimal MaximumReservationQuantity, DateTimeOffset StartsAtUtc, DateTimeOffset ExpiresAtUtc, CampaignStatus Status, FulfillmentMode FulfillmentMode, Guid SellerLocationId, uint RowVersion, decimal CommittedQuantity, decimal FulfilledQuantity, DateTimeOffset? ConfirmationDeadlineUtc, DateTimeOffset? DecisionAtUtc, Guid? DecisionActorId, string? DecisionReason, string? DecisionKey, bool? DecisionApproved, DateTimeOffset? PickupDeadlineUtc, int WorkerFailureCount, DateTimeOffset? WorkerRetryAtUtc, string? WorkerErrorCode, bool UsesTierPricing, string ServiceArea, decimal? FinalUnitPrice, decimal? FinalQuantity, DateTimeOffset? FinalizedAtUtc, int ExtensionCount, decimal? NearTargetQuantity, bool NearTargetAccepted, DateTimeOffset? RescueNotifiedAtUtc

### GroupBuyReservation — group_buy_reservations

[src/GroupBuy.Domain/Models.cs:1](../src/GroupBuy.Domain/Models.cs#L1)

Guid CampaignId, Guid CustomerUserId, decimal Quantity, decimal UnitPriceSnapshot, decimal TotalPriceSnapshot, ReservationStatus Status, string IdempotencyKey, DateTimeOffset? CancelledAt

### IdentityAccount — See fluent/base Identity mapping

[src/GroupBuy.Infrastructure/Database.cs:1](../src/GroupBuy.Infrastructure/Database.cs#L1)

int TokenVersion, DateTimeOffset? MfaEnrollmentAllowedUntilUtc

### InstantOrder — instant_orders

[src/GroupBuy.Domain/InstantOrders.cs:1](../src/GroupBuy.Domain/InstantOrders.cs#L1)

Guid CustomerId, Guid SellerId, Guid ProductVariantId, Guid SellerLocationId, decimal Quantity, decimal UnitPriceSnapshot, decimal TotalAmount, string Currency, string IdempotencyKey, InstantOrderStatus Status, DateTimeOffset ExpiresAtUtc, DateTimeOffset? PaidAtUtc, DateTimeOffset? CancelledAtUtc, DateTimeOffset? CompletedAtUtc, DateTimeOffset? ReadyAtUtc, string? PickupTokenHash, string? PickupCodeHash, int PickupCodeVersion, DateTimeOffset? PickupIssuedAtUtc, DateTimeOffset? PickupExpiresAtUtc, int PickupFailedAttempts, DateTimeOffset? PickupLockedUntilUtc

### InternalNotification — internal_notifications

[src/GroupBuy.Domain/Operations.cs:1](../src/GroupBuy.Domain/Operations.cs#L1)

Guid RecipientUserId, NotificationType Type, Guid EntityId, string DeduplicationKey, DateTimeOffset CreatedAtUtc, DateTimeOffset? ReadAtUtc

### Inventory — inventory

[src/GroupBuy.Domain/Operations.cs:1](../src/GroupBuy.Domain/Operations.cs#L1)

Guid SellerId, Guid ProductVariantId, decimal AvailableQuantity, long Version

### OrderFulfillment — order_fulfillments

[src/GroupBuy.Domain/PhaseOne.cs:1](../src/GroupBuy.Domain/PhaseOne.cs#L1)

DateTimeOffset? SellerHandedOverAtUtc, Guid PaymentOrderId, Guid PickupId, FulfillmentState State, bool ChoiceConfirmed, string? TokenHash, string? BackupCodeHash, DateTimeOffset? SecretExpiresAtUtc, DateTimeOffset? SecretIssuedAtUtc, int FailedAttempts, DateTimeOffset? LockedUntilUtc, Guid? VerifiedBy, DateTimeOffset? VerifiedUntilUtc, DateTimeOffset? RedeemedAtUtc, int CodeVersion, string? ExceptionReason

### PaymentOrder — payment_orders

[src/GroupBuy.Domain/PhaseOne.cs:1](../src/GroupBuy.Domain/PhaseOne.cs#L1)

Guid CampaignId, Guid CustomerId, Guid? ReservationId, decimal Quantity, decimal MaximumUnitPrice, long MaximumAmountMinor, long DeliveryFeeMinor, long? FinalAmountMinor, long RefundedMinor, PaymentState State, string IdempotencyKey, string Provider, string? ProviderOrderId, string? ProviderPaymentId, DateTimeOffset ExpiresAtUtc, DateTimeOffset? CapturedAtUtc, DateTimeOffset? ReconciledAtUtc, int Attempts, DateTimeOffset? RetryAtUtc, string? ErrorCode, OrderFulfillmentMode FulfillmentMode, string AddressCiphertext, string AddressDigest

### PaymentRefund — payment_refunds

[src/GroupBuy.Domain/PhaseOne.cs:1](../src/GroupBuy.Domain/PhaseOne.cs#L1)

Guid PaymentOrderId, string Reason, long AmountMinor, RefundState State, string? ProviderRefundId, int Attempts, DateTimeOffset? RetryAtUtc, string? ErrorCode

### PaymentWebhook — payment_webhooks

[src/GroupBuy.Domain/PhaseOne.cs:1](../src/GroupBuy.Domain/PhaseOne.cs#L1)

string Provider, string EventId, string PayloadHash, string ProviderOrderId, DateTimeOffset ReceivedAtUtc, DateTimeOffset? ProcessedAtUtc, int Attempts, DateTimeOffset? RetryAtUtc, string? ErrorCode

### PhonePePaymentLink — phonepe_payment_links

[src/GroupBuy.Domain/PhonePePaymentLink.cs:1](../src/GroupBuy.Domain/PhonePePaymentLink.cs#L1)

Guid Id, Guid? PaymentOrderId, Guid? InstantOrderId, string Environment, string MerchantAccountId, string MerchantOrderId, string? ProviderOrderId, long ExpectedAmountMinor, string Currency, DateTimeOffset CreatedAtUtc, DateTimeOffset? ProviderOrderCreatedAtUtc, PhonePeCheckoutState CheckoutState, string? CheckoutUrl, DateTimeOffset? CheckoutExpiresAtUtc, DateTimeOffset? InitiationStartedAtUtc, DateTimeOffset? InitiationCompletedAtUtc

### PhonePeRefundLink — phonepe_refund_links

[src/GroupBuy.Domain/PhonePeRefundLink.cs:1](../src/GroupBuy.Domain/PhonePeRefundLink.cs#L1)

Guid Id, Guid PhonePePaymentLinkId, Guid? PaymentRefundId, string MerchantRefundId, string? ProviderRefundId, long AmountMinor, string Reason, string IdempotencyKey, PhonePeRefundLinkStatus Status, DateTimeOffset CreatedAtUtc, DateTimeOffset? CompletedAtUtc, DateTimeOffset? UpdatedAtUtc

### PhonePeWebhookInbox — phonepe_webhook_inbox

[src/GroupBuy.Domain/PhonePeWebhookInbox.cs:1](../src/GroupBuy.Domain/PhonePeWebhookInbox.cs#L1)

Guid Id, string EventType, string DeduplicationKey, string? MerchantOrderId, string? MerchantRefundId, string? ProviderReferenceId, PhonePeWebhookProcessingStatus ProcessingStatus, int AttemptCount, DateTimeOffset ReceivedAtUtc, DateTimeOffset? ProcessedAtUtc, DateTimeOffset? NextRetryAtUtc, DateTimeOffset? LockedUntilUtc, Guid? LeaseToken, string? LastError

### PickupRecord — pickup_records

[src/GroupBuy.Domain/Operations.cs:1](../src/GroupBuy.Domain/Operations.cs#L1)

Guid ReservationId, Guid CampaignId, Guid SellerId, Guid CustomerUserId, PickupStatus Status, PickupPaymentPolicy PaymentPolicy, string Instructions, DateTimeOffset DeadlineUtc, string? CodeHash, DateTimeOffset? CodeExpiresAtUtc, DateTimeOffset? CodeIssuedAtUtc, int FailedAttempts, DateTimeOffset? LockedUntilUtc, DateTimeOffset? CollectedAtUtc, Guid? CollectedByUserId

### PilotJob — pilot_jobs

[src/GroupBuy.Domain/PhaseOne.cs:1](../src/GroupBuy.Domain/PhaseOne.cs#L1)

string Stage, Guid ItemId, PilotJobState State, int Attempts, int CycleAttempts, int RetryCount, DateTimeOffset? LastAttemptAtUtc, DateTimeOffset? NextAttemptAtUtc, Guid? LeaseId, string? ErrorCode

### Product — products

[src/GroupBuy.Domain/Models.cs:1](../src/GroupBuy.Domain/Models.cs#L1)

Guid SellerId, Guid CategoryId, string Name, string Slug, string Description, ProductType ProductType, ResourceStatus Status

### ProductVariant — product_variants

[src/GroupBuy.Domain/Models.cs:1](../src/GroupBuy.Domain/Models.cs#L1)

Guid SellerId, Guid ProductId, string SKU, string VariantName, UnitOfMeasure UnitOfMeasure, decimal UnitQuantity, string AttributesJson, decimal? InstantUnitPrice, bool IsActive

### SandboxReceipt — sandbox_payment_receipts

[src/GroupBuy.Domain/PhaseOne.cs:1](../src/GroupBuy.Domain/PhaseOne.cs#L1)

Guid LocalOrderId, string ProviderOrderId, long AmountMinor, string State, long RefundedMinor

### SandboxRefundReceipt — sandbox_refund_receipts

[src/GroupBuy.Domain/PhaseOne.cs:1](../src/GroupBuy.Domain/PhaseOne.cs#L1)

Guid RefundId, Guid LocalOrderId, long AmountMinor

### Seller — sellers

[src/GroupBuy.Domain/Models.cs:1](../src/GroupBuy.Domain/Models.cs#L1)

Guid OwnerUserId, string BusinessName, SellerType SellerType, SellerTradeType TradeType, string Description, string ContactEmail, string ContactPhone, VerificationStatus VerificationStatus, ResourceStatus Status, string? FssaiRegistrationNumber, DateTimeOffset? ReviewedAt, Guid? ReviewerUserId

### SellerLocation — seller_locations

[src/GroupBuy.Domain/Models.cs:1](../src/GroupBuy.Domain/Models.cs#L1)

Guid SellerId, string AddressLine1, string? AddressLine2, string Area, string City, string State, string PostalCode, decimal? Latitude, decimal? Longitude, bool IsPickupEnabled, bool IsActive

### SupportTicket — support_tickets

[src/GroupBuy.Domain/CustomerProfile.cs:1](../src/GroupBuy.Domain/CustomerProfile.cs#L1)

Guid CustomerId, string Category, string Subject, string Message, SupportTicketStatus Status, DateTimeOffset? ResolvedAtUtc

### User — users

[src/GroupBuy.Domain/Models.cs:1](../src/GroupBuy.Domain/Models.cs#L1)

string? Email, string? PhoneNumber, bool PhoneNumberVerified, bool EmailVerified, string DisplayName, AccountStatus Status

### UserConsent — user_consents

[src/GroupBuy.Infrastructure/CustomerAuthenticationDatabase.cs:1](../src/GroupBuy.Infrastructure/CustomerAuthenticationDatabase.cs#L1)

Guid Id, Guid UserId, string DocumentType, string DocumentVersion, DateTimeOffset AcceptedAtUtc

## Exact existing EF relationships, keys, unique/check constraints and indexes

Source configuration evidence, not migration commands. Global/standalone Identity overrides indexed afterward.

### AcceptedMfaCode

[src/GroupBuy.Infrastructure/Database.cs:134](../src/GroupBuy.Infrastructure/Database.cs#L134)

~~~csharp
b.Entity<AcceptedMfaCode>(e => {
            e.ToTable("admin_mfa_accepted_codes"); e.HasKey(x => new { x.UserId, x.CodeHash }); e.Property(x => x.CodeHash).HasMaxLength(64);
            e.HasOne<IdentityAccount>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        });
~~~

### AdminMfaChallenge

[src/GroupBuy.Infrastructure/Database.cs:128](../src/GroupBuy.Infrastructure/Database.cs#L128)

~~~csharp
b.Entity<AdminMfaChallenge>(e => {
            e.ToTable("admin_mfa_challenges", t => t.HasCheckConstraint("ck_mfa_attempts", "\"FailedAttempts\" BETWEEN 0 AND 5"));
            e.HasIndex(x => x.TokenHash).IsUnique(); e.Property(x => x.TokenHash).HasMaxLength(64); e.Property(x => x.SecurityStamp).HasMaxLength(256);
            e.HasIndex(x => new { x.UserId, x.ExpiresAtUtc });
            e.HasOne<IdentityAccount>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        });
~~~

### AuditLog

[src/GroupBuy.Infrastructure/Database.cs:95](../src/GroupBuy.Infrastructure/Database.cs#L95)

~~~csharp
b.Entity<AuditLog>(e => { e.ToTable("audit_logs"); e.Property(x => x.SafeMetadataJson).HasColumnType("jsonb"); e.HasOne<User>().WithMany().HasForeignKey(x => x.ActorUserId).OnDelete(DeleteBehavior.Restrict); e.HasIndex(x => new { x.TimestampUtc, x.Id }); });
~~~

### CampaignPriceTier

[src/GroupBuy.Infrastructure/PhaseOneDatabase.cs:28](../src/GroupBuy.Infrastructure/PhaseOneDatabase.cs#L28)

~~~csharp
b.Entity<CampaignPriceTier>(e=>{
            e.ToTable("campaign_price_tiers",t=>t.HasCheckConstraint("ck_tier_values","\"Quantity\" > 0 AND \"UnitPrice\" > 0"));
            e.HasOne<GroupBuyCampaign>().WithMany().HasForeignKey(x=>x.CampaignId).OnDelete(DeleteBehavior.Restrict);e.HasIndex(x=>new{x.CampaignId,x.Quantity}).IsUnique();
        });
~~~

### CatalogImage

[src/GroupBuy.Infrastructure/Database.CatalogImages.cs:11](../src/GroupBuy.Infrastructure/Database.CatalogImages.cs#L11)

~~~csharp
b.Entity<CatalogImage>(e => {
            e.ToTable("catalog_images", t => {
                t.HasCheckConstraint("ck_image_owner", "(\"Kind\" = 'product' AND \"SellerId\" IS NOT NULL AND \"ProductId\" IS NOT NULL AND \"CategoryId\" IS NULL) OR (\"Kind\" IN ('logo','banner') AND \"SellerId\" IS NOT NULL AND \"ProductId\" IS NULL AND \"CategoryId\" IS NULL) OR (\"Kind\" = 'category' AND \"CategoryId\" IS NOT NULL AND \"SellerId\" IS NULL AND \"ProductId\" IS NULL)");
                t.HasCheckConstraint("ck_image_bounds", "\"SortOrder\" BETWEEN 0 AND 9 AND \"Width\" BETWEEN 1 AND 4096 AND \"Height\" BETWEEN 1 AND 4096 AND \"ByteLength\" BETWEEN 1 AND 2097152");
            });
            e.Property(x => x.Kind).HasMaxLength(16); e.Property(x => x.StorageKey).HasMaxLength(40);
            e.Property(x => x.AltText).HasMaxLength(200); e.HasIndex(x => x.StorageKey).IsUnique();
            e.HasOne<Seller>().WithMany().HasForeignKey(x => x.SellerId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Product>().WithMany().HasForeignKey(x => new { x.SellerId, x.ProductId }).HasPrincipalKey(x => new { x.SellerId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Category>().WithMany().HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.ProductId, x.SortOrder }).IsUnique().HasFilter("\"IsActive\" AND \"Kind\" = 'product'");
            e.HasIndex(x => new { x.SellerId, x.Kind }).IsUnique().HasFilter("\"IsActive\" AND \"ProductId\" IS NULL AND \"CategoryId\" IS NULL");
            e.HasIndex(x => x.CategoryId).IsUnique().HasFilter("\"IsActive\" AND \"Kind\" = 'category'");
        });
~~~

### Category

[src/GroupBuy.Infrastructure/Database.cs:57](../src/GroupBuy.Infrastructure/Database.cs#L57)

~~~csharp
b.Entity<Category>(e => {
            e.ToTable("categories", t => t.HasCheckConstraint("ck_category_parent", "\"ParentCategoryId\" IS NULL OR \"ParentCategoryId\" <> \"Id\""));
            e.HasOne<Category>().WithMany().HasForeignKey(x => x.ParentCategoryId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => x.Slug).IsUnique(); e.HasIndex(x => new { x.IsActive, x.SortOrder, x.Id });
        });
~~~

### CustomerAddress

[src/GroupBuy.Infrastructure/Database.CustomerProfile.cs:13](../src/GroupBuy.Infrastructure/Database.CustomerProfile.cs#L13)

~~~csharp
b.Entity<CustomerAddress>(e =>
        {
            e.ToTable("customer_addresses");

            e.HasOne<User>()
                .WithMany()
                .HasForeignKey(x => x.CustomerId)
                .OnDelete(DeleteBehavior.Restrict);

            e.Property(x => x.CustomLabel)
                .HasMaxLength(40);

            e.Property(x => x.AddressCiphertext)
                .HasColumnType("text");

            e.HasIndex(x => new { x.CustomerId, x.CreatedAt, x.Id });

            e.HasIndex(x => new { x.CustomerId, x.IsDefault });

            e.HasIndex(x => x.CustomerId)
                .HasFilter("\"IsDefault\" = TRUE")
                .IsUnique();
        });
~~~

### CustomerChallenge

[src/GroupBuy.Infrastructure/CustomerAuthenticationDatabase.cs:34](../src/GroupBuy.Infrastructure/CustomerAuthenticationDatabase.cs#L34)

~~~csharp
b.Entity<CustomerChallenge>(e => {
            e.ToTable("customer_auth_challenges", t => t.HasCheckConstraint("ck_customer_challenge_attempts", "\"FailedAttempts\" BETWEEN 0 AND 5"));
            e.Property(x => x.Destination).HasMaxLength(254); e.Property(x => x.CodeHash).HasMaxLength(64);
            e.Property(x => x.Channel).HasMaxLength(16); e.Property(x => x.Purpose).HasMaxLength(16);
            e.HasIndex(x => new { x.Channel, x.Destination, x.CreatedAtUtc });
            e.HasOne<IdentityAccount>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        });
~~~

### CustomerInterest

[src/GroupBuy.Infrastructure/DiscoveryDatabase.cs:35](../src/GroupBuy.Infrastructure/DiscoveryDatabase.cs#L35)

~~~csharp
b.Entity<CustomerInterest>(e =>
        {
            e.ToTable("customer_interests", t => t.HasCheckConstraint("ck_interest_target", "\"ProductId\" IS NOT NULL OR \"DemandId\" IS NOT NULL"));
            e.HasOne<DiscoveryDemand>().WithMany().HasForeignKey(x => x.DemandId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<DiscoveryDemand>().WithMany().HasForeignKey(x => new { x.DemandId, x.ServiceArea }).HasPrincipalKey(x => new { x.Id, x.ServiceArea }).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.RequestedQuantity).HasPrecision(18, 3);
            e.Property(x => x.RequestedUnit).HasMaxLength(24);
            e.Property(x => x.RequirementText).HasMaxLength(500);
            e.Property(x => x.RequirementDetails).HasMaxLength(1000);
            e.ToTable("customer_interests", t => t.HasCheckConstraint("ck_interest_requirement", "(\"RequestedQuantity\" IS NULL AND \"RequestedUnit\" IS NULL) OR (\"RequestedQuantity\" IS NOT NULL AND \"RequestedUnit\" IS NOT NULL AND \"RequestedQuantity\" > 0 AND \"RequestedQuantity\" <= 1000000 AND \"RequestedUnit\" IN ('kg','l','piece','pack','household','project','hour','visit','square_metre'))"));
            e.HasIndex(x => new { x.CustomerId, x.CreatedAt, x.Id });
            e.HasIndex(x => new { x.CustomerId, x.DemandId }).IsUnique().HasFilter("\"DemandId\" IS NOT NULL");
        });
~~~

[src/GroupBuy.Infrastructure/PhaseOneDatabase.cs:22](../src/GroupBuy.Infrastructure/PhaseOneDatabase.cs#L22)

~~~csharp
b.Entity<CustomerInterest>(e=>{
            e.ToTable("customer_interests",t=>t.HasCheckConstraint("ck_interest_quantity","\"DesiredQuantity\" > 0 AND \"DesiredQuantity\" <= 1000000"));
            e.HasOne<User>().WithMany().HasForeignKey(x=>x.CustomerId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Product>().WithMany().HasForeignKey(x=>x.ProductId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x=>x.ServiceArea).HasMaxLength(80);e.HasIndex(x=>new{x.CustomerId,x.ProductId,x.ServiceArea}).IsUnique();e.HasIndex(x=>new{x.ServiceArea,x.Active,x.UpdatedAt});
        });
~~~

### DataProtectionKey

[src/GroupBuy.Infrastructure/DataProtectionDatabase.cs:11](../src/GroupBuy.Infrastructure/DataProtectionDatabase.cs#L11)

~~~csharp
b.Entity<DataProtectionKey>(e => {
            e.ToTable("data_protection_keys");
            e.Property(x => x.FriendlyName).HasMaxLength(200);
            e.Property(x => x.Xml).HasColumnType("text");
        });
~~~

### DiscoveryDemand

[src/GroupBuy.Infrastructure/DiscoveryDatabase.cs:11](../src/GroupBuy.Infrastructure/DiscoveryDatabase.cs#L11)

~~~csharp
b.Entity<DiscoveryDemand>(e =>
        {
            e.ToTable("discovery_demands", t =>
            {
                t.HasCheckConstraint("ck_demand_type", "\"DemandType\" IN (0,1)");
                t.HasCheckConstraint("ck_demand_lifecycle", "NOT \"IsCancelled\" OR NOT \"IsOpen\"");
                t.HasCheckConstraint("ck_demand_product_type", "\"ProductId\" IS NULL OR (\"DemandType\" = 0 AND \"NormalizedTitle\" = '')");
            });
            e.Ignore(x => x.Status);
            e.Property(x => x.LegacyIdentity).HasDefaultValue(true);
            e.Property(x => x.ClosureReason).HasMaxLength(500);
            e.HasOne<Product>().WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<User>().WithMany().HasForeignKey(x => x.CreatedBy).OnDelete(DeleteBehavior.Restrict);
            e.HasAlternateKey(x => new { x.Id, x.ServiceArea });
            e.HasIndex(x => new { x.Id, x.ProductId, x.ServiceArea }).IsUnique();
            e.Property(x => x.Title).HasMaxLength(100); e.Property(x => x.NormalizedTitle).HasMaxLength(100);
            e.Property(x => x.ServiceArea).HasMaxLength(80);
            e.HasOne<Category>().WithMany().HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.NormalizedTitle, x.ServiceArea }).IsUnique().HasFilter("\"LegacyIdentity\"");
            e.HasIndex(x => new { x.DemandType, x.CategoryId, x.ProductId, x.NormalizedTitle, x.ServiceArea }).IsUnique().AreNullsDistinct(false);
            e.HasIndex(x => new { x.ProductId, x.ServiceArea }).IsUnique().HasFilter("\"ProductId\" IS NOT NULL");
            e.HasIndex(x => new { x.ServiceArea, x.IsOpen, x.DemandType, x.CreatedAt, x.Id });
            e.HasIndex(x => new { x.CreatedBy, x.CreatedAt, x.Id });
        });
~~~

### GroupBuyCampaign

[src/GroupBuy.Infrastructure/Database.cs:74](../src/GroupBuy.Infrastructure/Database.cs#L74)

~~~csharp
b.Entity<GroupBuyCampaign>(e => {
            e.ToTable("group_buy_campaigns", t => {
                t.HasCheckConstraint("ck_campaign_prices", "\"GroupUnitPrice\" > 0 AND \"ReferenceUnitPrice\" >= \"GroupUnitPrice\"");
                t.HasCheckConstraint("ck_campaign_capacity", "\"TargetQuantity\" > 0 AND \"ReservedQuantity\" >= 0 AND \"ReservedQuantity\" <= \"TargetQuantity\"");
                t.HasCheckConstraint("ck_campaign_limits", "\"MinimumReservationQuantity\" > 0 AND \"MaximumReservationQuantity\" >= \"MinimumReservationQuantity\" AND \"MaximumReservationQuantity\" <= \"TargetQuantity\"");
                t.HasCheckConstraint("ck_campaign_dates", "\"ExpiresAtUtc\" > \"StartsAtUtc\"");
            });
            e.HasOne<Seller>().WithMany().HasForeignKey(x => x.SellerId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<ProductVariant>().WithMany().HasForeignKey(x => new { x.SellerId, x.ProductVariantId }).HasPrincipalKey(x => new { x.SellerId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<SellerLocation>().WithMany().HasForeignKey(x => new { x.SellerId, x.SellerLocationId }).HasPrincipalKey(x => new { x.SellerId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.RowVersion).IsRowVersion(); e.Ignore(x => x.Progress);
            e.HasIndex(x => new { x.Status, x.ExpiresAtUtc, x.Id }); e.HasIndex(x => new { x.SellerId, x.Id });
        });
~~~

[src/GroupBuy.Infrastructure/Database.cs:121](../src/GroupBuy.Infrastructure/Database.cs#L121)

~~~csharp
b.Entity<GroupBuyCampaign>(e => {
            e.HasAlternateKey(x => new { x.SellerId, x.Id });
            e.ToTable("group_buy_campaigns", t => t.HasCheckConstraint("ck_campaign_commitments", "\"CommittedQuantity\" >= 0 AND \"FulfilledQuantity\" >= 0 AND \"CommittedQuantity\" + \"FulfilledQuantity\" <= \"TargetQuantity\" AND \"WorkerFailureCount\" >= 0"));
            e.Property(x => x.DecisionReason).HasMaxLength(500); e.Property(x => x.DecisionKey).HasMaxLength(100); e.Property(x => x.WorkerErrorCode).HasMaxLength(100);
            e.HasOne<User>().WithMany().HasForeignKey(x => x.DecisionActorId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.Status, x.ConfirmationDeadlineUtc }); e.HasIndex(x => new { x.Status, x.PickupDeadlineUtc });
        });
~~~

[src/GroupBuy.Infrastructure/GroupDealDatabase.cs:9](../src/GroupBuy.Infrastructure/GroupDealDatabase.cs#L9)

~~~csharp
b.Entity<GroupBuyCampaign>(e =>
        {
            e.Property(c => c.OfferTerms).HasMaxLength(4000);
            e.HasOne<DiscoveryDemand>().WithMany().HasForeignKey(c => new { c.OriginatingDemandId, c.ServiceArea })
                .HasPrincipalKey(d => new { d.Id, d.ServiceArea }).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(c => new { c.OriginatingDemandId, c.Status, c.Id });
        });
~~~

[src/GroupBuy.Infrastructure/PhaseOneDatabase.cs:32](../src/GroupBuy.Infrastructure/PhaseOneDatabase.cs#L32)

~~~csharp
b.Entity<GroupBuyCampaign>(e=>{e.Property(x=>x.ServiceArea).HasMaxLength(80);e.ToTable("group_buy_campaigns",t=>t.HasCheckConstraint("ck_phase_one_campaign","\"ExtensionCount\" BETWEEN 0 AND 1 AND (\"FinalUnitPrice\" IS NULL OR \"FinalUnitPrice\" > 0)"));});
~~~

### GroupBuyReservation

[src/GroupBuy.Infrastructure/Database.cs:87](../src/GroupBuy.Infrastructure/Database.cs#L87)

~~~csharp
b.Entity<GroupBuyReservation>(e => {
            e.ToTable("group_buy_reservations", t => { t.HasCheckConstraint("ck_reservation_quantity", "\"Quantity\" > 0"); t.HasCheckConstraint("ck_reservation_price", "\"UnitPriceSnapshot\" > 0 AND \"TotalPriceSnapshot\" = round(\"Quantity\" * \"UnitPriceSnapshot\", 2)"); });
            e.HasOne<GroupBuyCampaign>().WithMany().HasForeignKey(x => x.CampaignId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<User>().WithMany().HasForeignKey(x => x.CustomerUserId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.IdempotencyKey).HasMaxLength(100);
            e.HasIndex(x => new { x.CampaignId, x.CustomerUserId, x.IdempotencyKey }).IsUnique();
            e.HasIndex(x => new { x.CustomerUserId, x.CreatedAt, x.Id }); e.HasIndex(x => new { x.CampaignId, x.Status });
        });
~~~

### InstantOrder

[src/GroupBuy.Infrastructure/Database.InstantOrders.cs:12](../src/GroupBuy.Infrastructure/Database.InstantOrders.cs#L12)

~~~csharp
b.Entity<InstantOrder>(e =>
        {
            e.ToTable("instant_orders", t =>
            {
                t.HasCheckConstraint(
                    "ck_instant_order_quantity",
                    "\"Quantity\" > 0");

                t.HasCheckConstraint(
                    "ck_instant_order_amount",
                    "\"UnitPriceSnapshot\" > 0 AND \"TotalAmount\" > 0");

                t.HasCheckConstraint(
                    "ck_instant_order_status",
                    "\"Status\" BETWEEN 0 AND 7");
            });

            e.HasKey(x => x.Id);
            e.Property(x => x.PickupTokenHash).HasMaxLength(64);
            e.Property(x => x.PickupCodeHash).HasMaxLength(64);

            e.Property(x => x.Currency)
                .HasMaxLength(3)
                .IsRequired();

            e.Property(x => x.IdempotencyKey)
                .HasMaxLength(100)
                .IsRequired();

            e.Property(x => x.Quantity)
                .HasPrecision(18, 3);

            e.Property(x => x.UnitPriceSnapshot)
                .HasPrecision(18, 2);

            e.Property(x => x.TotalAmount)
                .HasPrecision(18, 2);

            e.HasOne<User>()
                .WithMany()
                .HasForeignKey(x => x.CustomerId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne<Seller>()
                .WithMany()
                .HasForeignKey(x => x.SellerId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne<ProductVariant>()
                .WithMany()
                .HasForeignKey(x => new
                {
                    x.SellerId,
                    Id = x.ProductVariantId
                })
                .HasPrincipalKey(x => new
                {
                    x.SellerId,
                    x.Id
                })
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne<SellerLocation>()
                .WithMany()
                .HasForeignKey(x => new { x.SellerId, x.SellerLocationId }).HasPrincipalKey(x => new { x.SellerId, x.Id })
                .OnDelete(DeleteBehavior.Restrict);

            e.HasIndex(x => new
            {
                x.CustomerId,
                x.IdempotencyKey
            }).IsUnique();

            e.HasIndex(x => new
            {
                x.ProductVariantId,
                x.Status,
                x.ExpiresAtUtc
            });

            e.HasIndex(x => new
            {
                x.CustomerId,
                x.CreatedAt
            });

            e.HasIndex(x => new
            {
                x.SellerId,
                x.Status,
                x.CreatedAt
            });
        });
~~~

### InternalNotification

[src/GroupBuy.Infrastructure/Database.cs:116](../src/GroupBuy.Infrastructure/Database.cs#L116)

~~~csharp
b.Entity<InternalNotification>(e => {
            e.ToTable("internal_notifications"); e.HasIndex(x => x.DeduplicationKey).IsUnique(); e.Property(x => x.DeduplicationKey).HasMaxLength(180);
            e.HasIndex(x => new { x.RecipientUserId, x.CreatedAtUtc, x.Id });
            e.HasOne<User>().WithMany().HasForeignKey(x => x.RecipientUserId).OnDelete(DeleteBehavior.Restrict);
        });
~~~

### Inventory

[src/GroupBuy.Infrastructure/Database.cs:96](../src/GroupBuy.Infrastructure/Database.cs#L96)

~~~csharp
b.Entity<Inventory>(e => {
            e.ToTable("inventory", t => t.HasCheckConstraint("ck_inventory_available", "\"AvailableQuantity\" BETWEEN 0 AND 1000000 AND \"Version\" >= 0"));
            e.HasIndex(x => x.ProductVariantId).IsUnique(); e.HasIndex(x => new { x.SellerId, x.Id });
            e.HasOne<Seller>().WithMany().HasForeignKey(x => x.SellerId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<ProductVariant>().WithMany().HasForeignKey(x => new { x.SellerId, x.ProductVariantId }).HasPrincipalKey(x => new { x.SellerId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.Version).IsConcurrencyToken();
        });
~~~

### OrderFulfillment

[src/GroupBuy.Infrastructure/PhaseOneDatabase.cs:51](../src/GroupBuy.Infrastructure/PhaseOneDatabase.cs#L51)

~~~csharp
b.Entity<OrderFulfillment>(e=>{
            e.ToTable("order_fulfillments",t=>t.HasCheckConstraint("ck_fulfillment_values","\"State\" BETWEEN 0 AND 10 AND \"FailedAttempts\" BETWEEN 0 AND 5 AND \"CodeVersion\" >= 0"));
            e.HasOne<PaymentOrder>().WithMany().HasForeignKey(x=>x.PaymentOrderId).OnDelete(DeleteBehavior.Restrict);e.HasOne<PickupRecord>().WithMany().HasForeignKey(x=>x.PickupId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<User>().WithMany().HasForeignKey(x=>x.VerifiedBy).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x=>x.PaymentOrderId).IsUnique();e.HasIndex(x=>x.PickupId).IsUnique();e.Property(x=>x.TokenHash).HasMaxLength(64);e.Property(x=>x.BackupCodeHash).HasMaxLength(64);e.Property(x=>x.ExceptionReason).HasMaxLength(300);e.HasIndex(x=>x.TokenHash).IsUnique();e.HasIndex(x=>new{x.State,x.UpdatedAt});
        });
~~~

### PaymentOrder

[src/GroupBuy.Infrastructure/PhaseOneDatabase.cs:33](../src/GroupBuy.Infrastructure/PhaseOneDatabase.cs#L33)

~~~csharp
b.Entity<PaymentOrder>(e=>{
            e.ToTable("payment_orders",t=>{
                t.HasCheckConstraint("ck_payment_amounts","\"Quantity\" > 0 AND \"MaximumUnitPrice\" > 0 AND \"MaximumAmountMinor\" > 0 AND \"DeliveryFeeMinor\" >= 0 AND \"RefundedMinor\" BETWEEN 0 AND \"MaximumAmountMinor\" AND (\"FinalAmountMinor\" IS NULL OR \"FinalAmountMinor\" BETWEEN 0 AND \"MaximumAmountMinor\")");
                t.HasCheckConstraint("ck_payment_state","\"State\" BETWEEN 0 AND 7 AND \"FulfillmentMode\" BETWEEN 0 AND 1 AND \"Attempts\" >= 0");
            });
            e.HasOne<GroupBuyCampaign>().WithMany().HasForeignKey(x=>x.CampaignId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<User>().WithMany().HasForeignKey(x=>x.CustomerId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<GroupBuyReservation>().WithMany().HasForeignKey(x=>x.ReservationId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x=>x.IdempotencyKey).HasMaxLength(100);e.Property(x=>x.Provider).HasMaxLength(24);e.Property(x=>x.ProviderOrderId).HasMaxLength(100);e.Property(x=>x.ProviderPaymentId).HasMaxLength(100);e.Property(x=>x.AddressCiphertext).HasMaxLength(12000);e.Property(x=>x.AddressDigest).HasMaxLength(64);e.Property(x=>x.ErrorCode).HasMaxLength(80);
            e.HasIndex(x=>new{x.CustomerId,x.CampaignId,x.IdempotencyKey}).IsUnique();e.HasIndex(x=>new{x.Provider,x.ProviderOrderId}).IsUnique();e.HasIndex(x=>new{x.Provider,x.ProviderPaymentId}).IsUnique();e.HasIndex(x=>x.ReservationId).IsUnique();e.HasIndex(x=>new{x.State,x.RetryAtUtc,x.ExpiresAtUtc});e.HasIndex(x=>new{x.CampaignId,x.State});
        });
~~~

### PaymentRefund

[src/GroupBuy.Infrastructure/PhaseOneDatabase.cs:47](../src/GroupBuy.Infrastructure/PhaseOneDatabase.cs#L47)

~~~csharp
b.Entity<PaymentRefund>(e=>{
            e.ToTable("payment_refunds",t=>t.HasCheckConstraint("ck_refund_values","\"AmountMinor\" > 0 AND \"Attempts\" >= 0 AND \"State\" BETWEEN 0 AND 3"));
            e.HasOne<PaymentOrder>().WithMany().HasForeignKey(x=>x.PaymentOrderId).OnDelete(DeleteBehavior.Restrict);e.Property(x=>x.Reason).HasMaxLength(60);e.Property(x=>x.ErrorCode).HasMaxLength(80);e.HasIndex(x=>new{x.PaymentOrderId,x.Reason}).IsUnique();e.HasIndex(x=>new{x.State,x.RetryAtUtc});
        });
~~~

### PaymentWebhook

[src/GroupBuy.Infrastructure/PhaseOneDatabase.cs:44](../src/GroupBuy.Infrastructure/PhaseOneDatabase.cs#L44)

~~~csharp
b.Entity<PaymentWebhook>(e=>{
            e.ToTable("payment_webhooks");e.Property(x=>x.Provider).HasMaxLength(24);e.Property(x=>x.EventId).HasMaxLength(120);e.Property(x=>x.PayloadHash).HasMaxLength(64);e.Property(x=>x.ProviderOrderId).HasMaxLength(100);e.HasIndex(x=>new{x.Provider,x.EventId}).IsUnique();
        });
~~~

### PhonePePaymentLink

[src/GroupBuy.Infrastructure/Database.PhonePePaymentLinks.cs:14](../src/GroupBuy.Infrastructure/Database.PhonePePaymentLinks.cs#L14)

~~~csharp
b.Entity<PhonePePaymentLink>(e =>
        {
            e.ToTable("phonepe_payment_links", t =>
            {
                t.HasCheckConstraint(
                    "ck_phonepe_link_order_type",
                    """
                    (
                        ("PaymentOrderId" IS NOT NULL AND
                         "InstantOrderId" IS NULL)
                        OR
                        ("PaymentOrderId" IS NULL AND
                         "InstantOrderId" IS NOT NULL)
                    )
                    """);

                t.HasCheckConstraint(
                    "ck_phonepe_link_amount",
                    "\"ExpectedAmountMinor\" >= 100");

                t.HasCheckConstraint(
                    "ck_phonepe_link_currency",
                    "\"Currency\" = 'INR'");

                t.HasCheckConstraint(
                    "ck_phonepe_link_environment",
                    "\"Environment\" IN ('UAT', 'PRODUCTION')");

                t.HasCheckConstraint(
                    "ck_phonepe_link_references",
                    """
                    length(trim("MerchantAccountId")) > 0
                    AND
                    length(trim("MerchantOrderId")) > 0
                    """);

                t.HasCheckConstraint(
                    "ck_phonepe_link_provider_creation",
                    """
                    ("ProviderOrderId" IS NULL) =
                    ("ProviderOrderCreatedAtUtc" IS NULL)
                    """);

                t.HasCheckConstraint(
                    "ck_phonepe_link_checkout_state",
                    """
                    "CheckoutState" BETWEEN 0 AND 4
                    """);

                t.HasCheckConstraint(
                    "ck_phonepe_link_initiation_started",
                    """
                    "CheckoutState" NOT IN (1, 2, 3)
                    OR
                    "InitiationStartedAtUtc" IS NOT NULL
                    """);

                t.HasCheckConstraint(
                    "ck_phonepe_link_checkout_ready",
                    """
                    "CheckoutState" <> 2
                    OR
                    (
                        "ProviderOrderId" IS NOT NULL
                        AND
                        "CheckoutUrl" IS NOT NULL
                        AND
                        length(trim("CheckoutUrl")) > 0
                        AND
                        "CheckoutExpiresAtUtc" IS NOT NULL
                        AND
                        "InitiationCompletedAtUtc" IS NOT NULL
                    )
                    """);

                t.HasCheckConstraint(
                    "ck_phonepe_link_checkout_url_expiry",
                    """
                    ("CheckoutUrl" IS NULL) =
                    ("CheckoutExpiresAtUtc" IS NULL)
                    """);

                t.HasCheckConstraint(
                    "ck_phonepe_link_initiation_chronology",
                    """
                    "InitiationCompletedAtUtc" IS NULL
                    OR
                    (
                        "InitiationStartedAtUtc" IS NOT NULL
                        AND
                        "InitiationCompletedAtUtc" >=
                            "InitiationStartedAtUtc"
                    )
                    """);
            });

            e.HasKey(x => x.Id);

            e.Property(x => x.Environment)
                .HasMaxLength(16)
                .IsRequired();

            e.Property(x => x.MerchantAccountId)
                .HasMaxLength(128)
                .IsRequired();

            e.Property(x => x.MerchantOrderId)
                .HasMaxLength(63)
                .IsRequired();

            e.Property(x => x.ProviderOrderId)
                .HasMaxLength(128);

            e.Property(x => x.Currency)
                .HasMaxLength(3)
                .IsRequired();

            e.Property(x => x.CheckoutState)
                .HasConversion<int>()
                .HasDefaultValue(
                    PhonePeCheckoutState.NotStarted)
                .IsConcurrencyToken()
                .IsRequired();

            e.Property(x => x.CheckoutUrl)
                .HasMaxLength(4096);

            e.Property(x => x.CheckoutExpiresAtUtc);

            e.Property(x => x.InitiationStartedAtUtc);

            e.Property(x => x.InitiationCompletedAtUtc);

            e.HasOne<PaymentOrder>()
                .WithMany()
                .HasForeignKey(x => x.PaymentOrderId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne<InstantOrder>()
                .WithMany()
                .HasForeignKey(x => x.InstantOrderId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasIndex(x => new
            {
                x.Environment,
                x.MerchantAccountId,
                x.MerchantOrderId
            }).IsUnique();

            e.HasIndex(x => new
            {
                x.Environment,
                x.MerchantAccountId,
                x.ProviderOrderId
            }).IsUnique();

            e.HasIndex(x => x.PaymentOrderId)
                .IsUnique();

            e.HasIndex(x => x.InstantOrderId)
                .IsUnique();

            e.HasIndex(x => new
            {
                x.CheckoutState,
                x.InitiationStartedAtUtc
            });

            e.HasIndex(x => new
            {
                x.CheckoutState,
                x.CheckoutExpiresAtUtc
            });
        });
~~~

### PhonePeRefundLink

[src/GroupBuy.Infrastructure/Database.PhonePeRefundLinks.cs:14](../src/GroupBuy.Infrastructure/Database.PhonePeRefundLinks.cs#L14)

~~~csharp
b.Entity<PhonePeRefundLink>(e =>
        {
            e.ToTable("phonepe_refund_links", t =>
            {
                t.HasCheckConstraint(
                    "ck_phonepe_refund_amount",
                    "\"AmountMinor\" > 0");

                t.HasCheckConstraint(
                    "ck_phonepe_refund_status",
                    "\"Status\" BETWEEN 0 AND 3");

                t.HasCheckConstraint(
                    "ck_phonepe_refund_completed",
                    """
                    ("Status" = 2) =
                    ("CompletedAtUtc" IS NOT NULL)
                    """);

                t.HasCheckConstraint(
                    "ck_phonepe_refund_reference",
                    """
                    length(trim("MerchantRefundId")) > 0
                    AND
                    length(trim("IdempotencyKey")) > 0
                    """);

                t.HasCheckConstraint(
                    "ck_phonepe_refund_completed_reference",
                    """
                    "Status" <> 2
                    OR
                    (
                        "ProviderRefundId" IS NOT NULL
                        AND
                        length(trim("ProviderRefundId")) > 0
                    )
                    """);
            });

            e.HasKey(x => x.Id);

            e.Property(x => x.MerchantRefundId)
                .HasMaxLength(63)
                .IsRequired();

            e.Property(x => x.ProviderRefundId)
                .HasMaxLength(128);

            e.Property(x => x.Reason)
                .HasMaxLength(200)
                .IsRequired();

            e.Property(x => x.IdempotencyKey)
                .HasMaxLength(100)
                .IsRequired();

            e.Property(x => x.Status)
                .IsConcurrencyToken();

            e.HasOne<PhonePePaymentLink>()
                .WithMany()
                .HasForeignKey(
                    x => x.PhonePePaymentLinkId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne<PaymentRefund>()
                .WithMany()
                .HasForeignKey(
                    x => x.PaymentRefundId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasIndex(x => x.MerchantRefundId)
                .IsUnique();

            e.HasIndex(x => x.PaymentRefundId)
                .IsUnique();

            e.HasIndex(x => new
            {
                x.PhonePePaymentLinkId,
                x.IdempotencyKey
            }).IsUnique();

            e.HasIndex(x => new
            {
                x.PhonePePaymentLinkId,
                x.ProviderRefundId
            }).IsUnique();

            e.HasIndex(x => new
            {
                x.Status,
                x.CreatedAtUtc
            });
        });
~~~

### PhonePeWebhookInbox

[src/GroupBuy.Infrastructure/Database.PhonePeWebhookInbox.cs:14](../src/GroupBuy.Infrastructure/Database.PhonePeWebhookInbox.cs#L14)

~~~csharp
b.Entity<PhonePeWebhookInbox>(e =>
        {
            e.ToTable("phonepe_webhook_inbox", t =>
            {
                t.HasCheckConstraint(
                    "ck_phonepe_webhook_status",
                    "\"ProcessingStatus\" BETWEEN 0 AND 3");

                t.HasCheckConstraint(
                    "ck_phonepe_webhook_attempts",
                    "\"AttemptCount\" >= 0");

                t.HasCheckConstraint(
                    "ck_phonepe_webhook_reference",
                    "\"MerchantOrderId\" IS NOT NULL OR " +
                    "\"MerchantRefundId\" IS NOT NULL");

                t.HasCheckConstraint(
                    "ck_phonepe_webhook_lease",
                    "(\"ProcessingStatus\" = 1) = " +
                    "(\"LeaseToken\" IS NOT NULL AND " +
                    "\"LockedUntilUtc\" IS NOT NULL) AND " +
                    "(\"LeaseToken\" IS NULL) = " +
                    "(\"LockedUntilUtc\" IS NULL)");

                t.HasCheckConstraint(
                    "ck_phonepe_webhook_processed",
                    "(\"ProcessingStatus\" = 2) = " +
                    "(\"ProcessedAtUtc\" IS NOT NULL)");
            });

            e.HasKey(x => x.Id);

            e.Property(x => x.EventType)
                .HasMaxLength(100)
                .IsRequired();

            e.Property(x => x.DeduplicationKey)
                .HasMaxLength(64)
                .IsRequired();

            e.Property(x => x.MerchantOrderId)
                .HasMaxLength(63);

            e.Property(x => x.MerchantRefundId)
                .HasMaxLength(63);

            e.Property(x => x.ProviderReferenceId)
                .HasMaxLength(128);

            e.Property(x => x.LastError)
                .HasMaxLength(200);

            e.Property(x => x.LeaseToken)
                .IsConcurrencyToken();

            e.HasIndex(x => x.DeduplicationKey)
                .IsUnique();

            e.HasIndex(x => new
            {
                x.ProcessingStatus,
                x.NextRetryAtUtc,
                x.ReceivedAtUtc
            });

            e.HasIndex(x => new
            {
                x.ProcessingStatus,
                x.LockedUntilUtc
            });

            e.HasIndex(x => x.MerchantOrderId);

            e.HasIndex(x => x.MerchantRefundId);
        });
~~~

### PickupRecord

[src/GroupBuy.Infrastructure/Database.cs:103](../src/GroupBuy.Infrastructure/Database.cs#L103)

~~~csharp
b.Entity<PickupRecord>(e => {
            e.ToTable("pickup_records", t => {
                t.HasCheckConstraint("ck_pickup_status", "\"Status\" BETWEEN 0 AND 4 AND \"PaymentPolicy\" IN (0, 1) AND \"FailedAttempts\" >= 0");
                t.HasCheckConstraint("ck_pickup_collected", "(\"Status\" = 2) = (\"CollectedAtUtc\" IS NOT NULL AND \"CollectedByUserId\" IS NOT NULL)");
            });
            e.HasIndex(x => x.ReservationId).IsUnique(); e.HasIndex(x => new { x.CustomerUserId, x.Id });
            e.HasIndex(x => new { x.SellerId, x.Status, x.Id }); e.HasIndex(x => new { x.CampaignId, x.Status, x.DeadlineUtc });
            e.Property(x => x.CodeHash).HasMaxLength(64);
            e.HasOne<GroupBuyReservation>().WithMany().HasForeignKey(x => x.ReservationId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<GroupBuyCampaign>().WithMany().HasForeignKey(x => new { x.SellerId, x.CampaignId }).HasPrincipalKey(x => new { x.SellerId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<User>().WithMany().HasForeignKey(x => x.CustomerUserId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<User>().WithMany().HasForeignKey(x => x.CollectedByUserId).OnDelete(DeleteBehavior.Restrict);
        });
~~~

### PilotJob

[src/GroupBuy.Infrastructure/PhaseOneDatabase.cs:17](../src/GroupBuy.Infrastructure/PhaseOneDatabase.cs#L17)

~~~csharp
b.Entity<PilotJob>(e=>{
            e.ToTable("pilot_jobs",t=>t.HasCheckConstraint("ck_pilot_job_retry","\"Attempts\" >= 0 AND \"CycleAttempts\" BETWEEN 0 AND 10 AND \"RetryCount\" >= 0 AND \"State\" BETWEEN 0 AND 4"));
            e.Property(x=>x.Stage).HasMaxLength(60);e.Property(x=>x.ErrorCode).HasMaxLength(80);
            e.HasIndex(x=>new{x.Stage,x.ItemId}).IsUnique();e.HasIndex(x=>new{x.State,x.NextAttemptAtUtc});
        });
~~~

### Product

[src/GroupBuy.Infrastructure/Database.cs:62](../src/GroupBuy.Infrastructure/Database.cs#L62)

~~~csharp
b.Entity<Product>(e => {
            e.ToTable("products"); e.HasOne<Seller>().WithMany().HasForeignKey(x => x.SellerId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Category>().WithMany().HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.Restrict);
            e.HasAlternateKey(x => new { x.SellerId, x.Id });
            e.HasIndex(x => new { x.SellerId, x.Slug }).IsUnique(); e.HasIndex(x => new { x.Status, x.Id });
        });
~~~

### ProductVariant

[src/GroupBuy.Infrastructure/Database.cs:68](../src/GroupBuy.Infrastructure/Database.cs#L68)

~~~csharp
b.Entity<ProductVariant>(e => {
            e.ToTable("product_variants", t => { t.HasCheckConstraint("ck_variant_quantity", "\"UnitQuantity\" > 0"); t.HasCheckConstraint("ck_variant_instant_price", "\"InstantUnitPrice\" IS NULL OR \"InstantUnitPrice\" > 0"); });
            e.HasAlternateKey(x => new { x.SellerId, x.Id });
            e.HasOne<Product>().WithMany().HasForeignKey(x => new { x.SellerId, x.ProductId }).HasPrincipalKey(x => new { x.SellerId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => x.SKU).IsUnique(); e.Property(x => x.AttributesJson).HasColumnType("jsonb");
        });
~~~

### SandboxReceipt

[src/GroupBuy.Infrastructure/PhaseOneDatabase.cs:57](../src/GroupBuy.Infrastructure/PhaseOneDatabase.cs#L57)

~~~csharp
b.Entity<SandboxReceipt>(e=>{e.ToTable("sandbox_payment_receipts",t=>t.HasCheckConstraint("ck_sandbox_amount","\"AmountMinor\" > 0 AND \"RefundedMinor\" BETWEEN 0 AND \"AmountMinor\""));e.HasIndex(x=>x.LocalOrderId).IsUnique();e.HasIndex(x=>x.ProviderOrderId).IsUnique();e.Property(x=>x.ProviderOrderId).HasMaxLength(100);e.Property(x=>x.State).HasMaxLength(24);});
~~~

### SandboxRefundReceipt

[src/GroupBuy.Infrastructure/PhaseOneDatabase.cs:58](../src/GroupBuy.Infrastructure/PhaseOneDatabase.cs#L58)

~~~csharp
b.Entity<SandboxRefundReceipt>(e=>{e.ToTable("sandbox_refund_receipts");e.HasIndex(x=>x.RefundId).IsUnique();e.HasOne<SandboxReceipt>().WithMany().HasForeignKey(x=>x.LocalOrderId).HasPrincipalKey(x=>x.LocalOrderId).OnDelete(DeleteBehavior.Restrict);});
~~~

### Seller

[src/GroupBuy.Infrastructure/Database.cs:48](../src/GroupBuy.Infrastructure/Database.cs#L48)

~~~csharp
b.Entity<Seller>(e => {
            e.ToTable("sellers", t => t.HasCheckConstraint("ck_seller_trade_type", "\"TradeType\" IN (0, 1)")); e.Property(x => x.TradeType).HasDefaultValue(SellerTradeType.Retailer); e.HasOne<User>().WithMany().HasForeignKey(x => x.OwnerUserId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<User>().WithMany().HasForeignKey(x => x.ReviewerUserId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => x.OwnerUserId).IsUnique(); e.HasIndex(x => new { x.VerificationStatus, x.Id });
        });
~~~

### SellerLocation

[src/GroupBuy.Infrastructure/Database.cs:53](../src/GroupBuy.Infrastructure/Database.cs#L53)

~~~csharp
b.Entity<SellerLocation>(e => {
            e.ToTable("seller_locations", t => { t.HasCheckConstraint("ck_location_latitude", "\"Latitude\" BETWEEN -90 AND 90"); t.HasCheckConstraint("ck_location_longitude", "\"Longitude\" BETWEEN -180 AND 180"); });
            e.HasOne<Seller>().WithMany().HasForeignKey(x => x.SellerId).OnDelete(DeleteBehavior.Restrict); e.HasAlternateKey(x => new { x.SellerId, x.Id });
        });
~~~

### SupportTicket

[src/GroupBuy.Infrastructure/Database.CustomerProfile.cs:37](../src/GroupBuy.Infrastructure/Database.CustomerProfile.cs#L37)

~~~csharp
b.Entity<SupportTicket>(e =>
        {
            e.ToTable("support_tickets");

            e.HasOne<User>()
                .WithMany()
                .HasForeignKey(x => x.CustomerId)
                .OnDelete(DeleteBehavior.Restrict);

            e.Property(x => x.Category)
                .HasMaxLength(50);

            e.Property(x => x.Subject)
                .HasMaxLength(120);

            e.Property(x => x.Message)
                .HasMaxLength(2000);

            e.HasIndex(x => new { x.CustomerId, x.CreatedAt, x.Id });

            e.HasIndex(x => new { x.Status, x.CreatedAt, x.Id });
        });
~~~

### User

[src/GroupBuy.Infrastructure/Database.cs:43](../src/GroupBuy.Infrastructure/Database.cs#L43)

~~~csharp
b.Entity<User>(e => {
            e.ToTable("users"); e.HasOne<IdentityAccount>().WithOne().HasForeignKey<User>(x => x.Id).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => x.Email).IsUnique(); e.HasIndex(x => x.PhoneNumber).IsUnique();
            e.Property(x => x.Email).HasMaxLength(254); e.Property(x => x.PhoneNumber).HasMaxLength(16); e.Property(x => x.DisplayName).HasMaxLength(100);
        });
~~~

### UserConsent

[src/GroupBuy.Infrastructure/CustomerAuthenticationDatabase.cs:41](../src/GroupBuy.Infrastructure/CustomerAuthenticationDatabase.cs#L41)

~~~csharp
b.Entity<UserConsent>(e => {
            e.ToTable("user_consents"); e.Property(x => x.DocumentType).HasMaxLength(32); e.Property(x => x.DocumentVersion).HasMaxLength(100);
            e.HasIndex(x => new { x.UserId, x.DocumentType, x.DocumentVersion }).IsUnique();
            e.HasOne<IdentityAccount>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        });
~~~

## Additional global/Identity configuration

- [src/GroupBuy.Infrastructure/CustomerAuthenticationDatabase.cs:33](../src/GroupBuy.Infrastructure/CustomerAuthenticationDatabase.cs#L33): b.Entity<IdentityAccount>().HasIndex(x => x.PhoneNumber).IsUnique();
- [src/GroupBuy.Infrastructure/Database.cs:13](../src/GroupBuy.Infrastructure/Database.cs#L13): public sealed partial class MarketplaceDb(DbContextOptions<MarketplaceDb> options) : IdentityDbContext<IdentityAccount, IdentityRole<Guid>, Guid>(options)
- [src/GroupBuy.Infrastructure/Database.cs:35](../src/GroupBuy.Infrastructure/Database.cs#L35): b.Entity<IdentityAccount>().ToTable("identity_accounts");
- [src/GroupBuy.Infrastructure/Database.cs:42](../src/GroupBuy.Infrastructure/Database.cs#L42): b.Entity<IdentityAccount>().HasIndex(x => x.NormalizedEmail).IsUnique();
- [src/GroupBuy.Infrastructure/Database.cs:84](../src/GroupBuy.Infrastructure/Database.cs#L84): e.Property(x => x.RowVersion).IsRowVersion(); e.Ignore(x => x.Progress);
- [src/GroupBuy.Infrastructure/Database.cs:149](../src/GroupBuy.Infrastructure/Database.cs#L149): { p.SetPrecision(p.Name is "Latitude" or "Longitude" ? 10 : 18); p.SetScale((p.Name.Contains("Price") || p.Name == "TotalAmount") ? 2 : p.Name is "Latitude" or "Longitude" ? 7 : 3); }

## Migration source order

- 20261101122625_InitialCreate.cs
- 20261101131443_Sprint2Operations.cs
- 20261102012900_AdminMfaSecurity.cs
- 20261103144032_EnforceVariantSellerConstraint.cs
- 20261103154949_EnforceInventoryVariantSellerOwnership.cs
- 20261104194747_PhaseOnePilotTransactions.cs
- 20261104225226_RecordFounderStockHandover.cs
- 20261104233113_TrackPaidPickupPolicy.cs
- 20261105101152_PersistPilotWorkerRetries.cs
- 20261106104909_CustomerPasswordlessAuthentication.cs
- 20261106155504_PersistDataProtectionKeys.cs
- 20261107060508_HomeDiscoveryDemands.cs
- 20261107193743_DemandModule.cs
- 20261108135842_GroupDealDemandOffers.cs
- 20261125092643_AddCustomerProfile.cs
- 20261125115108_AddSellerTradeClassification.cs
- 20261125145405_AddInstantPurchasePricing.cs
- 20261125154302_AddInstantOrders.cs
- 20261125181435_AddPhonePeWebhookInbox.cs
- 20261125183720_AddPhonePePaymentLinks.cs
- 20261125185258_AddPhonePeRefundLinks.cs
- 20261126070246_AddPhonePeCheckoutState.cs
- 20261128121142_AddCatalogImages.cs
- 20261130155328_AddInstantPickupPass.cs

## Complete snapshot structural entity/relationship register

Exact current source model, including framework Identity properties/keys and relationship-only blocks. This is source evidence, not a production schema dump or executed migration.

### GroupBuy.Domain.AcceptedMfaCode

[src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs:25](../src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs#L25)

~~~csharp
modelBuilder.Entity("GroupBuy.Domain.AcceptedMfaCode", b =>
                {
                    b.Property<Guid>("UserId")
                        .HasColumnType("uuid");

                    b.Property<string>("CodeHash")
                        .HasMaxLength(64)
                        .HasColumnType("character varying(64)");

                    b.Property<DateTimeOffset>("AcceptedAtUtc")
                        .HasColumnType("timestamp with time zone");

                    b.HasKey("UserId", "CodeHash");

                    b.ToTable("admin_mfa_accepted_codes", (string)null);
                });
~~~

### GroupBuy.Domain.AdminMfaChallenge

[src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs:42](../src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs#L42)

~~~csharp
modelBuilder.Entity("GroupBuy.Domain.AdminMfaChallenge", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("uuid");

                    b.Property<DateTimeOffset?>("ConsumedAtUtc")
                        .HasColumnType("timestamp with time zone");

                    b.Property<bool>("Enrollment")
                        .HasColumnType("boolean");

                    b.Property<DateTimeOffset>("ExpiresAtUtc")
                        .HasColumnType("timestamp with time zone");

                    b.Property<int>("FailedAttempts")
                        .HasColumnType("integer");

                    b.Property<string>("SecurityStamp")
                        .IsRequired()
                        .HasMaxLength(256)
                        .HasColumnType("character varying(256)");

                    b.Property<string>("TokenHash")
                        .IsRequired()
                        .HasMaxLength(64)
                        .HasColumnType("character varying(64)");

                    b.Property<int>("TokenVersion")
                        .HasColumnType("integer");

                    b.Property<Guid>("UserId")
                        .HasColumnType("uuid");

                    b.HasKey("Id");

                    b.HasIndex("TokenHash")
                        .IsUnique();

                    b.HasIndex("UserId", "ExpiresAtUtc");

                    b.ToTable("admin_mfa_challenges", null, t =>
                        {
                            t.HasCheckConstraint("ck_mfa_attempts", "\"FailedAttempts\" BETWEEN 0 AND 5");
                        });
                });
~~~

### GroupBuy.Domain.AuditLog

[src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs:89](../src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs#L89)

~~~csharp
modelBuilder.Entity("GroupBuy.Domain.AuditLog", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("uuid");

                    b.Property<string>("Action")
                        .IsRequired()
                        .HasMaxLength(4000)
                        .HasColumnType("character varying(4000)");

                    b.Property<Guid?>("ActorUserId")
                        .HasColumnType("uuid");

                    b.Property<string>("CorrelationId")
                        .IsRequired()
                        .HasMaxLength(4000)
                        .HasColumnType("character varying(4000)");

                    b.Property<Guid>("EntityId")
                        .HasColumnType("uuid");

                    b.Property<string>("EntityType")
                        .IsRequired()
                        .HasMaxLength(4000)
                        .HasColumnType("character varying(4000)");

                    b.Property<string>("SafeMetadataJson")
                        .IsRequired()
                        .HasColumnType("jsonb");

                    b.Property<DateTimeOffset>("TimestampUtc")
                        .HasColumnType("timestamp with time zone");

                    b.HasKey("Id");

                    b.HasIndex("ActorUserId");

                    b.HasIndex("TimestampUtc", "Id");

                    b.ToTable("audit_logs", (string)null);
                });
~~~

### GroupBuy.Domain.CampaignPriceTier

[src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs:132](../src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs#L132)

~~~csharp
modelBuilder.Entity("GroupBuy.Domain.CampaignPriceTier", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("uuid");

                    b.Property<Guid>("CampaignId")
                        .HasColumnType("uuid");

                    b.Property<decimal>("Quantity")
                        .HasPrecision(18, 3)
                        .HasColumnType("numeric(18,3)");

                    b.Property<decimal>("UnitPrice")
                        .HasPrecision(18, 2)
                        .HasColumnType("numeric(18,2)");

                    b.HasKey("Id");

                    b.HasIndex("CampaignId", "Quantity")
                        .IsUnique();

                    b.ToTable("campaign_price_tiers", null, t =>
                        {
                            t.HasCheckConstraint("ck_tier_values", "\"Quantity\" > 0 AND \"UnitPrice\" > 0");
                        });
                });
~~~

### GroupBuy.Domain.CatalogImage

[src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs:160](../src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs#L160)

~~~csharp
modelBuilder.Entity("GroupBuy.Domain.CatalogImage", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("uuid");

                    b.Property<string>("AltText")
                        .IsRequired()
                        .HasMaxLength(200)
                        .HasColumnType("character varying(200)");

                    b.Property<int>("ByteLength")
                        .HasColumnType("integer");

                    b.Property<Guid?>("CategoryId")
                        .HasColumnType("uuid");

                    b.Property<DateTimeOffset>("CreatedAt")
                        .HasColumnType("timestamp with time zone");

                    b.Property<int>("Height")
                        .HasColumnType("integer");

                    b.Property<bool>("IsActive")
                        .HasColumnType("boolean");

                    b.Property<string>("Kind")
                        .IsRequired()
                        .HasMaxLength(16)
                        .HasColumnType("character varying(16)");

                    b.Property<Guid?>("ProductId")
                        .HasColumnType("uuid");

                    b.Property<Guid?>("SellerId")
                        .HasColumnType("uuid");

                    b.Property<int>("SortOrder")
                        .HasColumnType("integer");

                    b.Property<string>("StorageKey")
                        .IsRequired()
                        .HasMaxLength(40)
                        .HasColumnType("character varying(40)");

                    b.Property<DateTimeOffset>("UpdatedAt")
                        .HasColumnType("timestamp with time zone");

                    b.Property<int>("Width")
                        .HasColumnType("integer");

                    b.HasKey("Id");

                    b.HasIndex("CategoryId")
                        .IsUnique()
                        .HasFilter("\"IsActive\" AND \"Kind\" = 'category'");

                    b.HasIndex("StorageKey")
                        .IsUnique();

                    b.HasIndex("ProductId", "SortOrder")
                        .IsUnique()
                        .HasFilter("\"IsActive\" AND \"Kind\" = 'product'");

                    b.HasIndex("SellerId", "Kind")
                        .IsUnique()
                        .HasFilter("\"IsActive\" AND \"ProductId\" IS NULL AND \"CategoryId\" IS NULL");

                    b.HasIndex("SellerId", "ProductId");

                    b.ToTable("catalog_images", null, t =>
                        {
                            t.HasCheckConstraint("ck_image_bounds", "\"SortOrder\" BETWEEN 0 AND 9 AND \"Width\" BETWEEN 1 AND 4096 AND \"Height\" BETWEEN 1 AND 4096 AND \"ByteLength\" BETWEEN 1 AND 2097152");

                            t.HasCheckConstraint("ck_image_owner", "(\"Kind\" = 'product' AND \"SellerId\" IS NOT NULL AND \"ProductId\" IS NOT NULL AND \"CategoryId\" IS NULL) OR (\"Kind\" IN ('logo','banner') AND \"SellerId\" IS NOT NULL AND \"ProductId\" IS NULL AND \"CategoryId\" IS NULL) OR (\"Kind\" = 'category' AND \"CategoryId\" IS NOT NULL AND \"SellerId\" IS NULL AND \"ProductId\" IS NULL)");
                        });
                });
~~~

### GroupBuy.Domain.Category

[src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs:238](../src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs#L238)

~~~csharp
modelBuilder.Entity("GroupBuy.Domain.Category", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("uuid");

                    b.Property<DateTimeOffset>("CreatedAt")
                        .HasColumnType("timestamp with time zone");

                    b.Property<string>("Description")
                        .IsRequired()
                        .HasMaxLength(4000)
                        .HasColumnType("character varying(4000)");

                    b.Property<bool>("IsActive")
                        .HasColumnType("boolean");

                    b.Property<string>("Name")
                        .IsRequired()
                        .HasMaxLength(4000)
                        .HasColumnType("character varying(4000)");

                    b.Property<Guid?>("ParentCategoryId")
                        .HasColumnType("uuid");

                    b.Property<string>("Slug")
                        .IsRequired()
                        .HasMaxLength(4000)
                        .HasColumnType("character varying(4000)");

                    b.Property<int>("SortOrder")
                        .HasColumnType("integer");

                    b.HasKey("Id");

                    b.HasIndex("ParentCategoryId");

                    b.HasIndex("Slug")
                        .IsUnique();

                    b.HasIndex("IsActive", "SortOrder", "Id");

                    b.ToTable("categories", null, t =>
                        {
                            t.HasCheckConstraint("ck_category_parent", "\"ParentCategoryId\" IS NULL OR \"ParentCategoryId\" <> \"Id\"");
                        });

                    b.HasData(
                        new
                        {
                            Id = new Guid("10000000-0000-0000-0000-000000000001"),
                            CreatedAt = new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)),
                            Description = "",
                            IsActive = true,
                            Name = "Grocery",
                            Slug = "grocery",
                            SortOrder = 0
                        },
                        new
                        {
                            Id = new Guid("10000000-0000-0000-0000-000000000002"),
                            CreatedAt = new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)),
                            Description = "",
                            IsActive = true,
                            Name = "Wheat & Flour",
                            ParentCategoryId = new Guid("10000000-0000-0000-0000-000000000001"),
                            Slug = "wheat-flour",
                            SortOrder = 1
                        },
                        new
                        {
                            Id = new Guid("10000000-0000-0000-0000-000000000003"),
                            CreatedAt = new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)),
                            Description = "",
                            IsActive = true,
                            Name = "Rice",
                            ParentCategoryId = new Guid("10000000-0000-0000-0000-000000000001"),
                            Slug = "rice",
                            SortOrder = 2
                        },
                        new
                        {
                            Id = new Guid("10000000-0000-0000-0000-000000000004"),
                            CreatedAt = new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)),
                            Description = "",
                            IsActive = true,
                            Name = "Dal & Pulses",
                            ParentCategoryId = new Guid("10000000-0000-0000-0000-000000000001"),
                            Slug = "dal-pulses",
                            SortOrder = 3
                        },
                        new
                        {
                            Id = new Guid("10000000-0000-0000-0000-000000000005"),
                            CreatedAt = new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)),
                            Description = "",
                            IsActive = true,
                            Name = "Cooking Oil",
                            ParentCategoryId = new Guid("10000000-0000-0000-0000-000000000001"),
                            Slug = "cooking-oil",
                            SortOrder = 4
                        },
                        new
                        {
                            Id = new Guid("10000000-0000-0000-0000-000000000006"),
                            CreatedAt = new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)),
                            Description = "",
                            IsActive = true,
                            Name = "Sugar & Salt",
                            ParentCategoryId = new Guid("10000000-0000-0000-0000-000000000001"),
                            Slug = "sugar-salt",
                            SortOrder = 5
                        },
                        new
                        {
                            Id = new Guid("10000000-0000-0000-0000-000000000007"),
                            CreatedAt = new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)),
                            Description = "",
                            IsActive = true,
                            Name = "Daily Essentials",
                            ParentCategoryId = new Guid("10000000-0000-0000-0000-000000000001"),
                            Slug = "daily-essentials",
                            SortOrder = 6
                        },
                        new
                        {
                            Id = new Guid("10000000-0000-0000-0000-000000000008"),
                            CreatedAt = new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)),
                            Description = "",
                            IsActive = false,
                            Name = "Fashion",
                            Slug = "fashion",
                            SortOrder = 7
                        },
                        new
                        {
                            Id = new Guid("10000000-0000-0000-0000-000000000009"),
                            CreatedAt = new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)),
                            Description = "",
                            IsActive = false,
                            Name = "Accessories",
                            Slug = "accessories",
                            SortOrder = 8
                        },
                        new
                        {
                            Id = new Guid("10000000-0000-0000-0000-000000000010"),
                            CreatedAt = new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)),
                            Description = "",
                            IsActive = false,
                            Name = "Home & Kitchen",
                            Slug = "home-kitchen",
                            SortOrder = 9
                        },
                        new
                        {
                            Id = new Guid("10000000-0000-0000-0000-000000000011"),
                            CreatedAt = new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)),
                            Description = "",
                            IsActive = false,
                            Name = "Electronics",
                            Slug = "electronics",
                            SortOrder = 10
                        },
                        new
                        {
                            Id = new Guid("10000000-0000-0000-0000-000000000012"),
                            CreatedAt = new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)),
                            Description = "",
                            IsActive = false,
                            Name = "Vehicles",
                            Slug = "vehicles",
                            SortOrder = 11
                        },
                        new
                        {
                            Id = new Guid("10000000-0000-0000-0000-000000000013"),
                            CreatedAt = new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)),
                            Description = "",
                            IsActive = false,
                            Name = "Real Estate",
                            Slug = "real-estate",
                            SortOrder = 12
                        });
                });
~~~

### GroupBuy.Domain.CustomerAddress

[src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs:424](../src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs#L424)

~~~csharp
modelBuilder.Entity("GroupBuy.Domain.CustomerAddress", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("uuid");

                    b.Property<string>("AddressCiphertext")
                        .IsRequired()
                        .HasColumnType("text");

                    b.Property<DateTimeOffset>("CreatedAt")
                        .HasColumnType("timestamp with time zone");

                    b.Property<string>("CustomLabel")
                        .HasMaxLength(40)
                        .HasColumnType("character varying(40)");

                    b.Property<Guid>("CustomerId")
                        .HasColumnType("uuid");

                    b.Property<bool>("IsDefault")
                        .HasColumnType("boolean");

                    b.Property<int>("Label")
                        .HasColumnType("integer");

                    b.Property<DateTimeOffset>("UpdatedAt")
                        .HasColumnType("timestamp with time zone");

                    b.HasKey("Id");

                    b.HasIndex("CustomerId")
                        .IsUnique()
                        .HasFilter("\"IsDefault\" = TRUE");

                    b.HasIndex("CustomerId", "IsDefault");

                    b.HasIndex("CustomerId", "CreatedAt", "Id");

                    b.ToTable("customer_addresses", (string)null);
                });
~~~

### GroupBuy.Domain.CustomerInterest

[src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs:466](../src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs#L466)

~~~csharp
modelBuilder.Entity("GroupBuy.Domain.CustomerInterest", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("uuid");

                    b.Property<bool>("Active")
                        .HasColumnType("boolean");

                    b.Property<DateTimeOffset>("CreatedAt")
                        .HasColumnType("timestamp with time zone");

                    b.Property<Guid>("CustomerId")
                        .HasColumnType("uuid");

                    b.Property<Guid?>("DemandId")
                        .HasColumnType("uuid");

                    b.Property<decimal>("DesiredQuantity")
                        .HasPrecision(18, 3)
                        .HasColumnType("numeric(18,3)");

                    b.Property<Guid?>("ProductId")
                        .HasColumnType("uuid");

                    b.Property<decimal?>("RequestedQuantity")
                        .HasPrecision(18, 3)
                        .HasColumnType("numeric(18,3)");

                    b.Property<string>("RequestedUnit")
                        .HasMaxLength(24)
                        .HasColumnType("character varying(24)");

                    b.Property<string>("RequirementDetails")
                        .HasMaxLength(1000)
                        .HasColumnType("character varying(1000)");

                    b.Property<string>("RequirementText")
                        .HasMaxLength(500)
                        .HasColumnType("character varying(500)");

                    b.Property<string>("ServiceArea")
                        .IsRequired()
                        .HasMaxLength(80)
                        .HasColumnType("character varying(80)");

                    b.Property<DateTimeOffset>("UpdatedAt")
                        .HasColumnType("timestamp with time zone");

                    b.HasKey("Id");

                    b.HasIndex("ProductId");

                    b.HasIndex("CustomerId", "DemandId")
                        .IsUnique()
                        .HasFilter("\"DemandId\" IS NOT NULL");

                    b.HasIndex("DemandId", "ServiceArea");

                    b.HasIndex("CustomerId", "CreatedAt", "Id");

                    b.HasIndex("CustomerId", "ProductId", "ServiceArea")
                        .IsUnique();

                    b.HasIndex("ServiceArea", "Active", "UpdatedAt");

                    b.ToTable("customer_interests", null, t =>
                        {
                            t.HasCheckConstraint("ck_interest_quantity", "\"DesiredQuantity\" > 0 AND \"DesiredQuantity\" <= 1000000");

                            t.HasCheckConstraint("ck_interest_requirement", "(\"RequestedQuantity\" IS NULL AND \"RequestedUnit\" IS NULL) OR (\"RequestedQuantity\" IS NOT NULL AND \"RequestedUnit\" IS NOT NULL AND \"RequestedQuantity\" > 0 AND \"RequestedQuantity\" <= 1000000 AND \"RequestedUnit\" IN ('kg','l','piece','pack','household','project','hour','visit','square_metre'))");

                            t.HasCheckConstraint("ck_interest_target", "\"ProductId\" IS NOT NULL OR \"DemandId\" IS NOT NULL");
                        });
                });
~~~

### GroupBuy.Domain.DiscoveryDemand

[src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs:542](../src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs#L542)

~~~csharp
modelBuilder.Entity("GroupBuy.Domain.DiscoveryDemand", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("uuid");

                    b.Property<Guid?>("CategoryId")
                        .HasColumnType("uuid");

                    b.Property<DateTimeOffset?>("ClosedAtUtc")
                        .HasColumnType("timestamp with time zone");

                    b.Property<string>("ClosureReason")
                        .HasMaxLength(500)
                        .HasColumnType("character varying(500)");

                    b.Property<DateTimeOffset>("CreatedAt")
                        .HasColumnType("timestamp with time zone");

                    b.Property<Guid?>("CreatedBy")
                        .HasColumnType("uuid");

                    b.Property<int>("DemandType")
                        .HasColumnType("integer");

                    b.Property<bool>("IsCancelled")
                        .HasColumnType("boolean");

                    b.Property<bool>("IsOpen")
                        .HasColumnType("boolean");

                    b.Property<bool>("LegacyIdentity")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("boolean")
                        .HasDefaultValue(true);

                    b.Property<string>("NormalizedTitle")
                        .IsRequired()
                        .HasMaxLength(100)
                        .HasColumnType("character varying(100)");

                    b.Property<Guid?>("ProductId")
                        .HasColumnType("uuid");

                    b.Property<string>("ServiceArea")
                        .IsRequired()
                        .HasMaxLength(80)
                        .HasColumnType("character varying(80)");

                    b.Property<string>("Title")
                        .IsRequired()
                        .HasMaxLength(100)
                        .HasColumnType("character varying(100)");

                    b.Property<DateTimeOffset>("UpdatedAt")
                        .HasColumnType("timestamp with time zone");

                    b.HasKey("Id");

                    b.HasIndex("CategoryId");

                    b.HasIndex("NormalizedTitle", "ServiceArea")
                        .IsUnique()
                        .HasFilter("\"LegacyIdentity\"");

                    b.HasIndex("ProductId", "ServiceArea")
                        .IsUnique()
                        .HasFilter("\"ProductId\" IS NOT NULL");

                    b.HasIndex("CreatedBy", "CreatedAt", "Id");

                    b.HasIndex("Id", "ProductId", "ServiceArea")
                        .IsUnique();

                    b.HasIndex("DemandType", "CategoryId", "ProductId", "NormalizedTitle", "ServiceArea")
                        .IsUnique();

                    NpgsqlIndexBuilderExtensions.AreNullsDistinct(b.HasIndex("DemandType", "CategoryId", "ProductId", "NormalizedTitle", "ServiceArea"), false);

                    b.HasIndex("ServiceArea", "IsOpen", "DemandType", "CreatedAt", "Id");

                    b.ToTable("discovery_demands", null, t =>
                        {
                            t.HasCheckConstraint("ck_demand_lifecycle", "NOT \"IsCancelled\" OR NOT \"IsOpen\"");

                            t.HasCheckConstraint("ck_demand_product_type", "\"ProductId\" IS NULL OR (\"DemandType\" = 0 AND \"NormalizedTitle\" = '')");

                            t.HasCheckConstraint("ck_demand_type", "\"DemandType\" IN (0,1)");
                        });
                });
~~~

### GroupBuy.Domain.GroupBuyCampaign

[src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs:633](../src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs#L633)

~~~csharp
modelBuilder.Entity("GroupBuy.Domain.GroupBuyCampaign", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("uuid");

                    b.Property<decimal>("CommittedQuantity")
                        .HasPrecision(18, 3)
                        .HasColumnType("numeric(18,3)");

                    b.Property<DateTimeOffset?>("ConfirmationDeadlineUtc")
                        .HasColumnType("timestamp with time zone");

                    b.Property<DateTimeOffset>("CreatedAt")
                        .HasColumnType("timestamp with time zone");

                    b.Property<Guid?>("DecisionActorId")
                        .HasColumnType("uuid");

                    b.Property<bool?>("DecisionApproved")
                        .HasColumnType("boolean");

                    b.Property<DateTimeOffset?>("DecisionAtUtc")
                        .HasColumnType("timestamp with time zone");

                    b.Property<string>("DecisionKey")
                        .HasMaxLength(100)
                        .HasColumnType("character varying(100)");

                    b.Property<string>("DecisionReason")
                        .HasMaxLength(500)
                        .HasColumnType("character varying(500)");

                    b.Property<DateTimeOffset?>("DemandOfferNotifiedAtUtc")
                        .HasColumnType("timestamp with time zone");

                    b.Property<string>("Description")
                        .IsRequired()
                        .HasMaxLength(4000)
                        .HasColumnType("character varying(4000)");

                    b.Property<DateTimeOffset>("ExpiresAtUtc")
                        .HasColumnType("timestamp with time zone");

                    b.Property<int>("ExtensionCount")
                        .HasColumnType("integer");

                    b.Property<decimal?>("FinalQuantity")
                        .HasPrecision(18, 3)
                        .HasColumnType("numeric(18,3)");

                    b.Property<decimal?>("FinalUnitPrice")
                        .HasPrecision(18, 2)
                        .HasColumnType("numeric(18,2)");

                    b.Property<DateTimeOffset?>("FinalizedAtUtc")
                        .HasColumnType("timestamp with time zone");

                    b.Property<decimal>("FulfilledQuantity")
                        .HasPrecision(18, 3)
                        .HasColumnType("numeric(18,3)");

                    b.Property<int>("FulfillmentMode")
                        .HasColumnType("integer");

                    b.Property<decimal>("GroupUnitPrice")
                        .HasPrecision(18, 2)
                        .HasColumnType("numeric(18,2)");

                    b.Property<decimal>("MaximumReservationQuantity")
                        .HasPrecision(18, 3)
                        .HasColumnType("numeric(18,3)");

                    b.Property<decimal>("MinimumReservationQuantity")
                        .HasPrecision(18, 3)
                        .HasColumnType("numeric(18,3)");

                    b.Property<bool>("NearTargetAccepted")
                        .HasColumnType("boolean");

                    b.Property<decimal?>("NearTargetQuantity")
                        .HasPrecision(18, 3)
                        .HasColumnType("numeric(18,3)");

                    b.Property<string>("OfferTerms")
                        .IsRequired()
                        .HasMaxLength(4000)
                        .HasColumnType("character varying(4000)");

                    b.Property<Guid?>("OriginatingDemandId")
                        .HasColumnType("uuid");

                    b.Property<DateTimeOffset?>("PickupDeadlineUtc")
                        .HasColumnType("timestamp with time zone");

                    b.Property<Guid>("ProductVariantId")
                        .HasColumnType("uuid");

                    b.Property<decimal>("ReferenceUnitPrice")
                        .HasPrecision(18, 2)
                        .HasColumnType("numeric(18,2)");

                    b.Property<DateTimeOffset?>("RescueNotifiedAtUtc")
                        .HasColumnType("timestamp with time zone");

                    b.Property<decimal>("ReservedQuantity")
                        .HasPrecision(18, 3)
                        .HasColumnType("numeric(18,3)");

                    b.Property<uint>("RowVersion")
                        .IsConcurrencyToken()
                        .ValueGeneratedOnAddOrUpdate()
                        .HasColumnType("xid")
                        .HasColumnName("xmin");

                    b.Property<Guid>("SellerId")
                        .HasColumnType("uuid");

                    b.Property<Guid>("SellerLocationId")
                        .HasColumnType("uuid");

                    b.Property<string>("ServiceArea")
                        .IsRequired()
                        .HasMaxLength(80)
                        .HasColumnType("character varying(80)");

                    b.Property<DateTimeOffset>("StartsAtUtc")
                        .HasColumnType("timestamp with time zone");

                    b.Property<int>("Status")
                        .HasColumnType("integer");

                    b.Property<decimal>("TargetQuantity")
                        .HasPrecision(18, 3)
                        .HasColumnType("numeric(18,3)");

                    b.Property<string>("Title")
                        .IsRequired()
                        .HasMaxLength(4000)
                        .HasColumnType("character varying(4000)");

                    b.Property<DateTimeOffset>("UpdatedAt")
                        .HasColumnType("timestamp with time zone");

                    b.Property<bool>("UsesTierPricing")
                        .HasColumnType("boolean");

                    b.Property<string>("WorkerErrorCode")
                        .HasMaxLength(100)
                        .HasColumnType("character varying(100)");

                    b.Property<int>("WorkerFailureCount")
                        .HasColumnType("integer");

                    b.Property<DateTimeOffset?>("WorkerRetryAtUtc")
                        .HasColumnType("timestamp with time zone");

                    b.HasKey("Id");

                    b.HasIndex("DecisionActorId");

                    b.HasIndex("OriginatingDemandId", "ServiceArea");

                    b.HasIndex("SellerId", "Id");

                    b.HasIndex("SellerId", "ProductVariantId");

                    b.HasIndex("SellerId", "SellerLocationId");

                    b.HasIndex("Status", "ConfirmationDeadlineUtc");

                    b.HasIndex("Status", "PickupDeadlineUtc");

                    b.HasIndex("OriginatingDemandId", "Status", "Id");

                    b.HasIndex("Status", "ExpiresAtUtc", "Id");

                    b.ToTable("group_buy_campaigns", null, t =>
                        {
                            t.HasCheckConstraint("ck_campaign_capacity", "\"TargetQuantity\" > 0 AND \"ReservedQuantity\" >= 0 AND \"ReservedQuantity\" <= \"TargetQuantity\"");

                            t.HasCheckConstraint("ck_campaign_commitments", "\"CommittedQuantity\" >= 0 AND \"FulfilledQuantity\" >= 0 AND \"CommittedQuantity\" + \"FulfilledQuantity\" <= \"TargetQuantity\" AND \"WorkerFailureCount\" >= 0");

                            t.HasCheckConstraint("ck_campaign_dates", "\"ExpiresAtUtc\" > \"StartsAtUtc\"");

                            t.HasCheckConstraint("ck_campaign_limits", "\"MinimumReservationQuantity\" > 0 AND \"MaximumReservationQuantity\" >= \"MinimumReservationQuantity\" AND \"MaximumReservationQuantity\" <= \"TargetQuantity\"");

                            t.HasCheckConstraint("ck_campaign_prices", "\"GroupUnitPrice\" > 0 AND \"ReferenceUnitPrice\" >= \"GroupUnitPrice\"");

                            t.HasCheckConstraint("ck_phase_one_campaign", "\"ExtensionCount\" BETWEEN 0 AND 1 AND (\"FinalUnitPrice\" IS NULL OR \"FinalUnitPrice\" > 0)");
                        });
                });
~~~

### GroupBuy.Domain.GroupBuyReservation

[src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs:826](../src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs#L826)

~~~csharp
modelBuilder.Entity("GroupBuy.Domain.GroupBuyReservation", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("uuid");

                    b.Property<Guid>("CampaignId")
                        .HasColumnType("uuid");

                    b.Property<DateTimeOffset?>("CancelledAt")
                        .HasColumnType("timestamp with time zone");

                    b.Property<DateTimeOffset>("CreatedAt")
                        .HasColumnType("timestamp with time zone");

                    b.Property<Guid>("CustomerUserId")
                        .HasColumnType("uuid");

                    b.Property<string>("IdempotencyKey")
                        .IsRequired()
                        .HasMaxLength(100)
                        .HasColumnType("character varying(100)");

                    b.Property<decimal>("Quantity")
                        .HasPrecision(18, 3)
                        .HasColumnType("numeric(18,3)");

                    b.Property<int>("Status")
                        .HasColumnType("integer");

                    b.Property<decimal>("TotalPriceSnapshot")
                        .HasPrecision(18, 2)
                        .HasColumnType("numeric(18,2)");

                    b.Property<decimal>("UnitPriceSnapshot")
                        .HasPrecision(18, 2)
                        .HasColumnType("numeric(18,2)");

                    b.Property<DateTimeOffset>("UpdatedAt")
                        .HasColumnType("timestamp with time zone");

                    b.HasKey("Id");

                    b.HasIndex("CampaignId", "Status");

                    b.HasIndex("CampaignId", "CustomerUserId", "IdempotencyKey")
                        .IsUnique();

                    b.HasIndex("CustomerUserId", "CreatedAt", "Id");

                    b.ToTable("group_buy_reservations", null, t =>
                        {
                            t.HasCheckConstraint("ck_reservation_price", "\"UnitPriceSnapshot\" > 0 AND \"TotalPriceSnapshot\" = round(\"Quantity\" * \"UnitPriceSnapshot\", 2)");

                            t.HasCheckConstraint("ck_reservation_quantity", "\"Quantity\" > 0");
                        });
                });
~~~

### GroupBuy.Domain.InstantOrder

[src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs:884](../src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs#L884)

~~~csharp
modelBuilder.Entity("GroupBuy.Domain.InstantOrder", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("uuid");

                    b.Property<DateTimeOffset?>("CancelledAtUtc")
                        .HasColumnType("timestamp with time zone");

                    b.Property<DateTimeOffset?>("CompletedAtUtc")
                        .HasColumnType("timestamp with time zone");

                    b.Property<DateTimeOffset>("CreatedAt")
                        .HasColumnType("timestamp with time zone");

                    b.Property<string>("Currency")
                        .IsRequired()
                        .HasMaxLength(3)
                        .HasColumnType("character varying(3)");

                    b.Property<Guid>("CustomerId")
                        .HasColumnType("uuid");

                    b.Property<DateTimeOffset>("ExpiresAtUtc")
                        .HasColumnType("timestamp with time zone");

                    b.Property<string>("IdempotencyKey")
                        .IsRequired()
                        .HasMaxLength(100)
                        .HasColumnType("character varying(100)");

                    b.Property<DateTimeOffset?>("PaidAtUtc")
                        .HasColumnType("timestamp with time zone");

                    b.Property<string>("PickupCodeHash")
                        .HasMaxLength(64)
                        .HasColumnType("character varying(64)");

                    b.Property<int>("PickupCodeVersion")
                        .HasColumnType("integer");

                    b.Property<DateTimeOffset?>("PickupExpiresAtUtc")
                        .HasColumnType("timestamp with time zone");

                    b.Property<int>("PickupFailedAttempts")
                        .HasColumnType("integer");

                    b.Property<DateTimeOffset?>("PickupIssuedAtUtc")
                        .HasColumnType("timestamp with time zone");

                    b.Property<DateTimeOffset?>("PickupLockedUntilUtc")
                        .HasColumnType("timestamp with time zone");

                    b.Property<string>("PickupTokenHash")
                        .HasMaxLength(64)
                        .HasColumnType("character varying(64)");

                    b.Property<Guid>("ProductVariantId")
                        .HasColumnType("uuid");

                    b.Property<decimal>("Quantity")
                        .HasPrecision(18, 3)
                        .HasColumnType("numeric(18,3)");

                    b.Property<DateTimeOffset?>("ReadyAtUtc")
                        .HasColumnType("timestamp with time zone");

                    b.Property<Guid>("SellerId")
                        .HasColumnType("uuid");

                    b.Property<Guid>("SellerLocationId")
                        .HasColumnType("uuid");

                    b.Property<int>("Status")
                        .HasColumnType("integer");

                    b.Property<decimal>("TotalAmount")
                        .HasPrecision(18, 2)
                        .HasColumnType("numeric(18,2)");

                    b.Property<decimal>("UnitPriceSnapshot")
                        .HasPrecision(18, 2)
                        .HasColumnType("numeric(18,2)");

                    b.Property<DateTimeOffset>("UpdatedAt")
                        .HasColumnType("timestamp with time zone");

                    b.HasKey("Id");

                    b.HasIndex("CustomerId", "CreatedAt");

                    b.HasIndex("CustomerId", "IdempotencyKey")
                        .IsUnique();

                    b.HasIndex("SellerId", "ProductVariantId");

                    b.HasIndex("SellerId", "SellerLocationId");

                    b.HasIndex("ProductVariantId", "Status", "ExpiresAtUtc");

                    b.HasIndex("SellerId", "Status", "CreatedAt");

                    b.ToTable("instant_orders", null, t =>
                        {
                            t.HasCheckConstraint("ck_instant_order_amount", "\"UnitPriceSnapshot\" > 0 AND \"TotalAmount\" > 0");

                            t.HasCheckConstraint("ck_instant_order_quantity", "\"Quantity\" > 0");

                            t.HasCheckConstraint("ck_instant_order_status", "\"Status\" BETWEEN 0 AND 7");
                        });
                });
~~~

### GroupBuy.Domain.InternalNotification

[src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs:996](../src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs#L996)

~~~csharp
modelBuilder.Entity("GroupBuy.Domain.InternalNotification", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("uuid");

                    b.Property<DateTimeOffset>("CreatedAtUtc")
                        .HasColumnType("timestamp with time zone");

                    b.Property<string>("DeduplicationKey")
                        .IsRequired()
                        .HasMaxLength(180)
                        .HasColumnType("character varying(180)");

                    b.Property<Guid>("EntityId")
                        .HasColumnType("uuid");

                    b.Property<DateTimeOffset?>("ReadAtUtc")
                        .HasColumnType("timestamp with time zone");

                    b.Property<Guid>("RecipientUserId")
                        .HasColumnType("uuid");

                    b.Property<int>("Type")
                        .HasColumnType("integer");

                    b.HasKey("Id");

                    b.HasIndex("DeduplicationKey")
                        .IsUnique();

                    b.HasIndex("RecipientUserId", "CreatedAtUtc", "Id");

                    b.ToTable("internal_notifications", (string)null);
                });
~~~

### GroupBuy.Domain.Inventory

[src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs:1032](../src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs#L1032)

~~~csharp
modelBuilder.Entity("GroupBuy.Domain.Inventory", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("uuid");

                    b.Property<decimal>("AvailableQuantity")
                        .HasPrecision(18, 3)
                        .HasColumnType("numeric(18,3)");

                    b.Property<DateTimeOffset>("CreatedAt")
                        .HasColumnType("timestamp with time zone");

                    b.Property<Guid>("ProductVariantId")
                        .HasColumnType("uuid");

                    b.Property<Guid>("SellerId")
                        .HasColumnType("uuid");

                    b.Property<DateTimeOffset>("UpdatedAt")
                        .HasColumnType("timestamp with time zone");

                    b.Property<long>("Version")
                        .IsConcurrencyToken()
                        .HasColumnType("bigint");

                    b.HasKey("Id");

                    b.HasIndex("ProductVariantId")
                        .IsUnique();

                    b.HasIndex("SellerId", "Id");

                    b.HasIndex("SellerId", "ProductVariantId");

                    b.ToTable("inventory", null, t =>
                        {
                            t.HasCheckConstraint("ck_inventory_available", "\"AvailableQuantity\" BETWEEN 0 AND 1000000 AND \"Version\" >= 0");
                        });
                });
~~~

### GroupBuy.Domain.OrderFulfillment

[src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs:1073](../src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs#L1073)

~~~csharp
modelBuilder.Entity("GroupBuy.Domain.OrderFulfillment", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("uuid");

                    b.Property<string>("BackupCodeHash")
                        .HasMaxLength(64)
                        .HasColumnType("character varying(64)");

                    b.Property<bool>("ChoiceConfirmed")
                        .HasColumnType("boolean");

                    b.Property<int>("CodeVersion")
                        .HasColumnType("integer");

                    b.Property<DateTimeOffset>("CreatedAt")
                        .HasColumnType("timestamp with time zone");

                    b.Property<string>("ExceptionReason")
                        .HasMaxLength(300)
                        .HasColumnType("character varying(300)");

                    b.Property<int>("FailedAttempts")
                        .HasColumnType("integer");

                    b.Property<DateTimeOffset?>("LockedUntilUtc")
                        .HasColumnType("timestamp with time zone");

                    b.Property<Guid>("PaymentOrderId")
                        .HasColumnType("uuid");

                    b.Property<Guid>("PickupId")
                        .HasColumnType("uuid");

                    b.Property<DateTimeOffset?>("RedeemedAtUtc")
                        .HasColumnType("timestamp with time zone");

                    b.Property<DateTimeOffset?>("SecretExpiresAtUtc")
                        .HasColumnType("timestamp with time zone");

                    b.Property<DateTimeOffset?>("SecretIssuedAtUtc")
                        .HasColumnType("timestamp with time zone");

                    b.Property<DateTimeOffset?>("SellerHandedOverAtUtc")
                        .HasColumnType("timestamp with time zone");

                    b.Property<int>("State")
                        .HasColumnType("integer");

                    b.Property<string>("TokenHash")
                        .HasMaxLength(64)
                        .HasColumnType("character varying(64)");

                    b.Property<DateTimeOffset>("UpdatedAt")
                        .HasColumnType("timestamp with time zone");

                    b.Property<Guid?>("VerifiedBy")
                        .HasColumnType("uuid");

                    b.Property<DateTimeOffset?>("VerifiedUntilUtc")
                        .HasColumnType("timestamp with time zone");

                    b.HasKey("Id");

                    b.HasIndex("PaymentOrderId")
                        .IsUnique();

                    b.HasIndex("PickupId")
                        .IsUnique();

                    b.HasIndex("TokenHash")
                        .IsUnique();

                    b.HasIndex("VerifiedBy");

                    b.HasIndex("State", "UpdatedAt");

                    b.ToTable("order_fulfillments", null, t =>
                        {
                            t.HasCheckConstraint("ck_fulfillment_values", "\"State\" BETWEEN 0 AND 10 AND \"FailedAttempts\" BETWEEN 0 AND 5 AND \"CodeVersion\" >= 0");
                        });
                });
~~~

### GroupBuy.Domain.PaymentOrder

[src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs:1157](../src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs#L1157)

~~~csharp
modelBuilder.Entity("GroupBuy.Domain.PaymentOrder", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("uuid");

                    b.Property<string>("AddressCiphertext")
                        .IsRequired()
                        .HasMaxLength(12000)
                        .HasColumnType("character varying(12000)");

                    b.Property<string>("AddressDigest")
                        .IsRequired()
                        .HasMaxLength(64)
                        .HasColumnType("character varying(64)");

                    b.Property<int>("Attempts")
                        .HasColumnType("integer");

                    b.Property<Guid>("CampaignId")
                        .HasColumnType("uuid");

                    b.Property<DateTimeOffset?>("CapturedAtUtc")
                        .HasColumnType("timestamp with time zone");

                    b.Property<DateTimeOffset>("CreatedAt")
                        .HasColumnType("timestamp with time zone");

                    b.Property<Guid>("CustomerId")
                        .HasColumnType("uuid");

                    b.Property<long>("DeliveryFeeMinor")
                        .HasColumnType("bigint");

                    b.Property<string>("ErrorCode")
                        .HasMaxLength(80)
                        .HasColumnType("character varying(80)");

                    b.Property<DateTimeOffset>("ExpiresAtUtc")
                        .HasColumnType("timestamp with time zone");

                    b.Property<long?>("FinalAmountMinor")
                        .HasColumnType("bigint");

                    b.Property<int>("FulfillmentMode")
                        .HasColumnType("integer");

                    b.Property<string>("IdempotencyKey")
                        .IsRequired()
                        .HasMaxLength(100)
                        .HasColumnType("character varying(100)");

                    b.Property<long>("MaximumAmountMinor")
                        .HasColumnType("bigint");

                    b.Property<decimal>("MaximumUnitPrice")
                        .HasPrecision(18, 2)
                        .HasColumnType("numeric(18,2)");

                    b.Property<string>("Provider")
                        .IsRequired()
                        .HasMaxLength(24)
                        .HasColumnType("character varying(24)");

                    b.Property<string>("ProviderOrderId")
                        .HasMaxLength(100)
                        .HasColumnType("character varying(100)");

                    b.Property<string>("ProviderPaymentId")
                        .HasMaxLength(100)
                        .HasColumnType("character varying(100)");

                    b.Property<decimal>("Quantity")
                        .HasPrecision(18, 3)
                        .HasColumnType("numeric(18,3)");

                    b.Property<DateTimeOffset?>("ReconciledAtUtc")
                        .HasColumnType("timestamp with time zone");

                    b.Property<long>("RefundedMinor")
                        .HasColumnType("bigint");

                    b.Property<Guid?>("ReservationId")
                        .HasColumnType("uuid");

                    b.Property<DateTimeOffset?>("RetryAtUtc")
                        .HasColumnType("timestamp with time zone");

                    b.Property<int>("State")
                        .HasColumnType("integer");

                    b.Property<DateTimeOffset>("UpdatedAt")
                        .HasColumnType("timestamp with time zone");

                    b.HasKey("Id");

                    b.HasIndex("ReservationId")
                        .IsUnique();

                    b.HasIndex("CampaignId", "State");

                    b.HasIndex("Provider", "ProviderOrderId")
                        .IsUnique();

                    b.HasIndex("Provider", "ProviderPaymentId")
                        .IsUnique();

                    b.HasIndex("CustomerId", "CampaignId", "IdempotencyKey")
                        .IsUnique();

                    b.HasIndex("State", "RetryAtUtc", "ExpiresAtUtc");

                    b.ToTable("payment_orders", null, t =>
                        {
                            t.HasCheckConstraint("ck_payment_amounts", "\"Quantity\" > 0 AND \"MaximumUnitPrice\" > 0 AND \"MaximumAmountMinor\" > 0 AND \"DeliveryFeeMinor\" >= 0 AND \"RefundedMinor\" BETWEEN 0 AND \"MaximumAmountMinor\" AND (\"FinalAmountMinor\" IS NULL OR \"FinalAmountMinor\" BETWEEN 0 AND \"MaximumAmountMinor\")");

                            t.HasCheckConstraint("ck_payment_state", "\"State\" BETWEEN 0 AND 7 AND \"FulfillmentMode\" BETWEEN 0 AND 1 AND \"Attempts\" >= 0");
                        });
                });
~~~

### GroupBuy.Domain.PaymentRefund

[src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs:1277](../src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs#L1277)

~~~csharp
modelBuilder.Entity("GroupBuy.Domain.PaymentRefund", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("uuid");

                    b.Property<long>("AmountMinor")
                        .HasColumnType("bigint");

                    b.Property<int>("Attempts")
                        .HasColumnType("integer");

                    b.Property<DateTimeOffset>("CreatedAt")
                        .HasColumnType("timestamp with time zone");

                    b.Property<string>("ErrorCode")
                        .HasMaxLength(80)
                        .HasColumnType("character varying(80)");

                    b.Property<Guid>("PaymentOrderId")
                        .HasColumnType("uuid");

                    b.Property<string>("ProviderRefundId")
                        .HasMaxLength(4000)
                        .HasColumnType("character varying(4000)");

                    b.Property<string>("Reason")
                        .IsRequired()
                        .HasMaxLength(60)
                        .HasColumnType("character varying(60)");

                    b.Property<DateTimeOffset?>("RetryAtUtc")
                        .HasColumnType("timestamp with time zone");

                    b.Property<int>("State")
                        .HasColumnType("integer");

                    b.Property<DateTimeOffset>("UpdatedAt")
                        .HasColumnType("timestamp with time zone");

                    b.HasKey("Id");

                    b.HasIndex("PaymentOrderId", "Reason")
                        .IsUnique();

                    b.HasIndex("State", "RetryAtUtc");

                    b.ToTable("payment_refunds", null, t =>
                        {
                            t.HasCheckConstraint("ck_refund_values", "\"AmountMinor\" > 0 AND \"Attempts\" >= 0 AND \"State\" BETWEEN 0 AND 3");
                        });
                });
~~~

### GroupBuy.Domain.PaymentWebhook

[src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs:1330](../src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs#L1330)

~~~csharp
modelBuilder.Entity("GroupBuy.Domain.PaymentWebhook", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("uuid");

                    b.Property<int>("Attempts")
                        .HasColumnType("integer");

                    b.Property<string>("ErrorCode")
                        .HasMaxLength(4000)
                        .HasColumnType("character varying(4000)");

                    b.Property<string>("EventId")
                        .IsRequired()
                        .HasMaxLength(120)
                        .HasColumnType("character varying(120)");

                    b.Property<string>("PayloadHash")
                        .IsRequired()
                        .HasMaxLength(64)
                        .HasColumnType("character varying(64)");

                    b.Property<DateTimeOffset?>("ProcessedAtUtc")
                        .HasColumnType("timestamp with time zone");

                    b.Property<string>("Provider")
                        .IsRequired()
                        .HasMaxLength(24)
                        .HasColumnType("character varying(24)");

                    b.Property<string>("ProviderOrderId")
                        .IsRequired()
                        .HasMaxLength(100)
                        .HasColumnType("character varying(100)");

                    b.Property<DateTimeOffset>("ReceivedAtUtc")
                        .HasColumnType("timestamp with time zone");

                    b.Property<DateTimeOffset?>("RetryAtUtc")
                        .HasColumnType("timestamp with time zone");

                    b.HasKey("Id");

                    b.HasIndex("Provider", "EventId")
                        .IsUnique();

                    b.ToTable("payment_webhooks", (string)null);
                });
~~~

### GroupBuy.Domain.PhonePePaymentLink

[src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs:1380](../src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs#L1380)

~~~csharp
modelBuilder.Entity("GroupBuy.Domain.PhonePePaymentLink", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("uuid");

                    b.Property<DateTimeOffset?>("CheckoutExpiresAtUtc")
                        .HasColumnType("timestamp with time zone");

                    b.Property<int>("CheckoutState")
                        .IsConcurrencyToken()
                        .ValueGeneratedOnAdd()
                        .HasColumnType("integer")
                        .HasDefaultValue(0);

                    b.Property<string>("CheckoutUrl")
                        .HasMaxLength(4096)
                        .HasColumnType("character varying(4096)");

                    b.Property<DateTimeOffset>("CreatedAtUtc")
                        .HasColumnType("timestamp with time zone");

                    b.Property<string>("Currency")
                        .IsRequired()
                        .HasMaxLength(3)
                        .HasColumnType("character varying(3)");

                    b.Property<string>("Environment")
                        .IsRequired()
                        .HasMaxLength(16)
                        .HasColumnType("character varying(16)");

                    b.Property<long>("ExpectedAmountMinor")
                        .HasColumnType("bigint");

                    b.Property<DateTimeOffset?>("InitiationCompletedAtUtc")
                        .HasColumnType("timestamp with time zone");

                    b.Property<DateTimeOffset?>("InitiationStartedAtUtc")
                        .HasColumnType("timestamp with time zone");

                    b.Property<Guid?>("InstantOrderId")
                        .HasColumnType("uuid");

                    b.Property<string>("MerchantAccountId")
                        .IsRequired()
                        .HasMaxLength(128)
                        .HasColumnType("character varying(128)");

                    b.Property<string>("MerchantOrderId")
                        .IsRequired()
                        .HasMaxLength(63)
                        .HasColumnType("character varying(63)");

                    b.Property<Guid?>("PaymentOrderId")
                        .HasColumnType("uuid");

                    b.Property<DateTimeOffset?>("ProviderOrderCreatedAtUtc")
                        .HasColumnType("timestamp with time zone");

                    b.Property<string>("ProviderOrderId")
                        .HasMaxLength(128)
                        .HasColumnType("character varying(128)");

                    b.HasKey("Id");

                    b.HasIndex("InstantOrderId")
                        .IsUnique();

                    b.HasIndex("PaymentOrderId")
                        .IsUnique();

                    b.HasIndex("CheckoutState", "CheckoutExpiresAtUtc");

                    b.HasIndex("CheckoutState", "InitiationStartedAtUtc");

                    b.HasIndex("Environment", "MerchantAccountId", "MerchantOrderId")
                        .IsUnique();

                    b.HasIndex("Environment", "MerchantAccountId", "ProviderOrderId")
                        .IsUnique();

                    b.ToTable("phonepe_payment_links", null, t =>
                        {
                            t.HasCheckConstraint("ck_phonepe_link_amount", "\"ExpectedAmountMinor\" >= 100");

                            t.HasCheckConstraint("ck_phonepe_link_checkout_ready", "\"CheckoutState\" <> 2\r\nOR\r\n(\r\n    \"ProviderOrderId\" IS NOT NULL\r\n    AND\r\n    \"CheckoutUrl\" IS NOT NULL\r\n    AND\r\n    length(trim(\"CheckoutUrl\")) > 0\r\n    AND\r\n    \"CheckoutExpiresAtUtc\" IS NOT NULL\r\n    AND\r\n    \"InitiationCompletedAtUtc\" IS NOT NULL\r\n)");

                            t.HasCheckConstraint("ck_phonepe_link_checkout_state", "\"CheckoutState\" BETWEEN 0 AND 4");

                            t.HasCheckConstraint("ck_phonepe_link_checkout_url_expiry", "(\"CheckoutUrl\" IS NULL) =\r\n(\"CheckoutExpiresAtUtc\" IS NULL)");

                            t.HasCheckConstraint("ck_phonepe_link_currency", "\"Currency\" = 'INR'");

                            t.HasCheckConstraint("ck_phonepe_link_environment", "\"Environment\" IN ('UAT', 'PRODUCTION')");

                            t.HasCheckConstraint("ck_phonepe_link_initiation_chronology", "\"InitiationCompletedAtUtc\" IS NULL\r\nOR\r\n(\r\n    \"InitiationStartedAtUtc\" IS NOT NULL\r\n    AND\r\n    \"InitiationCompletedAtUtc\" >=\r\n        \"InitiationStartedAtUtc\"\r\n)");

                            t.HasCheckConstraint("ck_phonepe_link_initiation_started", "\"CheckoutState\" NOT IN (1, 2, 3)\r\nOR\r\n\"InitiationStartedAtUtc\" IS NOT NULL");

                            t.HasCheckConstraint("ck_phonepe_link_order_type", "(\r\n    (\"PaymentOrderId\" IS NOT NULL AND\r\n     \"InstantOrderId\" IS NULL)\r\n    OR\r\n    (\"PaymentOrderId\" IS NULL AND\r\n     \"InstantOrderId\" IS NOT NULL)\r\n)");

                            t.HasCheckConstraint("ck_phonepe_link_provider_creation", "(\"ProviderOrderId\" IS NULL) =\r\n(\"ProviderOrderCreatedAtUtc\" IS NULL)");

                            t.HasCheckConstraint("ck_phonepe_link_references", "length(trim(\"MerchantAccountId\")) > 0\r\nAND\r\nlength(trim(\"MerchantOrderId\")) > 0");
                        });
                });
~~~

### GroupBuy.Domain.PhonePeRefundLink

[src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs:1488](../src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs#L1488)

~~~csharp
modelBuilder.Entity("GroupBuy.Domain.PhonePeRefundLink", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("uuid");

                    b.Property<long>("AmountMinor")
                        .HasColumnType("bigint");

                    b.Property<DateTimeOffset?>("CompletedAtUtc")
                        .HasColumnType("timestamp with time zone");

                    b.Property<DateTimeOffset>("CreatedAtUtc")
                        .HasColumnType("timestamp with time zone");

                    b.Property<string>("IdempotencyKey")
                        .IsRequired()
                        .HasMaxLength(100)
                        .HasColumnType("character varying(100)");

                    b.Property<string>("MerchantRefundId")
                        .IsRequired()
                        .HasMaxLength(63)
                        .HasColumnType("character varying(63)");

                    b.Property<Guid?>("PaymentRefundId")
                        .HasColumnType("uuid");

                    b.Property<Guid>("PhonePePaymentLinkId")
                        .HasColumnType("uuid");

                    b.Property<string>("ProviderRefundId")
                        .HasMaxLength(128)
                        .HasColumnType("character varying(128)");

                    b.Property<string>("Reason")
                        .IsRequired()
                        .HasMaxLength(200)
                        .HasColumnType("character varying(200)");

                    b.Property<int>("Status")
                        .IsConcurrencyToken()
                        .HasColumnType("integer");

                    b.Property<DateTimeOffset?>("UpdatedAtUtc")
                        .HasColumnType("timestamp with time zone");

                    b.HasKey("Id");

                    b.HasIndex("MerchantRefundId")
                        .IsUnique();

                    b.HasIndex("PaymentRefundId")
                        .IsUnique();

                    b.HasIndex("PhonePePaymentLinkId", "IdempotencyKey")
                        .IsUnique();

                    b.HasIndex("PhonePePaymentLinkId", "ProviderRefundId")
                        .IsUnique();

                    b.HasIndex("Status", "CreatedAtUtc");

                    b.ToTable("phonepe_refund_links", null, t =>
                        {
                            t.HasCheckConstraint("ck_phonepe_refund_amount", "\"AmountMinor\" > 0");

                            t.HasCheckConstraint("ck_phonepe_refund_completed", "(\"Status\" = 2) =\r\n(\"CompletedAtUtc\" IS NOT NULL)");

                            t.HasCheckConstraint("ck_phonepe_refund_completed_reference", "\"Status\" <> 2\r\nOR\r\n(\r\n    \"ProviderRefundId\" IS NOT NULL\r\n    AND\r\n    length(trim(\"ProviderRefundId\")) > 0\r\n)");

                            t.HasCheckConstraint("ck_phonepe_refund_reference", "length(trim(\"MerchantRefundId\")) > 0\r\nAND\r\nlength(trim(\"IdempotencyKey\")) > 0");

                            t.HasCheckConstraint("ck_phonepe_refund_status", "\"Status\" BETWEEN 0 AND 3");
                        });
                });
~~~

### GroupBuy.Domain.PhonePeWebhookInbox

[src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs:1565](../src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs#L1565)

~~~csharp
modelBuilder.Entity("GroupBuy.Domain.PhonePeWebhookInbox", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("uuid");

                    b.Property<int>("AttemptCount")
                        .HasColumnType("integer");

                    b.Property<string>("DeduplicationKey")
                        .IsRequired()
                        .HasMaxLength(64)
                        .HasColumnType("character varying(64)");

                    b.Property<string>("EventType")
                        .IsRequired()
                        .HasMaxLength(100)
                        .HasColumnType("character varying(100)");

                    b.Property<string>("LastError")
                        .HasMaxLength(200)
                        .HasColumnType("character varying(200)");

                    b.Property<Guid?>("LeaseToken")
                        .IsConcurrencyToken()
                        .HasColumnType("uuid");

                    b.Property<DateTimeOffset?>("LockedUntilUtc")
                        .HasColumnType("timestamp with time zone");

                    b.Property<string>("MerchantOrderId")
                        .HasMaxLength(63)
                        .HasColumnType("character varying(63)");

                    b.Property<string>("MerchantRefundId")
                        .HasMaxLength(63)
                        .HasColumnType("character varying(63)");

                    b.Property<DateTimeOffset?>("NextRetryAtUtc")
                        .HasColumnType("timestamp with time zone");

                    b.Property<DateTimeOffset?>("ProcessedAtUtc")
                        .HasColumnType("timestamp with time zone");

                    b.Property<int>("ProcessingStatus")
                        .HasColumnType("integer");

                    b.Property<string>("ProviderReferenceId")
                        .HasMaxLength(128)
                        .HasColumnType("character varying(128)");

                    b.Property<DateTimeOffset>("ReceivedAtUtc")
                        .HasColumnType("timestamp with time zone");

                    b.HasKey("Id");

                    b.HasIndex("DeduplicationKey")
                        .IsUnique();

                    b.HasIndex("MerchantOrderId");

                    b.HasIndex("MerchantRefundId");

                    b.HasIndex("ProcessingStatus", "LockedUntilUtc");

                    b.HasIndex("ProcessingStatus", "NextRetryAtUtc", "ReceivedAtUtc");

                    b.ToTable("phonepe_webhook_inbox", null, t =>
                        {
                            t.HasCheckConstraint("ck_phonepe_webhook_attempts", "\"AttemptCount\" >= 0");

                            t.HasCheckConstraint("ck_phonepe_webhook_lease", "(\"ProcessingStatus\" = 1) = (\"LeaseToken\" IS NOT NULL AND \"LockedUntilUtc\" IS NOT NULL) AND (\"LeaseToken\" IS NULL) = (\"LockedUntilUtc\" IS NULL)");

                            t.HasCheckConstraint("ck_phonepe_webhook_processed", "(\"ProcessingStatus\" = 2) = (\"ProcessedAtUtc\" IS NOT NULL)");

                            t.HasCheckConstraint("ck_phonepe_webhook_reference", "\"MerchantOrderId\" IS NOT NULL OR \"MerchantRefundId\" IS NOT NULL");

                            t.HasCheckConstraint("ck_phonepe_webhook_status", "\"ProcessingStatus\" BETWEEN 0 AND 3");
                        });
                });
~~~

### GroupBuy.Domain.PickupRecord

[src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs:1646](../src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs#L1646)

~~~csharp
modelBuilder.Entity("GroupBuy.Domain.PickupRecord", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("uuid");

                    b.Property<Guid>("CampaignId")
                        .HasColumnType("uuid");

                    b.Property<DateTimeOffset?>("CodeExpiresAtUtc")
                        .HasColumnType("timestamp with time zone");

                    b.Property<string>("CodeHash")
                        .HasMaxLength(64)
                        .HasColumnType("character varying(64)");

                    b.Property<DateTimeOffset?>("CodeIssuedAtUtc")
                        .HasColumnType("timestamp with time zone");

                    b.Property<DateTimeOffset?>("CollectedAtUtc")
                        .HasColumnType("timestamp with time zone");

                    b.Property<Guid?>("CollectedByUserId")
                        .HasColumnType("uuid");

                    b.Property<DateTimeOffset>("CreatedAt")
                        .HasColumnType("timestamp with time zone");

                    b.Property<Guid>("CustomerUserId")
                        .HasColumnType("uuid");

                    b.Property<DateTimeOffset>("DeadlineUtc")
                        .HasColumnType("timestamp with time zone");

                    b.Property<int>("FailedAttempts")
                        .HasColumnType("integer");

                    b.Property<string>("Instructions")
                        .IsRequired()
                        .HasMaxLength(4000)
                        .HasColumnType("character varying(4000)");

                    b.Property<DateTimeOffset?>("LockedUntilUtc")
                        .HasColumnType("timestamp with time zone");

                    b.Property<int>("PaymentPolicy")
                        .HasColumnType("integer");

                    b.Property<Guid>("ReservationId")
                        .HasColumnType("uuid");

                    b.Property<Guid>("SellerId")
                        .HasColumnType("uuid");

                    b.Property<int>("Status")
                        .HasColumnType("integer");

                    b.Property<DateTimeOffset>("UpdatedAt")
                        .HasColumnType("timestamp with time zone");

                    b.HasKey("Id");

                    b.HasIndex("CollectedByUserId");

                    b.HasIndex("ReservationId")
                        .IsUnique();

                    b.HasIndex("CustomerUserId", "Id");

                    b.HasIndex("SellerId", "CampaignId");

                    b.HasIndex("CampaignId", "Status", "DeadlineUtc");

                    b.HasIndex("SellerId", "Status", "Id");

                    b.ToTable("pickup_records", null, t =>
                        {
                            t.HasCheckConstraint("ck_pickup_collected", "(\"Status\" = 2) = (\"CollectedAtUtc\" IS NOT NULL AND \"CollectedByUserId\" IS NOT NULL)");

                            t.HasCheckConstraint("ck_pickup_status", "\"Status\" BETWEEN 0 AND 4 AND \"PaymentPolicy\" IN (0, 1) AND \"FailedAttempts\" >= 0");
                        });
                });
~~~

### GroupBuy.Domain.PilotJob

[src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs:1729](../src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs#L1729)

~~~csharp
modelBuilder.Entity("GroupBuy.Domain.PilotJob", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("uuid");

                    b.Property<int>("Attempts")
                        .HasColumnType("integer");

                    b.Property<int>("CycleAttempts")
                        .HasColumnType("integer");

                    b.Property<string>("ErrorCode")
                        .HasMaxLength(80)
                        .HasColumnType("character varying(80)");

                    b.Property<Guid>("ItemId")
                        .HasColumnType("uuid");

                    b.Property<DateTimeOffset?>("LastAttemptAtUtc")
                        .HasColumnType("timestamp with time zone");

                    b.Property<Guid?>("LeaseId")
                        .HasColumnType("uuid");

                    b.Property<DateTimeOffset?>("NextAttemptAtUtc")
                        .HasColumnType("timestamp with time zone");

                    b.Property<int>("RetryCount")
                        .HasColumnType("integer");

                    b.Property<string>("Stage")
                        .IsRequired()
                        .HasMaxLength(60)
                        .HasColumnType("character varying(60)");

                    b.Property<int>("State")
                        .HasColumnType("integer");

                    b.HasKey("Id");

                    b.HasIndex("Stage", "ItemId")
                        .IsUnique();

                    b.HasIndex("State", "NextAttemptAtUtc");

                    b.ToTable("pilot_jobs", null, t =>
                        {
                            t.HasCheckConstraint("ck_pilot_job_retry", "\"Attempts\" >= 0 AND \"CycleAttempts\" BETWEEN 0 AND 10 AND \"RetryCount\" >= 0 AND \"State\" BETWEEN 0 AND 4");
                        });
                });
~~~

### GroupBuy.Domain.Product

[src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs:1781](../src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs#L1781)

~~~csharp
modelBuilder.Entity("GroupBuy.Domain.Product", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("uuid");

                    b.Property<Guid>("CategoryId")
                        .HasColumnType("uuid");

                    b.Property<DateTimeOffset>("CreatedAt")
                        .HasColumnType("timestamp with time zone");

                    b.Property<string>("Description")
                        .IsRequired()
                        .HasMaxLength(4000)
                        .HasColumnType("character varying(4000)");

                    b.Property<string>("Name")
                        .IsRequired()
                        .HasMaxLength(4000)
                        .HasColumnType("character varying(4000)");

                    b.Property<int>("ProductType")
                        .HasColumnType("integer");

                    b.Property<Guid>("SellerId")
                        .HasColumnType("uuid");

                    b.Property<string>("Slug")
                        .IsRequired()
                        .HasMaxLength(4000)
                        .HasColumnType("character varying(4000)");

                    b.Property<int>("Status")
                        .HasColumnType("integer");

                    b.Property<DateTimeOffset>("UpdatedAt")
                        .HasColumnType("timestamp with time zone");

                    b.HasKey("Id");

                    b.HasIndex("CategoryId");

                    b.HasIndex("SellerId", "Slug")
                        .IsUnique();

                    b.HasIndex("Status", "Id");

                    b.ToTable("products", null, t =>
                        {
                            t.HasCheckConstraint("ck_product_type", "\"ProductType\" BETWEEN 0 AND 2");
                        });
                });
~~~

### GroupBuy.Domain.ProductVariant

[src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs:1835](../src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs#L1835)

~~~csharp
modelBuilder.Entity("GroupBuy.Domain.ProductVariant", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("uuid");

                    b.Property<string>("AttributesJson")
                        .IsRequired()
                        .HasColumnType("jsonb");

                    b.Property<decimal?>("InstantUnitPrice")
                        .HasPrecision(18, 2)
                        .HasColumnType("numeric(18,2)");

                    b.Property<bool>("IsActive")
                        .HasColumnType("boolean");

                    b.Property<Guid>("ProductId")
                        .HasColumnType("uuid");

                    b.Property<string>("SKU")
                        .IsRequired()
                        .HasMaxLength(4000)
                        .HasColumnType("character varying(4000)");

                    b.Property<Guid>("SellerId")
                        .HasColumnType("uuid");

                    b.Property<int>("UnitOfMeasure")
                        .HasColumnType("integer");

                    b.Property<decimal>("UnitQuantity")
                        .HasPrecision(18, 3)
                        .HasColumnType("numeric(18,3)");

                    b.Property<string>("VariantName")
                        .IsRequired()
                        .HasMaxLength(4000)
                        .HasColumnType("character varying(4000)");

                    b.HasKey("Id");

                    b.HasIndex("SKU")
                        .IsUnique();

                    b.HasIndex("SellerId", "ProductId");

                    b.ToTable("product_variants", null, t =>
                        {
                            t.HasCheckConstraint("ck_variant_instant_price", "\"InstantUnitPrice\" IS NULL OR \"InstantUnitPrice\" > 0");

                            t.HasCheckConstraint("ck_variant_quantity", "\"UnitQuantity\" > 0");
                        });
                });
~~~

### GroupBuy.Domain.SandboxReceipt

[src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs:1890](../src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs#L1890)

~~~csharp
modelBuilder.Entity("GroupBuy.Domain.SandboxReceipt", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("uuid");

                    b.Property<long>("AmountMinor")
                        .HasColumnType("bigint");

                    b.Property<Guid>("LocalOrderId")
                        .HasColumnType("uuid");

                    b.Property<string>("ProviderOrderId")
                        .IsRequired()
                        .HasMaxLength(100)
                        .HasColumnType("character varying(100)");

                    b.Property<long>("RefundedMinor")
                        .HasColumnType("bigint");

                    b.Property<string>("State")
                        .IsRequired()
                        .HasMaxLength(24)
                        .HasColumnType("character varying(24)");

                    b.HasKey("Id");

                    b.HasIndex("LocalOrderId")
                        .IsUnique();

                    b.HasIndex("ProviderOrderId")
                        .IsUnique();

                    b.ToTable("sandbox_payment_receipts", null, t =>
                        {
                            t.HasCheckConstraint("ck_sandbox_amount", "\"AmountMinor\" > 0 AND \"RefundedMinor\" BETWEEN 0 AND \"AmountMinor\"");
                        });
                });
~~~

### GroupBuy.Domain.SandboxRefundReceipt

[src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs:1929](../src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs#L1929)

~~~csharp
modelBuilder.Entity("GroupBuy.Domain.SandboxRefundReceipt", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("uuid");

                    b.Property<long>("AmountMinor")
                        .HasColumnType("bigint");

                    b.Property<Guid>("LocalOrderId")
                        .HasColumnType("uuid");

                    b.Property<Guid>("RefundId")
                        .HasColumnType("uuid");

                    b.HasKey("Id");

                    b.HasIndex("LocalOrderId");

                    b.HasIndex("RefundId")
                        .IsUnique();

                    b.ToTable("sandbox_refund_receipts", (string)null);
                });
~~~

### GroupBuy.Domain.Seller

[src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs:1954](../src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs#L1954)

~~~csharp
modelBuilder.Entity("GroupBuy.Domain.Seller", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("uuid");

                    b.Property<string>("BusinessName")
                        .IsRequired()
                        .HasMaxLength(4000)
                        .HasColumnType("character varying(4000)");

                    b.Property<string>("ContactEmail")
                        .IsRequired()
                        .HasMaxLength(4000)
                        .HasColumnType("character varying(4000)");

                    b.Property<string>("ContactPhone")
                        .IsRequired()
                        .HasMaxLength(4000)
                        .HasColumnType("character varying(4000)");

                    b.Property<DateTimeOffset>("CreatedAt")
                        .HasColumnType("timestamp with time zone");

                    b.Property<string>("Description")
                        .IsRequired()
                        .HasMaxLength(4000)
                        .HasColumnType("character varying(4000)");

                    b.Property<string>("FssaiRegistrationNumber")
                        .HasMaxLength(4000)
                        .HasColumnType("character varying(4000)");

                    b.Property<Guid>("OwnerUserId")
                        .HasColumnType("uuid");

                    b.Property<DateTimeOffset?>("ReviewedAt")
                        .HasColumnType("timestamp with time zone");

                    b.Property<Guid?>("ReviewerUserId")
                        .HasColumnType("uuid");

                    b.Property<int>("SellerType")
                        .HasColumnType("integer");

                    b.Property<int>("Status")
                        .HasColumnType("integer");

                    b.Property<int>("TradeType")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("integer")
                        .HasDefaultValue(0);

                    b.Property<DateTimeOffset>("UpdatedAt")
                        .HasColumnType("timestamp with time zone");

                    b.Property<int>("VerificationStatus")
                        .HasColumnType("integer");

                    b.HasKey("Id");

                    b.HasIndex("OwnerUserId")
                        .IsUnique();

                    b.HasIndex("ReviewerUserId");

                    b.HasIndex("VerificationStatus", "Id");

                    b.ToTable("sellers", null, t =>
                        {
                            t.HasCheckConstraint("ck_seller_trade_type", "\"TradeType\" IN (0, 1)");
                        });
                });
~~~

### GroupBuy.Domain.SellerLocation

[src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs:2028](../src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs#L2028)

~~~csharp
modelBuilder.Entity("GroupBuy.Domain.SellerLocation", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("uuid");

                    b.Property<string>("AddressLine1")
                        .IsRequired()
                        .HasMaxLength(4000)
                        .HasColumnType("character varying(4000)");

                    b.Property<string>("AddressLine2")
                        .HasMaxLength(4000)
                        .HasColumnType("character varying(4000)");

                    b.Property<string>("Area")
                        .IsRequired()
                        .HasMaxLength(4000)
                        .HasColumnType("character varying(4000)");

                    b.Property<string>("City")
                        .IsRequired()
                        .HasMaxLength(4000)
                        .HasColumnType("character varying(4000)");

                    b.Property<bool>("IsActive")
                        .HasColumnType("boolean");

                    b.Property<bool>("IsPickupEnabled")
                        .HasColumnType("boolean");

                    b.Property<decimal?>("Latitude")
                        .HasPrecision(10, 7)
                        .HasColumnType("numeric(10,7)");

                    b.Property<decimal?>("Longitude")
                        .HasPrecision(10, 7)
                        .HasColumnType("numeric(10,7)");

                    b.Property<string>("PostalCode")
                        .IsRequired()
                        .HasMaxLength(4000)
                        .HasColumnType("character varying(4000)");

                    b.Property<Guid>("SellerId")
                        .HasColumnType("uuid");

                    b.Property<string>("State")
                        .IsRequired()
                        .HasMaxLength(4000)
                        .HasColumnType("character varying(4000)");

                    b.HasKey("Id");

                    b.ToTable("seller_locations", null, t =>
                        {
                            t.HasCheckConstraint("ck_location_latitude", "\"Latitude\" BETWEEN -90 AND 90");

                            t.HasCheckConstraint("ck_location_longitude", "\"Longitude\" BETWEEN -180 AND 180");
                        });
                });
~~~

### GroupBuy.Domain.SupportTicket

[src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs:2090](../src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs#L2090)

~~~csharp
modelBuilder.Entity("GroupBuy.Domain.SupportTicket", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("uuid");

                    b.Property<string>("Category")
                        .IsRequired()
                        .HasMaxLength(50)
                        .HasColumnType("character varying(50)");

                    b.Property<DateTimeOffset>("CreatedAt")
                        .HasColumnType("timestamp with time zone");

                    b.Property<Guid>("CustomerId")
                        .HasColumnType("uuid");

                    b.Property<string>("Message")
                        .IsRequired()
                        .HasMaxLength(2000)
                        .HasColumnType("character varying(2000)");

                    b.Property<DateTimeOffset?>("ResolvedAtUtc")
                        .HasColumnType("timestamp with time zone");

                    b.Property<int>("Status")
                        .HasColumnType("integer");

                    b.Property<string>("Subject")
                        .IsRequired()
                        .HasMaxLength(120)
                        .HasColumnType("character varying(120)");

                    b.Property<DateTimeOffset>("UpdatedAt")
                        .HasColumnType("timestamp with time zone");

                    b.HasKey("Id");

                    b.HasIndex("CustomerId", "CreatedAt", "Id");

                    b.HasIndex("Status", "CreatedAt", "Id");

                    b.ToTable("support_tickets", (string)null);
                });
~~~

### GroupBuy.Domain.User

[src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs:2135](../src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs#L2135)

~~~csharp
modelBuilder.Entity("GroupBuy.Domain.User", b =>
                {
                    b.Property<Guid>("Id")
                        .HasColumnType("uuid");

                    b.Property<DateTimeOffset>("CreatedAt")
                        .HasColumnType("timestamp with time zone");

                    b.Property<string>("DisplayName")
                        .IsRequired()
                        .HasMaxLength(100)
                        .HasColumnType("character varying(100)");

                    b.Property<string>("Email")
                        .HasMaxLength(254)
                        .HasColumnType("character varying(254)");

                    b.Property<bool>("EmailVerified")
                        .HasColumnType("boolean");

                    b.Property<string>("PhoneNumber")
                        .HasMaxLength(16)
                        .HasColumnType("character varying(16)");

                    b.Property<bool>("PhoneNumberVerified")
                        .HasColumnType("boolean");

                    b.Property<int>("Status")
                        .HasColumnType("integer");

                    b.Property<DateTimeOffset>("UpdatedAt")
                        .HasColumnType("timestamp with time zone");

                    b.HasKey("Id");

                    b.HasIndex("Email")
                        .IsUnique();

                    b.HasIndex("PhoneNumber")
                        .IsUnique();

                    b.ToTable("users", (string)null);
                });
~~~

### GroupBuy.Infrastructure.CustomerChallenge

[src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs:2179](../src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs#L2179)

~~~csharp
modelBuilder.Entity("GroupBuy.Infrastructure.CustomerChallenge", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("uuid");

                    b.Property<string>("Channel")
                        .IsRequired()
                        .HasMaxLength(16)
                        .HasColumnType("character varying(16)");

                    b.Property<string>("CodeHash")
                        .IsRequired()
                        .HasMaxLength(64)
                        .HasColumnType("character varying(64)");

                    b.Property<DateTimeOffset?>("ConsumedAtUtc")
                        .HasColumnType("timestamp with time zone");

                    b.Property<DateTimeOffset>("CreatedAtUtc")
                        .HasColumnType("timestamp with time zone");

                    b.Property<string>("Destination")
                        .IsRequired()
                        .HasMaxLength(254)
                        .HasColumnType("character varying(254)");

                    b.Property<DateTimeOffset>("ExpiresAtUtc")
                        .HasColumnType("timestamp with time zone");

                    b.Property<int>("FailedAttempts")
                        .HasColumnType("integer");

                    b.Property<string>("Purpose")
                        .IsRequired()
                        .HasMaxLength(16)
                        .HasColumnType("character varying(16)");

                    b.Property<int?>("TokenVersion")
                        .HasColumnType("integer");

                    b.Property<Guid?>("UserId")
                        .HasColumnType("uuid");

                    b.HasKey("Id");

                    b.HasIndex("UserId");

                    b.HasIndex("Channel", "Destination", "CreatedAtUtc");

                    b.ToTable("customer_auth_challenges", null, t =>
                        {
                            t.HasCheckConstraint("ck_customer_challenge_attempts", "\"FailedAttempts\" BETWEEN 0 AND 5");
                        });
                });
~~~

### GroupBuy.Infrastructure.IdentityAccount

[src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs:2235](../src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs#L2235)

~~~csharp
modelBuilder.Entity("GroupBuy.Infrastructure.IdentityAccount", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("uuid");

                    b.Property<int>("AccessFailedCount")
                        .HasColumnType("integer");

                    b.Property<string>("ConcurrencyStamp")
                        .IsConcurrencyToken()
                        .HasMaxLength(4000)
                        .HasColumnType("character varying(4000)");

                    b.Property<string>("Email")
                        .HasMaxLength(256)
                        .HasColumnType("character varying(256)");

                    b.Property<bool>("EmailConfirmed")
                        .HasColumnType("boolean");

                    b.Property<bool>("LockoutEnabled")
                        .HasColumnType("boolean");

                    b.Property<DateTimeOffset?>("LockoutEnd")
                        .HasColumnType("timestamp with time zone");

                    b.Property<DateTimeOffset?>("MfaEnrollmentAllowedUntilUtc")
                        .HasColumnType("timestamp with time zone");

                    b.Property<string>("NormalizedEmail")
                        .HasMaxLength(256)
                        .HasColumnType("character varying(256)");

                    b.Property<string>("NormalizedUserName")
                        .HasMaxLength(256)
                        .HasColumnType("character varying(256)");

                    b.Property<string>("PasswordHash")
                        .HasMaxLength(4000)
                        .HasColumnType("character varying(4000)");

                    b.Property<string>("PhoneNumber")
                        .HasMaxLength(4000)
                        .HasColumnType("character varying(4000)");

                    b.Property<bool>("PhoneNumberConfirmed")
                        .HasColumnType("boolean");

                    b.Property<string>("SecurityStamp")
                        .HasMaxLength(4000)
                        .HasColumnType("character varying(4000)");

                    b.Property<int>("TokenVersion")
                        .HasColumnType("integer");

                    b.Property<bool>("TwoFactorEnabled")
                        .HasColumnType("boolean");

                    b.Property<string>("UserName")
                        .HasMaxLength(256)
                        .HasColumnType("character varying(256)");

                    b.HasKey("Id");

                    b.HasIndex("NormalizedEmail")
                        .IsUnique()
                        .HasDatabaseName("EmailIndex");

                    b.HasIndex("NormalizedUserName")
                        .IsUnique()
                        .HasDatabaseName("UserNameIndex");

                    b.HasIndex("PhoneNumber")
                        .IsUnique();

                    b.ToTable("identity_accounts", (string)null);
                });
~~~

### GroupBuy.Infrastructure.UserConsent

[src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs:2314](../src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs#L2314)

~~~csharp
modelBuilder.Entity("GroupBuy.Infrastructure.UserConsent", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("uuid");

                    b.Property<DateTimeOffset>("AcceptedAtUtc")
                        .HasColumnType("timestamp with time zone");

                    b.Property<string>("DocumentType")
                        .IsRequired()
                        .HasMaxLength(32)
                        .HasColumnType("character varying(32)");

                    b.Property<string>("DocumentVersion")
                        .IsRequired()
                        .HasMaxLength(100)
                        .HasColumnType("character varying(100)");

                    b.Property<Guid>("UserId")
                        .HasColumnType("uuid");

                    b.HasKey("Id");

                    b.HasIndex("UserId", "DocumentType", "DocumentVersion")
                        .IsUnique();

                    b.ToTable("user_consents", (string)null);
                });
~~~

### Microsoft.AspNetCore.DataProtection.EntityFrameworkCore.DataProtectionKey

[src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs:2344](../src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs#L2344)

~~~csharp
modelBuilder.Entity("Microsoft.AspNetCore.DataProtection.EntityFrameworkCore.DataProtectionKey", b =>
                {
                    b.Property<int>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("integer");

                    NpgsqlPropertyBuilderExtensions.UseIdentityByDefaultColumn(b.Property<int>("Id"));

                    b.Property<string>("FriendlyName")
                        .HasMaxLength(200)
                        .HasColumnType("character varying(200)");

                    b.Property<string>("Xml")
                        .HasColumnType("text");

                    b.HasKey("Id");

                    b.ToTable("data_protection_keys", (string)null);
                });
~~~

### Microsoft.AspNetCore.Identity.IdentityRole<System.Guid>

[src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs:2364](../src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs#L2364)

~~~csharp
modelBuilder.Entity("Microsoft.AspNetCore.Identity.IdentityRole<System.Guid>", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("uuid");

                    b.Property<string>("ConcurrencyStamp")
                        .IsConcurrencyToken()
                        .HasMaxLength(4000)
                        .HasColumnType("character varying(4000)");

                    b.Property<string>("Name")
                        .HasMaxLength(256)
                        .HasColumnType("character varying(256)");

                    b.Property<string>("NormalizedName")
                        .HasMaxLength(256)
                        .HasColumnType("character varying(256)");

                    b.HasKey("Id");

                    b.HasIndex("NormalizedName")
                        .IsUnique()
                        .HasDatabaseName("RoleNameIndex");

                    b.ToTable("identity_roles", (string)null);

                    b.HasData(
                        new
                        {
                            Id = new Guid("00000000-0000-0000-0000-000000000001"),
                            ConcurrencyStamp = "role-Customer",
                            Name = "Customer",
                            NormalizedName = "CUSTOMER"
                        },
                        new
                        {
                            Id = new Guid("00000000-0000-0000-0000-000000000002"),
                            ConcurrencyStamp = "role-Seller",
                            Name = "Seller",
                            NormalizedName = "SELLER"
                        },
                        new
                        {
                            Id = new Guid("00000000-0000-0000-0000-000000000003"),
                            ConcurrencyStamp = "role-Admin",
                            Name = "Admin",
                            NormalizedName = "ADMIN"
                        });
                });
~~~

### Microsoft.AspNetCore.Identity.IdentityRoleClaim<System.Guid>

[src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs:2415](../src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs#L2415)

~~~csharp
modelBuilder.Entity("Microsoft.AspNetCore.Identity.IdentityRoleClaim<System.Guid>", b =>
                {
                    b.Property<int>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("integer");

                    NpgsqlPropertyBuilderExtensions.UseIdentityByDefaultColumn(b.Property<int>("Id"));

                    b.Property<string>("ClaimType")
                        .HasMaxLength(4000)
                        .HasColumnType("character varying(4000)");

                    b.Property<string>("ClaimValue")
                        .HasMaxLength(4000)
                        .HasColumnType("character varying(4000)");

                    b.Property<Guid>("RoleId")
                        .HasColumnType("uuid");

                    b.HasKey("Id");

                    b.HasIndex("RoleId");

                    b.ToTable("identity_role_claims", (string)null);
                });
~~~

### Microsoft.AspNetCore.Identity.IdentityUserClaim<System.Guid>

[src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs:2441](../src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs#L2441)

~~~csharp
modelBuilder.Entity("Microsoft.AspNetCore.Identity.IdentityUserClaim<System.Guid>", b =>
                {
                    b.Property<int>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("integer");

                    NpgsqlPropertyBuilderExtensions.UseIdentityByDefaultColumn(b.Property<int>("Id"));

                    b.Property<string>("ClaimType")
                        .HasMaxLength(4000)
                        .HasColumnType("character varying(4000)");

                    b.Property<string>("ClaimValue")
                        .HasMaxLength(4000)
                        .HasColumnType("character varying(4000)");

                    b.Property<Guid>("UserId")
                        .HasColumnType("uuid");

                    b.HasKey("Id");

                    b.HasIndex("UserId");

                    b.ToTable("identity_user_claims", (string)null);
                });
~~~

### Microsoft.AspNetCore.Identity.IdentityUserLogin<System.Guid>

[src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs:2467](../src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs#L2467)

~~~csharp
modelBuilder.Entity("Microsoft.AspNetCore.Identity.IdentityUserLogin<System.Guid>", b =>
                {
                    b.Property<string>("LoginProvider")
                        .HasMaxLength(4000)
                        .HasColumnType("character varying(4000)");

                    b.Property<string>("ProviderKey")
                        .HasMaxLength(4000)
                        .HasColumnType("character varying(4000)");

                    b.Property<string>("ProviderDisplayName")
                        .HasMaxLength(4000)
                        .HasColumnType("character varying(4000)");

                    b.Property<Guid>("UserId")
                        .HasColumnType("uuid");

                    b.HasKey("LoginProvider", "ProviderKey");

                    b.HasIndex("UserId");

                    b.ToTable("identity_user_logins", (string)null);
                });
~~~

### Microsoft.AspNetCore.Identity.IdentityUserRole<System.Guid>

[src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs:2491](../src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs#L2491)

~~~csharp
modelBuilder.Entity("Microsoft.AspNetCore.Identity.IdentityUserRole<System.Guid>", b =>
                {
                    b.Property<Guid>("UserId")
                        .HasColumnType("uuid");

                    b.Property<Guid>("RoleId")
                        .HasColumnType("uuid");

                    b.HasKey("UserId", "RoleId");

                    b.HasIndex("RoleId");

                    b.ToTable("identity_user_roles", (string)null);
                });
~~~

### Microsoft.AspNetCore.Identity.IdentityUserToken<System.Guid>

[src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs:2506](../src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs#L2506)

~~~csharp
modelBuilder.Entity("Microsoft.AspNetCore.Identity.IdentityUserToken<System.Guid>", b =>
                {
                    b.Property<Guid>("UserId")
                        .HasColumnType("uuid");

                    b.Property<string>("LoginProvider")
                        .HasMaxLength(4000)
                        .HasColumnType("character varying(4000)");

                    b.Property<string>("Name")
                        .HasMaxLength(4000)
                        .HasColumnType("character varying(4000)");

                    b.Property<string>("Value")
                        .HasMaxLength(4000)
                        .HasColumnType("character varying(4000)");

                    b.HasKey("UserId", "LoginProvider", "Name");

                    b.ToTable("identity_user_tokens", (string)null);
                });
~~~

### GroupBuy.Domain.AcceptedMfaCode

[src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs:2528](../src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs#L2528)

~~~csharp
modelBuilder.Entity("GroupBuy.Domain.AcceptedMfaCode", b =>
                {
                    b.HasOne("GroupBuy.Infrastructure.IdentityAccount", null)
                        .WithMany()
                        .HasForeignKey("UserId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();
                });
~~~

### GroupBuy.Domain.AdminMfaChallenge

[src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs:2537](../src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs#L2537)

~~~csharp
modelBuilder.Entity("GroupBuy.Domain.AdminMfaChallenge", b =>
                {
                    b.HasOne("GroupBuy.Infrastructure.IdentityAccount", null)
                        .WithMany()
                        .HasForeignKey("UserId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();
                });
~~~

### GroupBuy.Domain.AuditLog

[src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs:2546](../src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs#L2546)

~~~csharp
modelBuilder.Entity("GroupBuy.Domain.AuditLog", b =>
                {
                    b.HasOne("GroupBuy.Domain.User", null)
                        .WithMany()
                        .HasForeignKey("ActorUserId")
                        .OnDelete(DeleteBehavior.Restrict);
                });
~~~

### GroupBuy.Domain.CampaignPriceTier

[src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs:2554](../src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs#L2554)

~~~csharp
modelBuilder.Entity("GroupBuy.Domain.CampaignPriceTier", b =>
                {
                    b.HasOne("GroupBuy.Domain.GroupBuyCampaign", null)
                        .WithMany()
                        .HasForeignKey("CampaignId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();
                });
~~~

### GroupBuy.Domain.CatalogImage

[src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs:2563](../src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs#L2563)

~~~csharp
modelBuilder.Entity("GroupBuy.Domain.CatalogImage", b =>
                {
                    b.HasOne("GroupBuy.Domain.Category", null)
                        .WithMany()
                        .HasForeignKey("CategoryId")
                        .OnDelete(DeleteBehavior.Restrict);

                    b.HasOne("GroupBuy.Domain.Seller", null)
                        .WithMany()
                        .HasForeignKey("SellerId")
                        .OnDelete(DeleteBehavior.Restrict);

                    b.HasOne("GroupBuy.Domain.Product", null)
                        .WithMany()
                        .HasForeignKey("SellerId", "ProductId")
                        .HasPrincipalKey("SellerId", "Id")
                        .OnDelete(DeleteBehavior.Restrict);
                });
~~~

### GroupBuy.Domain.Category

[src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs:2582](../src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs#L2582)

~~~csharp
modelBuilder.Entity("GroupBuy.Domain.Category", b =>
                {
                    b.HasOne("GroupBuy.Domain.Category", null)
                        .WithMany()
                        .HasForeignKey("ParentCategoryId")
                        .OnDelete(DeleteBehavior.Restrict);
                });
~~~

### GroupBuy.Domain.CustomerAddress

[src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs:2590](../src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs#L2590)

~~~csharp
modelBuilder.Entity("GroupBuy.Domain.CustomerAddress", b =>
                {
                    b.HasOne("GroupBuy.Domain.User", null)
                        .WithMany()
                        .HasForeignKey("CustomerId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();
                });
~~~

### GroupBuy.Domain.CustomerInterest

[src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs:2599](../src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs#L2599)

~~~csharp
modelBuilder.Entity("GroupBuy.Domain.CustomerInterest", b =>
                {
                    b.HasOne("GroupBuy.Domain.User", null)
                        .WithMany()
                        .HasForeignKey("CustomerId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.HasOne("GroupBuy.Domain.DiscoveryDemand", null)
                        .WithMany()
                        .HasForeignKey("DemandId")
                        .OnDelete(DeleteBehavior.Restrict);

                    b.HasOne("GroupBuy.Domain.Product", null)
                        .WithMany()
                        .HasForeignKey("ProductId")
                        .OnDelete(DeleteBehavior.Restrict);

                    b.HasOne("GroupBuy.Domain.DiscoveryDemand", null)
                        .WithMany()
                        .HasForeignKey("DemandId", "ServiceArea")
                        .HasPrincipalKey("Id", "ServiceArea")
                        .OnDelete(DeleteBehavior.Restrict);
                });
~~~

### GroupBuy.Domain.DiscoveryDemand

[src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs:2624](../src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs#L2624)

~~~csharp
modelBuilder.Entity("GroupBuy.Domain.DiscoveryDemand", b =>
                {
                    b.HasOne("GroupBuy.Domain.Category", null)
                        .WithMany()
                        .HasForeignKey("CategoryId")
                        .OnDelete(DeleteBehavior.Restrict);

                    b.HasOne("GroupBuy.Domain.User", null)
                        .WithMany()
                        .HasForeignKey("CreatedBy")
                        .OnDelete(DeleteBehavior.Restrict);

                    b.HasOne("GroupBuy.Domain.Product", null)
                        .WithMany()
                        .HasForeignKey("ProductId")
                        .OnDelete(DeleteBehavior.Restrict);
                });
~~~

### GroupBuy.Domain.GroupBuyCampaign

[src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs:2642](../src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs#L2642)

~~~csharp
modelBuilder.Entity("GroupBuy.Domain.GroupBuyCampaign", b =>
                {
                    b.HasOne("GroupBuy.Domain.User", null)
                        .WithMany()
                        .HasForeignKey("DecisionActorId")
                        .OnDelete(DeleteBehavior.Restrict);

                    b.HasOne("GroupBuy.Domain.Seller", null)
                        .WithMany()
                        .HasForeignKey("SellerId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.HasOne("GroupBuy.Domain.DiscoveryDemand", null)
                        .WithMany()
                        .HasForeignKey("OriginatingDemandId", "ServiceArea")
                        .HasPrincipalKey("Id", "ServiceArea")
                        .OnDelete(DeleteBehavior.Restrict);

                    b.HasOne("GroupBuy.Domain.ProductVariant", null)
                        .WithMany()
                        .HasForeignKey("SellerId", "ProductVariantId")
                        .HasPrincipalKey("SellerId", "Id")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.HasOne("GroupBuy.Domain.SellerLocation", null)
                        .WithMany()
                        .HasForeignKey("SellerId", "SellerLocationId")
                        .HasPrincipalKey("SellerId", "Id")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();
                });
~~~

### GroupBuy.Domain.GroupBuyReservation

[src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs:2676](../src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs#L2676)

~~~csharp
modelBuilder.Entity("GroupBuy.Domain.GroupBuyReservation", b =>
                {
                    b.HasOne("GroupBuy.Domain.GroupBuyCampaign", null)
                        .WithMany()
                        .HasForeignKey("CampaignId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.HasOne("GroupBuy.Domain.User", null)
                        .WithMany()
                        .HasForeignKey("CustomerUserId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();
                });
~~~

### GroupBuy.Domain.InstantOrder

[src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs:2691](../src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs#L2691)

~~~csharp
modelBuilder.Entity("GroupBuy.Domain.InstantOrder", b =>
                {
                    b.HasOne("GroupBuy.Domain.User", null)
                        .WithMany()
                        .HasForeignKey("CustomerId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.HasOne("GroupBuy.Domain.Seller", null)
                        .WithMany()
                        .HasForeignKey("SellerId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.HasOne("GroupBuy.Domain.ProductVariant", null)
                        .WithMany()
                        .HasForeignKey("SellerId", "ProductVariantId")
                        .HasPrincipalKey("SellerId", "Id")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.HasOne("GroupBuy.Domain.SellerLocation", null)
                        .WithMany()
                        .HasForeignKey("SellerId", "SellerLocationId")
                        .HasPrincipalKey("SellerId", "Id")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();
                });
~~~

### GroupBuy.Domain.InternalNotification

[src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs:2720](../src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs#L2720)

~~~csharp
modelBuilder.Entity("GroupBuy.Domain.InternalNotification", b =>
                {
                    b.HasOne("GroupBuy.Domain.User", null)
                        .WithMany()
                        .HasForeignKey("RecipientUserId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();
                });
~~~

### GroupBuy.Domain.Inventory

[src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs:2729](../src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs#L2729)

~~~csharp
modelBuilder.Entity("GroupBuy.Domain.Inventory", b =>
                {
                    b.HasOne("GroupBuy.Domain.Seller", null)
                        .WithMany()
                        .HasForeignKey("SellerId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.HasOne("GroupBuy.Domain.ProductVariant", null)
                        .WithMany()
                        .HasForeignKey("SellerId", "ProductVariantId")
                        .HasPrincipalKey("SellerId", "Id")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();
                });
~~~

### GroupBuy.Domain.OrderFulfillment

[src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs:2745](../src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs#L2745)

~~~csharp
modelBuilder.Entity("GroupBuy.Domain.OrderFulfillment", b =>
                {
                    b.HasOne("GroupBuy.Domain.PaymentOrder", null)
                        .WithMany()
                        .HasForeignKey("PaymentOrderId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.HasOne("GroupBuy.Domain.PickupRecord", null)
                        .WithMany()
                        .HasForeignKey("PickupId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.HasOne("GroupBuy.Domain.User", null)
                        .WithMany()
                        .HasForeignKey("VerifiedBy")
                        .OnDelete(DeleteBehavior.Restrict);
                });
~~~

### GroupBuy.Domain.PaymentOrder

[src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs:2765](../src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs#L2765)

~~~csharp
modelBuilder.Entity("GroupBuy.Domain.PaymentOrder", b =>
                {
                    b.HasOne("GroupBuy.Domain.GroupBuyCampaign", null)
                        .WithMany()
                        .HasForeignKey("CampaignId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.HasOne("GroupBuy.Domain.User", null)
                        .WithMany()
                        .HasForeignKey("CustomerId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.HasOne("GroupBuy.Domain.GroupBuyReservation", null)
                        .WithMany()
                        .HasForeignKey("ReservationId")
                        .OnDelete(DeleteBehavior.Restrict);
                });
~~~

### GroupBuy.Domain.PaymentRefund

[src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs:2785](../src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs#L2785)

~~~csharp
modelBuilder.Entity("GroupBuy.Domain.PaymentRefund", b =>
                {
                    b.HasOne("GroupBuy.Domain.PaymentOrder", null)
                        .WithMany()
                        .HasForeignKey("PaymentOrderId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();
                });
~~~

### GroupBuy.Domain.PhonePePaymentLink

[src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs:2794](../src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs#L2794)

~~~csharp
modelBuilder.Entity("GroupBuy.Domain.PhonePePaymentLink", b =>
                {
                    b.HasOne("GroupBuy.Domain.InstantOrder", null)
                        .WithMany()
                        .HasForeignKey("InstantOrderId")
                        .OnDelete(DeleteBehavior.Restrict);

                    b.HasOne("GroupBuy.Domain.PaymentOrder", null)
                        .WithMany()
                        .HasForeignKey("PaymentOrderId")
                        .OnDelete(DeleteBehavior.Restrict);
                });
~~~

### GroupBuy.Domain.PhonePeRefundLink

[src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs:2807](../src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs#L2807)

~~~csharp
modelBuilder.Entity("GroupBuy.Domain.PhonePeRefundLink", b =>
                {
                    b.HasOne("GroupBuy.Domain.PaymentRefund", null)
                        .WithMany()
                        .HasForeignKey("PaymentRefundId")
                        .OnDelete(DeleteBehavior.Restrict);

                    b.HasOne("GroupBuy.Domain.PhonePePaymentLink", null)
                        .WithMany()
                        .HasForeignKey("PhonePePaymentLinkId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();
                });
~~~

### GroupBuy.Domain.PickupRecord

[src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs:2821](../src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs#L2821)

~~~csharp
modelBuilder.Entity("GroupBuy.Domain.PickupRecord", b =>
                {
                    b.HasOne("GroupBuy.Domain.User", null)
                        .WithMany()
                        .HasForeignKey("CollectedByUserId")
                        .OnDelete(DeleteBehavior.Restrict);

                    b.HasOne("GroupBuy.Domain.User", null)
                        .WithMany()
                        .HasForeignKey("CustomerUserId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.HasOne("GroupBuy.Domain.GroupBuyReservation", null)
                        .WithMany()
                        .HasForeignKey("ReservationId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.HasOne("GroupBuy.Domain.GroupBuyCampaign", null)
                        .WithMany()
                        .HasForeignKey("SellerId", "CampaignId")
                        .HasPrincipalKey("SellerId", "Id")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();
                });
~~~

### GroupBuy.Domain.Product

[src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs:2848](../src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs#L2848)

~~~csharp
modelBuilder.Entity("GroupBuy.Domain.Product", b =>
                {
                    b.HasOne("GroupBuy.Domain.Category", null)
                        .WithMany()
                        .HasForeignKey("CategoryId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.HasOne("GroupBuy.Domain.Seller", null)
                        .WithMany()
                        .HasForeignKey("SellerId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();
                });
~~~

### GroupBuy.Domain.ProductVariant

[src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs:2863](../src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs#L2863)

~~~csharp
modelBuilder.Entity("GroupBuy.Domain.ProductVariant", b =>
                {
                    b.HasOne("GroupBuy.Domain.Product", null)
                        .WithMany()
                        .HasForeignKey("SellerId", "ProductId")
                        .HasPrincipalKey("SellerId", "Id")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();
                });
~~~

### GroupBuy.Domain.SandboxRefundReceipt

[src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs:2873](../src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs#L2873)

~~~csharp
modelBuilder.Entity("GroupBuy.Domain.SandboxRefundReceipt", b =>
                {
                    b.HasOne("GroupBuy.Domain.SandboxReceipt", null)
                        .WithMany()
                        .HasForeignKey("LocalOrderId")
                        .HasPrincipalKey("LocalOrderId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();
                });
~~~

### GroupBuy.Domain.Seller

[src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs:2883](../src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs#L2883)

~~~csharp
modelBuilder.Entity("GroupBuy.Domain.Seller", b =>
                {
                    b.HasOne("GroupBuy.Domain.User", null)
                        .WithMany()
                        .HasForeignKey("OwnerUserId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.HasOne("GroupBuy.Domain.User", null)
                        .WithMany()
                        .HasForeignKey("ReviewerUserId")
                        .OnDelete(DeleteBehavior.Restrict);
                });
~~~

### GroupBuy.Domain.SellerLocation

[src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs:2897](../src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs#L2897)

~~~csharp
modelBuilder.Entity("GroupBuy.Domain.SellerLocation", b =>
                {
                    b.HasOne("GroupBuy.Domain.Seller", null)
                        .WithMany()
                        .HasForeignKey("SellerId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();
                });
~~~

### GroupBuy.Domain.SupportTicket

[src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs:2906](../src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs#L2906)

~~~csharp
modelBuilder.Entity("GroupBuy.Domain.SupportTicket", b =>
                {
                    b.HasOne("GroupBuy.Domain.User", null)
                        .WithMany()
                        .HasForeignKey("CustomerId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();
                });
~~~

### GroupBuy.Domain.User

[src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs:2915](../src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs#L2915)

~~~csharp
modelBuilder.Entity("GroupBuy.Domain.User", b =>
                {
                    b.HasOne("GroupBuy.Infrastructure.IdentityAccount", null)
                        .WithOne()
                        .HasForeignKey("GroupBuy.Domain.User", "Id")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();
                });
~~~

### GroupBuy.Infrastructure.CustomerChallenge

[src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs:2924](../src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs#L2924)

~~~csharp
modelBuilder.Entity("GroupBuy.Infrastructure.CustomerChallenge", b =>
                {
                    b.HasOne("GroupBuy.Infrastructure.IdentityAccount", null)
                        .WithMany()
                        .HasForeignKey("UserId")
                        .OnDelete(DeleteBehavior.Restrict);
                });
~~~

### GroupBuy.Infrastructure.UserConsent

[src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs:2932](../src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs#L2932)

~~~csharp
modelBuilder.Entity("GroupBuy.Infrastructure.UserConsent", b =>
                {
                    b.HasOne("GroupBuy.Infrastructure.IdentityAccount", null)
                        .WithMany()
                        .HasForeignKey("UserId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();
                });
~~~

### Microsoft.AspNetCore.Identity.IdentityRoleClaim<System.Guid>

[src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs:2941](../src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs#L2941)

~~~csharp
modelBuilder.Entity("Microsoft.AspNetCore.Identity.IdentityRoleClaim<System.Guid>", b =>
                {
                    b.HasOne("Microsoft.AspNetCore.Identity.IdentityRole<System.Guid>", null)
                        .WithMany()
                        .HasForeignKey("RoleId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired();
                });
~~~

### Microsoft.AspNetCore.Identity.IdentityUserClaim<System.Guid>

[src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs:2950](../src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs#L2950)

~~~csharp
modelBuilder.Entity("Microsoft.AspNetCore.Identity.IdentityUserClaim<System.Guid>", b =>
                {
                    b.HasOne("GroupBuy.Infrastructure.IdentityAccount", null)
                        .WithMany()
                        .HasForeignKey("UserId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired();
                });
~~~

### Microsoft.AspNetCore.Identity.IdentityUserLogin<System.Guid>

[src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs:2959](../src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs#L2959)

~~~csharp
modelBuilder.Entity("Microsoft.AspNetCore.Identity.IdentityUserLogin<System.Guid>", b =>
                {
                    b.HasOne("GroupBuy.Infrastructure.IdentityAccount", null)
                        .WithMany()
                        .HasForeignKey("UserId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired();
                });
~~~

### Microsoft.AspNetCore.Identity.IdentityUserRole<System.Guid>

[src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs:2968](../src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs#L2968)

~~~csharp
modelBuilder.Entity("Microsoft.AspNetCore.Identity.IdentityUserRole<System.Guid>", b =>
                {
                    b.HasOne("Microsoft.AspNetCore.Identity.IdentityRole<System.Guid>", null)
                        .WithMany()
                        .HasForeignKey("RoleId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired();

                    b.HasOne("GroupBuy.Infrastructure.IdentityAccount", null)
                        .WithMany()
                        .HasForeignKey("UserId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired();
                });
~~~

### Microsoft.AspNetCore.Identity.IdentityUserToken<System.Guid>

[src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs:2983](../src/GroupBuy.Infrastructure/Migrations/MarketplaceDbModelSnapshot.cs#L2983)

~~~csharp
modelBuilder.Entity("Microsoft.AspNetCore.Identity.IdentityUserToken<System.Guid>", b =>
                {
                    b.HasOne("GroupBuy.Infrastructure.IdentityAccount", null)
                        .WithMany()
                        .HasForeignKey("UserId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired();
                });
~~~

