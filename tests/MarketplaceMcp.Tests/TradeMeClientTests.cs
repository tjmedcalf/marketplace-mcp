using System.Net;
using MarketplaceMcp.TradeMe;
using Microsoft.Extensions.Options;

namespace MarketplaceMcp.Tests;

public sealed class TradeMeClientTests
{
    private static readonly Uri BaseUrl = new("https://example.test/v1/");

    [Fact]
    public async Task SendsSignedRequestAndReturnsUpstreamResponse()
    {
        var settings = new TradeMeOptions
        {
            ConsumerKey = "test-key",
            ConsumerSecret = "test-secret",
            AccessToken = "test-token",
            AccessTokenSecret = "test-token-secret"
        };
        var upstream = new StubHttpHandler();
        using var client = CreateClient(settings, upstream);
        using var request = new HttpRequestMessage(HttpMethod.Get, "sample.json?limit=1");

        using var response = await client.SendAsync(request, CancellationToken.None);

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        Assert.Equal("""{"accepted":true}""", await response.Content.ReadAsStringAsync());
        Assert.Equal(new Uri(BaseUrl, "sample.json?limit=1"), upstream.RequestUri);
        Assert.Equal("OAuth", request.Headers.Authorization?.Scheme);
        string? authorization = request.Headers.Authorization?.Parameter;
        Assert.Contains("oauth_consumer_key=\"test-key\"", authorization);
        Assert.Contains("oauth_token=\"test-token\"", authorization);
        Assert.Contains("oauth_timestamp=\"137131201\"", authorization);
        Assert.Contains("oauth_signature=\"", authorization);
        Assert.DoesNotContain("test-secret", authorization);
        Assert.DoesNotContain("test-token-secret", authorization);
    }

    [Fact]
    public async Task MissingCredentialsPreventUpstreamRequest()
    {
        var upstream = new StubHttpHandler();
        using var client = CreateClient(new TradeMeOptions { ConsumerKey = "test-key" }, upstream);
        using var request = new HttpRequestMessage(HttpMethod.Get, "sample.json");

        var error = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            client.SendAsync(request, CancellationToken.None));

        Assert.Contains("TradeMe:ConsumerKey", error.Message);
        Assert.Null(upstream.RequestUri);
    }

    [Theory]
    [InlineData("https://untrusted.test/v1/sample.json")]
    [InlineData("//untrusted.test/v1/sample.json")]
    [InlineData("../sample.json")]
    public async Task RejectsRequestsOutsideTheApiBaseUrl(string target)
    {
        var upstream = new StubHttpHandler();
        using var client = CreateClient(new TradeMeOptions(), upstream);
        using var request = new HttpRequestMessage(HttpMethod.Get, target);

        await Assert.ThrowsAsync<ArgumentException>(() => client.SendAsync(request, CancellationToken.None));

        Assert.Null(upstream.RequestUri);
    }

    private static TradeMeClient CreateClient(TradeMeOptions settings, HttpMessageHandler upstream)
    {
        var signingHandler = new OAuthSigningHandler(Options.Create(settings), new FixedClock())
        {
            InnerHandler = upstream
        };
        return new TradeMeClient(new HttpClient(signingHandler) { BaseAddress = BaseUrl });
    }

    private sealed class StubHttpHandler : HttpMessageHandler
    {
        public Uri? RequestUri { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            RequestUri = request.RequestUri;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.Accepted)
            {
                Content = new StringContent("""{"accepted":true}""")
            });
        }
    }

    private sealed class FixedClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => DateTimeOffset.FromUnixTimeSeconds(137131201);
    }
}
