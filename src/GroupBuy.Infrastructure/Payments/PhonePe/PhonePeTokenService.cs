using System.Net.Http.Json;
using System.Globalization;
using Microsoft.Extensions.Options;

namespace GroupBuy.Infrastructure.Payments.PhonePe;

public sealed class PhonePeTokenService(
    IHttpClientFactory httpClientFactory,
    IOptions<PhonePeOptions> options,
    TimeProvider clock)
    : IPhonePeTokenService, IDisposable
{
    private readonly PhonePeOptions _options = options.Value;

    private readonly SemaphoreSlim _lock = new(1, 1);

    private string? _accessToken;

    private DateTimeOffset _expiresAt;

    public async Task<string> GetAccessTokenAsync(
        CancellationToken cancellationToken = default)
    {
        if (!_options.Enabled)
        {
            throw new InvalidOperationException(
                "PhonePe integration is disabled.");
        }

        _options.Validate();

        await _lock.WaitAsync(cancellationToken);

        try
        {
            if (!string.IsNullOrWhiteSpace(_accessToken) &&
                _expiresAt > clock.GetUtcNow().AddMinutes(2))
            {
                return _accessToken;
            }

            using var client =
                httpClientFactory.CreateClient("PhonePe");

            using var content = new FormUrlEncodedContent(
                new Dictionary<string, string>
                {
                    ["client_id"] = _options.ClientId,

                    ["client_secret"] = _options.ClientSecret,

                    ["client_version"] =
                        _options.ClientVersion.ToString(
                            CultureInfo.InvariantCulture),

                    ["grant_type"] = "client_credentials"
                });

            using var response = await client.PostAsync(
                _options.GetTokenUrl(),
                content,
                cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                throw new HttpRequestException(
                    $"PhonePe authentication failed. HTTP " +
                    $"{(int)response.StatusCode}.",
                    null,
                    response.StatusCode);
            }

            var token = await response.Content
                .ReadFromJsonAsync<PhonePeTokenResponse>(
                    cancellationToken: cancellationToken);

            if (token is null ||
                string.IsNullOrWhiteSpace(token.AccessToken) ||
                token.ExpiresAt <= 0 ||
                !string.Equals(
                    token.TokenType,
                    "O-Bearer",
                    StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    "Invalid PhonePe token response.");
            }

            var expiresAt =
                DateTimeOffset.FromUnixTimeSeconds(
                    token.ExpiresAt);

            if (expiresAt <= clock.GetUtcNow())
            {
                throw new InvalidOperationException(
                    "PhonePe returned an expired token.");
            }

            _accessToken = token.AccessToken;

            _expiresAt = expiresAt;

            return _accessToken;
        }
        finally
        {
            _lock.Release();
        }
    }

    public void Dispose()
    {
        _lock.Dispose();
    }
}