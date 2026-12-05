using System.Text.Json;
using GroupBuy.Domain;

namespace GroupBuy.UnitTests;

public class CommercialRulesTests
{
    [Theory]
    [InlineData(1,100)] [InlineData(9,100)] [InlineData(10,80)] [InlineData(100,80)]
    public void Seller_slabs_use_inclusive_minimum_and_exclusive_maximum(int quantity, long expected)
    {
        CommercialSlab[] slabs = [new(1,10,100), new(10,null,80)];
        CommercialRules.Slabs(slabs, UnitOfMeasure.Piece);
        Assert.Equal(expected, CommercialRules.Price(slabs,quantity));
    }
    [Fact] public void Missing_slab_never_invents_price() => Assert.Null(CommercialRules.Price([new(5,10,100)], 3));
    [Fact] public void Overlap_rejected() => Assert.Throws<BusinessException>(() => CommercialRules.Slabs([new(1,10,100),new(9,null,90)],UnitOfMeasure.Piece));
    [Fact] public void Open_slab_must_be_last() => Assert.Throws<BusinessException>(() => CommercialRules.Slabs([new(1,null,100),new(10,null,90)],UnitOfMeasure.Piece));
    [Theory] [InlineData(UnitOfMeasure.Piece)] [InlineData(UnitOfMeasure.Pack)]
    public void Counts_cannot_be_fractional(UnitOfMeasure unit) => Assert.Throws<BusinessException>(()=>CommercialRules.Quantity(1.5m,unit));
    [Fact] public void Product_totals_round_once_in_paise() => Assert.Equal(101,CommercialRules.Total(201,0.5m));
    [Fact] public void Sub_rupee_checkout_fails() => Assert.Throws<BusinessException>(()=>CommercialRules.Total(99,1));
    [Fact] public void Javascript_unsafe_total_fails() => Assert.Throws<BusinessException>(()=>CommercialRules.Total(CommercialRules.MaximumMinor,2));
    [Fact] public void Equivalent_json_has_same_canonical_digest()
    {
        var a=JsonSerializer.Deserialize<JsonElement>("{\"b\":1.0,\"a\":true}");
        var b=JsonSerializer.Deserialize<JsonElement>("{\"a\":true,\"b\":1}");
        Assert.Equal(CommercialRules.Digest(CommercialRules.Canonical(a)), CommercialRules.Digest(CommercialRules.Canonical(b)));
    }
    [Fact] public void Actual_distance_uses_coordinate_pair()
    {
        Assert.Equal(0,CommercialRules.Distance(0,0,0,0));
        Assert.InRange(CommercialRules.Distance(0,0,0,0.01m),1100,1125);
    }
    [Fact] public void Invalid_coordinate_pair_rejected() => Assert.Throws<BusinessException>(()=>CommercialRules.Point(91,0));
}
