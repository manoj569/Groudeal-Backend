namespace GroupBuy.Domain;

// Responses attach to existing customer/seller support records, not new tickets.
public sealed class SupportResponse : Entity
{
    public Guid? CustomerTicketId { get; set; }
    public Guid? SellerIssueId { get; set; }
    public Guid AuthorUserId { get; set; }
    public bool Internal { get; set; }
    public string BodyCiphertext { get; set; } = "";
    public DateTimeOffset CreatedAtUtc { get; set; }
}
