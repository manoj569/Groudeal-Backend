namespace GroupBuy.Domain;

// Metadata only. Image bytes belong to the configured blob provider, never PostgreSQL.
public sealed class CatalogImage : TrackedEntity
{
    public Guid? SellerId { get; set; }
    public Guid? ProductId { get; set; }
    public Guid? CategoryId { get; set; }
    public string Kind { get; set; } = "product";
    public int SortOrder { get; set; }
    public string StorageKey { get; set; } = "";
    public string AltText { get; set; } = "";
    public int Width { get; set; }
    public int Height { get; set; }
    public int ByteLength { get; set; }
    public bool IsActive { get; set; } = true;
}
