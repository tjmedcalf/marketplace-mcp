namespace MarketplaceMcp.TradeMe;

internal sealed class TradeMeClient(HttpClient httpClient) : IDisposable
{
    internal Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Uri baseUrl = httpClient.BaseAddress!;
        if (request.RequestUri is not { IsAbsoluteUri: false } relativeUri ||
            !Uri.TryCreate(baseUrl, relativeUri, out var destination) ||
            !baseUrl.IsBaseOf(destination) ||
            destination.UserInfo.Length != 0 ||
            destination.Fragment.Length != 0 ||
            request.Headers.Host is not null)
        {
            throw new ArgumentException("Trade Me requests must use a relative URI under the configured API base URL and its default Host header.",
                nameof(request));
        }

        request.RequestUri = destination;
        return httpClient.SendAsync(request, cancellationToken);
    }

    public void Dispose() => httpClient.Dispose();
}
