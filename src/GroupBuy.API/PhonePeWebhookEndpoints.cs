using System.Text.Json;
using GroupBuy.Infrastructure.Payments.PhonePe;
using Microsoft.Extensions.Options;

namespace GroupBuy.API;

public static class PhonePeWebhookEndpoints
{
    private static readonly JsonSerializerOptions JsonOptions =
        new(JsonSerializerDefaults.Web);

    public static IEndpointRouteBuilder MapPhonePeWebhooks(
        this IEndpointRouteBuilder app)
    {
        app.MapPost(
            "/api/v1/webhooks/phonepe",
            ReceiveWebhookAsync)
            .AllowAnonymous()
            .ExcludeFromDescription();

        return app;
    }

    private static async Task<IResult> ReceiveWebhookAsync(
        HttpContext context,
        IOptions<PhonePeOptions> phonePeOptions,
        IOptions<PhonePeWebhookOptions> webhookOptions,
        IPhonePeWebhookAuthenticator authenticator,
        IPhonePeWebhookInboxService inbox,
        CancellationToken cancellationToken)
    {
        if (!phonePeOptions.Value.Enabled ||
            !webhookOptions.Value.WebhookEnabled)
        {
            return Results.NotFound();
        }

        var authorization =
            context.Request.Headers.Authorization;

        if (authorization.Count != 1 ||
            !authenticator.Authenticate(authorization[0]))
        {
            return Results.Unauthorized();
        }

        if (!context.Request.HasJsonContentType())
        {
            return Results.StatusCode(
                StatusCodes.Status415UnsupportedMediaType);
        }

        PhonePeWebhookPayload? webhook;

        try
        {
            webhook = await JsonSerializer
                .DeserializeAsync<PhonePeWebhookPayload>(
                    context.Request.Body,
                    JsonOptions,
                    cancellationToken);
        }
        catch (JsonException)
        {
            return Results.BadRequest(new
            {
                message = "Invalid webhook payload."
            });
        }

        if (webhook is null ||
            string.IsNullOrWhiteSpace(webhook.Event) ||
            webhook.Payload is null)
        {
            return Results.BadRequest(new
            {
                message = "Invalid webhook event."
            });
        }

        if (!PhonePeWebhookEvents.IsSupported(webhook.Event))
        {
            return Results.Ok(new
            {
                received = true,
                ignored = true
            });
        }

        try
        {
            await inbox.EnqueueAsync(
                webhook,
                cancellationToken);
        }
        catch (ArgumentException)
        {
            return Results.BadRequest(new
            {
                message = "Invalid webhook reference."
            });
        }

        return Results.Ok(new
        {
            received = true
        });
    }
}