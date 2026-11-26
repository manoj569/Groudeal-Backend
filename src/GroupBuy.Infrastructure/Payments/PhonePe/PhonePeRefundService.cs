using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;

namespace GroupBuy.Infrastructure.Payments.PhonePe;

public sealed class PhonePeRefundService(
    IHttpClientFactory httpClientFactory,
    IPhonePeTokenService tokenService,
    IOptions<PhonePeOptions> options)
    : IPhonePeRefundService
{
    private readonly PhonePeOptions _options = options.Value;

    public async Task<PhonePeRefundResponse> InitiateRefundAsync(
        string merchantRefundId,
        string originalMerchantOrderId,
        long amountInPaise,
        CancellationToken cancellationToken = default)
    {
        if (!_options.Enabled)
        {
            throw new InvalidOperationException(
                "PhonePe integration is disabled.");
        }

        _options.Validate();

        ValidateIdentifier(
            merchantRefundId,
            nameof(merchantRefundId));

        ValidateIdentifier(
            originalMerchantOrderId,
            nameof(originalMerchantOrderId));

        if (amountInPaise <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(amountInPaise),
                "Refund amount must be positive.");
        }

        var baseUrl =
            _options.Environment.Trim().ToUpperInvariant()
            switch
            {
                "PRODUCTION" =>
                    "https://api.phonepe.com/apis/pg",

                "UAT" =>
                    "https://api-preprod.phonepe.com/apis/pg-sandbox",

                _ => throw new InvalidOperationException(
                    "Invalid PhonePe environment.")
            };

        var url = $"{baseUrl}/payments/v2/refund";

        var token = await tokenService.GetAccessTokenAsync(
            cancellationToken);

        var payload = new PhonePeRefundRequest
        {
            MerchantRefundId = merchantRefundId,

            OriginalMerchantOrderId =
                originalMerchantOrderId,

            Amount = amountInPaise
        };

        using var client =
            httpClientFactory.CreateClient("PhonePe");

        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            url);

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
                $"PhonePe refund initiation failed. HTTP " +
                $"{(int)response.StatusCode}.",
                null,
                response.StatusCode);
        }

        var result = await response.Content
            .ReadFromJsonAsync<PhonePeRefundResponse>(
                cancellationToken: cancellationToken);

        if (result is null ||
            string.IsNullOrWhiteSpace(result.RefundId) ||
            string.IsNullOrWhiteSpace(result.State) ||
            result.Amount != amountInPaise)
        {
            throw new InvalidOperationException(
                "Invalid PhonePe refund response. " +
                "Refund reconciliation is required.");
        }

        return result;
    }

    private static void ValidateIdentifier(
        string value,
        string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value) ||
            !Regex.IsMatch(
                value,
                @"\A[A-Za-z0-9_-]{1,63}\z"))
        {
            throw new ArgumentException(
                "Invalid PhonePe identifier.",
                parameterName);
        }
    }
}