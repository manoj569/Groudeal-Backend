using GroupBuy.Infrastructure;

namespace GroupBuy.UnitTests;

public class IsolatedDevelopmentSafetyTests
{
    [Theory]
    [InlineData("remote")] [InlineData("localhost")] [InlineData("protected-port")] [InlineData("default-port")]
    [InlineData("wrong-database")] [InlineData("wrong-role")] [InlineData("weak-password")]
    public void Isolated_development_rejects_unowned_targets_before_connecting(string invalid)
    {
        var c=new Npgsql.NpgsqlConnectionStringBuilder {Host="127.0.0.1",Port=54329,Database=IsolatedDevelopmentSafety.Database,Username=IsolatedDevelopmentSafety.Runtime,Password=new string('x',40)};
        if(invalid=="remote")c.Host="example.invalid";if(invalid=="localhost")c.Host="localhost";
        if(invalid=="protected-port")c.Port=55432;if(invalid=="default-port")c.Port=5432;
        if(invalid=="wrong-database")c.Database="groupbuy_sprint51";if(invalid=="wrong-role")c.Username="groudeal_verifier";if(invalid=="weak-password")c.Password="short";
        Assert.Throws<InvalidOperationException>(()=>IsolatedDevelopmentSafety.ValidateTarget(c.ConnectionString,IsolatedDevelopmentSafety.Runtime));
    }
    [Fact] public void Isolated_development_accepts_only_explicit_owned_local_shape()
    {
        var c=new Npgsql.NpgsqlConnectionStringBuilder {Host="127.0.0.1",Port=54329,Database=IsolatedDevelopmentSafety.Database,Username=IsolatedDevelopmentSafety.Runtime,Password=new string('x',40)};
        Assert.Equal(54329,IsolatedDevelopmentSafety.ValidateTarget(c.ConnectionString,IsolatedDevelopmentSafety.Runtime).Port);
    }
}
