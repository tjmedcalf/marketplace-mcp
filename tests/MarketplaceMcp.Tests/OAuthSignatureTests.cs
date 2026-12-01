using System.Text;
using MarketplaceMcp.TradeMe;

namespace MarketplaceMcp.Tests;

public sealed class OAuthSignatureTests
{
    [Theory]
    [InlineData("j49sk3j29djd", "dh893hdasih9", "r6/TJjbCOr97/+UU0NsvSne7s5g=")]
    [InlineData("ECrDNoq1VYzzzzzzzzzyAK7TwZNtPnkqatqZZZZ", "just-a-string    asdasd", "wsdNmjGB7lvis0UJuPAmjvX/PXw=")]
    public async Task SignsRfc5849PostExample(string consumerSecret, string tokenSecret, string expectedSignature)
    {
        // RFC 5849 §3.4.1.1 base string, plus oauthlib's variant with spaces in the signing key.
        using var request = new HttpRequestMessage(
            HttpMethod.Post, "http://example.com:80/request?b5=%3D%253D&a3=a&c%40=&a2=r%20b")
        {
            Content = new StringContent("c2&a3=2+q", Encoding.UTF8, "application/x-www-form-urlencoded")
        };
        var credentials = new TradeMeOptions
        {
            ConsumerKey = "9djdj82h48djs9d2",
            ConsumerSecret = consumerSecret,
            AccessToken = "kkk9d7dh3k39sjv7",
            AccessTokenSecret = tokenSecret
        };

        var header = await OAuthSignature.CreateAuthorizationAsync(request, credentials, "7d8f3e4a", "137131201",
            CancellationToken.None);

        Assert.Equal("OAuth", header.Scheme);
        Assert.Equal(
            "oauth_consumer_key=\"9djdj82h48djs9d2\", oauth_nonce=\"7d8f3e4a\", " +
            "oauth_signature_method=\"HMAC-SHA1\", oauth_timestamp=\"137131201\", " +
            $"oauth_token=\"kkk9d7dh3k39sjv7\", oauth_signature=\"{Uri.EscapeDataString(expectedSignature)}\"",
            header.Parameter);
    }

    [Fact]
    public async Task ExcludesJsonBodyFromSignature()
    {
        var credentials = new TradeMeOptions
        {
            ConsumerKey = "key",
            ConsumerSecret = "secret",
            AccessToken = "token",
            AccessTokenSecret = "token-secret"
        };
        var uri = new Uri("https://example.test:8443/v1/sample.json?test=1");
        using var withoutBody = new HttpRequestMessage(HttpMethod.Post, uri);
        using var withBody = new HttpRequestMessage(HttpMethod.Post, uri)
        {
            Content = new StringContent("""{"price":5}""", Encoding.UTF8, "application/json")
        };

        var firstHeader = await OAuthSignature.CreateAuthorizationAsync(withoutBody, credentials, "nonce", "123",
            CancellationToken.None);
        var secondHeader = await OAuthSignature.CreateAuthorizationAsync(withBody, credentials, "nonce", "123",
            CancellationToken.None);

        Assert.Contains("oauth_signature=\"gqn62HddcbpFvzaHgGdbqkx3eW4%3D\"", firstHeader.Parameter);
        Assert.Equal(firstHeader, secondHeader);
    }
}
