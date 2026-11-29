using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;

namespace GroupBuy.Infrastructure.Payments.PhonePe;

public sealed class PhonePeOrderStatusService(
    IHttpClientFactory httpClientFactory,
    IPhonePeTokenService tokenService,
    IOptions<PhonePeOptions> options)
    : IPhonePeOrderStatusService
{
    private readonly PhonePeOptions _options = options.Value;

    public async Task<PhonePeOrderStatusResponse>
        GetOrderStatusAsync(
            string merchantOrderId,
            CancellationToken cancellationToken = default)
    {
        if (!_options.Enabled)
        {
            throw new InvalidOperationException(
                "PhonePe integration is disabled.");
        }

        _options.Validate();

        if (string.IsNullOrWhiteSpace(merchantOrderId) ||
            !Regex.IsMatch(
                merchantOrderId,
                @"\A[A-Za-z0-9_-]{1,63}\z"))
        {
            throw new ArgumentException(
                "Invalid merchant order ID.",
                nameof(merchantOrderId));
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
            $"{baseUrl}/checkout/v2/order/" +
            $"{Uri.EscapeDataString(merchantOrderId)}/status" +
            "?details=true";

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
                $"PhonePe order verification failed. HTTP " +
                $"{(int)response.StatusCode}.",
                null,
                response.StatusCode);
        }

        var result = await response.Content
            .ReadFromJsonAsync<PhonePeOrderStatusResponse>(
                cancellationToken: cancellationToken);

        if (result is null ||
            string.IsNullOrWhiteSpace(result.OrderId) ||
            string.IsNullOrWhiteSpace(result.State) ||
            result.Amount < 100)
        {
            throw new InvalidOperationException(
                "Invalid PhonePe order status response.");
        }

        return result;
    }
}