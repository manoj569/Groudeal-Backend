namespace GroupBuy.Domain;

public sealed class CustomerMvpPreference : TrackedEntity
{
    public Guid CustomerId { get; set; }
    public long Version { get; set; } = 1;
    public string PreferredLanguage { get; set; } = "en";
    public string? LocationCiphertext { get; set; }
}
