namespace GroupBuy.Domain;

/// <summary>Approved MVP charges owned by Groudeal; excludes delivery and gateway charges.</summary>
public static class MvpCommercialPolicy
{
    public const decimal CommissionPercent = 0m;
    public const long CustomerPlatformFeeMinor = 0L;
}
