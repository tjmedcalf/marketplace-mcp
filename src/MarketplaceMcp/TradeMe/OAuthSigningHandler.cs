using System.Globalization;
using Microsoft.Extensions.Options;

namespace MarketplaceMcp.TradeMe;

internal sealed class OAuthSigningHandler(IOptions<TradeMeOptions> options, TimeProvider clock) : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var settings = options.Value;
        if (!settings.HasCredentials)
        {
            throw new InvalidOperationException(
                "Configure TradeMe:ConsumerKey, ConsumerSecret, AccessToken and AccessTokenSecret before making Trade Me API requests.");
        }

        request.Headers.Authorization = await OAuthSignature.CreateAuthorizationAsync(
            request,
            settings,
            Guid.NewGuid().ToString("N"),
            clock.GetUtcNow().ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture),
            cancellationToken);

        return await base.SendAsync(request, cancellationToken);
    }
}
