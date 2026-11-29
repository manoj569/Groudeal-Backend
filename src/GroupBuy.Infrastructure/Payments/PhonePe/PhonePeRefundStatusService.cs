using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;

namespace GroupBuy.Infrastructure.Payments.PhonePe;

public sealed class PhonePeRefundStatusService(
    IHttpClientFactory httpClientFactory,
    IPhonePeTokenService tokenService,
    IOptions<PhonePeOptions> options)
    : IPhonePeRefundStatusService
{
    private readonly PhonePeOptions _options = options.Value;

    public async Task<PhonePeRefundStatusResponse>
        GetRefundStatusAsync(
            string merchantRefundId,
            CancellationToken cancellationToken = default)
    {
        if (!_options.Enabled)
        {
            throw new InvalidOperationException(
                "PhonePe integration is disabled.");
        }

        _options.Validate();

        if (string.IsNullOrWhiteSpace(merchantRefundId) ||
            !Regex.IsMatch(
                merchantRefundId,
                @"\A[A-Za-z0-9_-]{1,63}\z"))
        {
            throw new ArgumentException(
                "Invalid merchant refund ID.",
                nameof(merchantRefundId));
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

        var url =
            $"{baseUrl}/payments/v2/refund/" +
            $"{Uri.EscapeDataString(merchantRefundId)}/status";

        var token = await tokenService.GetAccessTokenAsync(
            cancellationToken);

        using var client =
            httpClientFactory.CreateClient("PhonePe");

        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            url);

        request.Headers.Authorization =
            new AuthenticationHeaderValue(
                "O-Bearer",
                token);

        request.Headers.Accept.Add(
            new MediaTypeWithQualityHeaderValue(
                "application/json"));

        using var response = await client.SendAsync(
            request,
            cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException(
                $"PhonePe refund verification failed. HTTP " +
                $"{(int)response.StatusCode}.",
                null,
                response.StatusCode);
        }

        var result = await response.Content
            .ReadFromJsonAsync<PhonePeRefundStatusResponse>(
                cancellationToken: cancellationToken);

        if (result is null ||
            string.IsNullOrWhiteSpace(result.RefundId) ||
            string.IsNullOrWhiteSpace(result.State) ||
            result.Amount <= 0)
        {
            throw new InvalidOperationException(
                "Invalid PhonePe refund status response.");
        }

        return result;
    }
}