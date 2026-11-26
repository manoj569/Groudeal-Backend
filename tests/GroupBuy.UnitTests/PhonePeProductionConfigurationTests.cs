using GroupBuy.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;

namespace GroupBuy.UnitTests;

public sealed class PhonePeProductionConfigurationTests
{
    private sealed class ProductionHost : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = "Production";
        public string ApplicationName { get; set; } = "tests";
        public string ContentRootPath { get; set; } = Path.GetTempPath();
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }

    private static Dictionary<string, string?> Settings() => new()
    {
        ["PhonePe:Enabled"] = "true",
        ["PhonePe:Environment"] = "Production",
        ["PhonePe:ClientId"] = "SYNTHETIC-CLIENT",
        ["PhonePe:ClientSecret"] = "SYNTHETIC-SECRET",
        ["PhonePe:ClientVersion"] = "1",
        ["PhonePe:MerchantAccountId"] = "SYNTHETIC-MERCHANT",
        ["PhonePe:LiveApproved"] = "true",
        ["PhonePe:ReadinessApproved"] = "true",
        ["PhonePe:CheckoutEnabled"] = "true",
        ["PhonePe:RedirectUrl"] = "https://example.invalid/return",
        ["PhonePe:AllowedCheckoutHosts"] = "checkout.example.invalid",
        ["PhonePe:WebhookEnabled"] = "true",
        ["PhonePe:WorkerEnabled"] = "true",
        ["PhonePe:RecoveryEnabled"] = "true",
        ["PhonePe:RefundDispatchEnabled"] = "true",
        ["PhonePe:RefundRecoveryEnabled"] = "true",
        ["Pilot:Enabled"] = "false"
    };

    [Theory]
    [InlineData("Enabled", "false")]
    [InlineData("Environment", "UAT")]
    [InlineData("ClientId", "PENDING")]
    [InlineData("ClientSecret", "PENDING")]
    [InlineData("MerchantAccountId", "PENDING")]
    [InlineData("LiveApproved", "false")]
    [InlineData("ReadinessApproved", "false")]
    [InlineData("WebhookEnabled", "false")]
    [InlineData("WorkerEnabled", "false")]
    [InlineData("RecoveryEnabled", "false")]
    [InlineData("RefundDispatchEnabled", "false")]
    [InlineData("RefundRecoveryEnabled", "false")]
    [InlineData("AllowedCheckoutHosts", "*.example.invalid")]
    [InlineData("RedirectUrl", "http://example.invalid/return")]
    [InlineData("GroupCheckoutEnabled", "true")]
    public void Production_rejects_unsafe_phonepe_configuration(string key, string value)
    {
        var settings = Settings();
        settings["PhonePe:" + key] = value;
        var config = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
        Assert.Throws<InvalidOperationException>(() => PilotConfiguration.Validate(config, new ProductionHost()));
    }

    [Fact]
    public void Disabled_phonepe_configuration_is_accepted()
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["PhonePe:Enabled"] = "false", ["Pilot:Enabled"] = "false"
        }).Build();
        PilotConfiguration.Validate(config, new ProductionHost());
    }

    [Fact]
    public void Approved_synthetic_configuration_passes_pilot_validation()
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(Settings()).Build();
        PilotConfiguration.Validate(config, new ProductionHost());
    }
}
