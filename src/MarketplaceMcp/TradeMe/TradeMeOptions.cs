namespace MarketplaceMcp.TradeMe;

internal enum TradeMeEnvironment
{
    Sandbox,
    Production
}

internal sealed class TradeMeOptions
{
    public const string SectionName = "TradeMe";

    public TradeMeEnvironment Environment { get; init; }
    public Uri SandboxBaseUrl { get; init; } = null!;
    public Uri ProductionBaseUrl { get; init; } = null!;
    public string ConsumerKey { get; init; } = "";
    public string ConsumerSecret { get; init; } = "";
    public string AccessToken { get; init; } = "";
    public string AccessTokenSecret { get; init; } = "";

    public Uri BaseUrl => Environment == TradeMeEnvironment.Sandbox ? SandboxBaseUrl : ProductionBaseUrl;

    public bool HasCredentials =>
        !string.IsNullOrWhiteSpace(ConsumerKey) &&
        !string.IsNullOrWhiteSpace(ConsumerSecret) &&
        !string.IsNullOrWhiteSpace(AccessToken) &&
        !string.IsNullOrWhiteSpace(AccessTokenSecret);

    public static bool IsApiBaseUrl(Uri? uri) =>
        uri is { IsAbsoluteUri: true, Scheme: "https" } &&
        uri.UserInfo.Length == 0 &&
        uri.Query.Length == 0 &&
        uri.Fragment.Length == 0 &&
        uri.AbsolutePath.EndsWith('/');
}
