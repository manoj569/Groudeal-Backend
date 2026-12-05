namespace GroupBuy.Domain;

public enum CustomerAddressLabel
{
    Home,
    Work,
    Other
}

public enum SupportTicketStatus
{
    Open,
    InProgress,
    Resolved,
    Closed
}

public sealed class CustomerAddress : TrackedEntity
{
    public Guid CustomerId { get; set; }
    public CustomerAddressLabel Label { get; set; }
    public string? CustomLabel { get; set; }
    public bool IsDefault { get; set; }

    // Sensitive delivery-address details are stored as one protected payload.
    public string AddressCiphertext { get; set; } = "";
}

public sealed class SupportTicket : TrackedEntity
{
    public Guid? OrderId { get; set; }
    public string? OrderSource { get; set; }
    public Guid CustomerId { get; set; }
    public string Category { get; set; } = "";
    public string Subject { get; set; } = "";
    public string Message { get; set; } = "";
    public SupportTicketStatus Status { get; set; } = SupportTicketStatus.Open;
    public DateTimeOffset? ResolvedAtUtc { get; set; }
}
