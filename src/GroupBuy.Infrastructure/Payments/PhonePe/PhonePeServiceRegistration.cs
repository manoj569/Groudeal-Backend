using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace GroupBuy.Infrastructure.Payments.PhonePe;

public static class PhonePeServiceRegistration
{
    public static IServiceCollection AddPhonePeIntegration(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddOptions<PhonePeOptions>()
            .Bind(configuration.GetSection(
                PhonePeOptions.SectionName))
            .Validate(options =>
            {
                try
                {
                    options.Validate();
                    return true;
                }
                catch (InvalidOperationException)
                {
                    return false;
                }
            }, "Invalid PhonePe configuration.")
            .ValidateOnStart();

        services.AddOptions<PhonePeWebhookOptions>()
            .Bind(configuration.GetSection(
                PhonePeOptions.SectionName))
            .Validate(options =>
            {
                try
                {
                    options.Validate();
                    return true;
                }
                catch (InvalidOperationException)
                {
                    return false;
                }
            }, "Invalid PhonePe webhook configuration.")
            .ValidateOnStart();

        services.AddHttpClient("PhonePe", client =>
        {
            client.Timeout = TimeSpan.FromSeconds(30);
        })
        .ConfigurePrimaryHttpMessageHandler(() =>
            new HttpClientHandler
            {
                AllowAutoRedirect = false,
                UseCookies = false
            });

        services.AddSingleton<
            IPhonePeTokenService,
            PhonePeTokenService>();

        services.AddScoped<
            IPhonePeClient,
            PhonePeClient>();

        services.AddScoped<
            IPhonePeOrderStatusService,
            PhonePeOrderStatusService>();

        services.AddScoped<
            IPhonePeRefundService,
            PhonePeRefundService>();

        services.AddScoped<
            IPhonePeRefundStatusService,
            PhonePeRefundStatusService>();

        services.AddSingleton<
            IPhonePeWebhookAuthenticator,
            PhonePeWebhookAuthenticator>();

        services.AddScoped<
            IPhonePeWebhookInboxService,
            PhonePeWebhookInboxService>();

        services.AddScoped<
            IPhonePeWebhookLeaseService,
            PhonePeWebhookLeaseService>();

        services.AddScoped<
            IPhonePeWebhookVerificationService,
            PhonePeWebhookVerificationService>();

        services.AddScoped<
            IPhonePePaymentLinkService,
            PhonePePaymentLinkService>();

        services.AddScoped<
            IPhonePeRefundLinkService,
            PhonePeRefundLinkService>();

        services.AddScoped<
            IPhonePeReconciliationTransaction,
            PhonePeReconciliationTransaction>();

        services.AddScoped<
            PhonePeCheckoutPreparationService>();

        services.AddHostedService<
            PhonePeWebhookWorker>();

        services.AddScoped<PhonePeCheckoutInitiationService>();

        services.AddHostedService<PhonePeRecoveryWorker>();
        services.AddHostedService<PhonePeRefundDispatchWorker>();
        services.AddHostedService<PhonePeRefundRecoveryWorker>();

        return services;
    }
}
