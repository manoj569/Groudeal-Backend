using GroupBuy.Domain;

namespace GroupBuy.Application;

public record CustomerAccountOverview(
    string DisplayName,
    bool ProfileCompleted,
    bool EmailVerified,
    bool PhoneVerified,
    int SavedAddressCount,
    Guid? DefaultAddressId,
    int UnreadNotificationCount,
    int OrderCount,
    int DemandCount,
    CustomerSellerState Seller);

public record CustomerSellerState(
    bool Exists,
    Guid? SellerId,
    VerificationStatus? VerificationStatus,
    ResourceStatus? Status);

public record CustomerAddressRequest(
    CustomerAddressLabel Label,
    string? CustomLabel,
    DeliveryAddress Address,
    bool IsDefault = false);

public record CustomerAddressResponse(
    Guid Id,
    CustomerAddressLabel Label,
    string? CustomLabel,
    bool IsDefault,
    DeliveryAddress Address,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset UpdatedAtUtc);

public record CreateSupportTicketRequest(
    string Category,
    string Subject,
    string Message);

public record SupportTicketResponse(
    Guid Id,
    string Category,
    string Subject,
    string Message,
    SupportTicketStatus Status,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset UpdatedAtUtc,
    DateTimeOffset? ResolvedAtUtc)
{
    public string? OrderSource { get; init; }
    public Guid? OrderId { get; init; }
}

public interface ICustomerProfile
{
    Task<CustomerAccountOverview> Overview(
        Actor actor,
        CancellationToken ct);

    Task<IReadOnlyList<CustomerAddressResponse>> Addresses(
        Actor actor,
        CancellationToken ct);

    Task<CustomerAddressResponse> Address(
        Actor actor,
        Guid id,
        CancellationToken ct);

    Task<CustomerAddressResponse> CreateAddress(
        Actor actor,
        CustomerAddressRequest request,
        CancellationToken ct);

    Task<CustomerAddressResponse> UpdateAddress(
        Actor actor,
        Guid id,
        CustomerAddressRequest request,
        CancellationToken ct);

    Task<CustomerAddressResponse> SetDefaultAddress(
        Actor actor,
        Guid id,
        CancellationToken ct);

    Task DeleteAddress(
        Actor actor,
        Guid id,
        CancellationToken ct);

    Task<PageResponse<SupportTicketResponse>> SupportTickets(
        Actor actor,
        PageRequest page,
        CancellationToken ct);

    Task<SupportTicketResponse> SupportTicket(
        Actor actor,
        Guid id,
        CancellationToken ct);

    Task<SupportTicketResponse> CreateSupportTicket(
        Actor actor,
        CreateSupportTicketRequest request,
        CancellationToken ct);
}
