using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;

namespace GroupBuy.Infrastructure.Payments.PhonePe;

public sealed class PhonePeClient(
    IHttpClientFactory httpClientFactory,
    IPhonePeTokenService tokenService,
    IOptions<PhonePeOptions> options)
    : IPhonePeClient
{
    private readonly PhonePeOptions _options = options.Value;

    public async Task<PhonePePaymentResponse> CreatePaymentAsync(
        string merchantOrderId,
        long amountInPaise,
        int expirySeconds,
        CancellationToken cancellationToken = default)
    {
        _options.ValidatePaymentConfiguration();

        if (string.IsNullOrWhiteSpace(merchantOrderId) ||
            !Regex.IsMatch(
                merchantOrderId,
                @"\A[A-Za-z0-9_-]{1,63}\z"))
        {
            throw new ArgumentException(
                "Invalid merchant order ID.",
                nameof(merchantOrderId));
        }

        if (amountInPaise < 100)
        {
            throw new ArgumentOutOfRangeException(
                nameof(amountInPaise),
                "Minimum payment amount is INR 1.");
        }

        if (expirySeconds < 300 ||
            expirySeconds > _options.PaymentExpirySeconds)
        {
            throw new ArgumentOutOfRangeException(
                nameof(expirySeconds),
                "Invalid payment expiry.");
        }

        var token = await tokenService.GetAccessTokenAsync(
            cancellationToken);

        var payload = new PhonePePaymentRequest
        {
            MerchantOrderId = merchantOrderId,

            Amount = amountInPaise,

            ExpireAfter = expirySeconds,

            DisablePaymentRetry = true,

            PaymentFlow = new PhonePePaymentFlow
            {
                Type = "PG_CHECKOUT",

                MerchantUrls = new PhonePeMerchantUrls
                {
                    RedirectUrl = _options.RedirectUrl
                }
            }
        };

        using var client =
            httpClientFactory.CreateClient("PhonePe");

        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            _options.GetCreatePaymentUrl());

        request.Headers.Authorization =
            new AuthenticationHeaderValue(
                "O-Bearer",
                token);

        request.Headers.Accept.Add(
            new MediaTypeWithQualityHeaderValue(
                "application/json"));

        request.Content = JsonContent.Create(payload);

        using var response = await client.SendAsync(
            request,
            cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException(
                $"PhonePe payment creation failed. HTTP " +
                $"{(int)response.StatusCode}.",
                null,
                response.StatusCode);
        }

        var result = await response.Content
            .ReadFromJsonAsync<PhonePePaymentResponse>(
                cancellationToken: cancellationToken);

        if (result is null ||
            string.IsNullOrWhiteSpace(result.OrderId) ||
            string.IsNullOrWhiteSpace(result.State) ||
            result.ExpireAt <= 0 ||
            !Uri.TryCreate(
                result.RedirectUrl,
                UriKind.Absolute,
                out var paymentUri) ||
            paymentUri.Scheme != Uri.UriSchemeHttps ||
            !string.IsNullOrEmpty(paymentUri.UserInfo))
        {
            throw new InvalidOperationException(
                "Invalid PhonePe payment response.");
        }

        return result;
    }
}