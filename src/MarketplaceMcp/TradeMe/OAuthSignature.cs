using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;

namespace MarketplaceMcp.TradeMe;

internal static class OAuthSignature
{
    internal static async Task<AuthenticationHeaderValue> CreateAuthorizationAsync(
        HttpRequestMessage request,
        TradeMeOptions credentials,
        string nonce,
        string timestamp,
        CancellationToken cancellationToken)
    {
        var oauth = new List<(string Name, string Value)>
        {
            ("oauth_consumer_key", credentials.ConsumerKey),
            ("oauth_nonce", nonce),
            ("oauth_signature_method", "HMAC-SHA1"),
            ("oauth_timestamp", timestamp),
            ("oauth_token", credentials.AccessToken)
        };

        Uri uri = request.RequestUri!;
        string query = uri.Query;
        var parameters = ReadParameters(query.Length == 0 ? "" : query[1..]).Concat(oauth);
        if (request.Content is { } content &&
            string.Equals(content.Headers.ContentType?.MediaType, "application/x-www-form-urlencoded",
                StringComparison.OrdinalIgnoreCase))
        {
            parameters = parameters.Concat(ReadParameters(await content.ReadAsStringAsync(cancellationToken)));
        }

        string normalizedParameters = string.Join("&", parameters
            .Where(pair => pair.Name != "oauth_signature")
            .Select(pair => (Name: Encode(pair.Name), Value: Encode(pair.Value)))
            .OrderBy(pair => pair.Name, StringComparer.Ordinal)
            .ThenBy(pair => pair.Value, StringComparer.Ordinal)
            .Select(pair => $"{pair.Name}={pair.Value}"));

        // RFC 5849 uses the request URI without its query and omits default ports.
        string host = uri.HostNameType == UriHostNameType.IPv6 ? uri.Host : uri.IdnHost;
        string authority = uri.IsDefaultPort ? host : $"{host}:{uri.Port}";
        string baseUri = $"{uri.Scheme}://{authority}{uri.AbsolutePath}";
        string signatureBase = $"{request.Method.Method.ToUpperInvariant()}&{Encode(baseUri)}&{Encode(normalizedParameters)}";
        string signingKey = $"{Encode(credentials.ConsumerSecret)}&{Encode(credentials.AccessTokenSecret)}";
        byte[] hash = HMACSHA1.HashData(Encoding.UTF8.GetBytes(signingKey), Encoding.UTF8.GetBytes(signatureBase));

        oauth.Add(("oauth_signature", Convert.ToBase64String(hash)));
        string header = string.Join(", ", oauth.Select(pair => $"{pair.Name}=\"{Encode(pair.Value)}\""));
        return new AuthenticationHeaderValue("OAuth", header);
    }

    private static string Encode(string value) => Uri.EscapeDataString(value);

    private static IEnumerable<(string Name, string Value)> ReadParameters(string encoded)
    {
        foreach (string parameter in encoded.Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            string[] pair = parameter.Split('=', 2);
            yield return (WebUtility.UrlDecode(pair[0]), pair.Length == 2 ? WebUtility.UrlDecode(pair[1]) : "");
        }
    }
}
