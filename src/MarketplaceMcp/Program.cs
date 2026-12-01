using MarketplaceMcp.TradeMe;
using Microsoft.Extensions.Options;
using ModelContextProtocol.AspNetCore;
using ModelContextProtocol.Protocol;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddMcpServer(options =>
    {
        options.ServerInfo = new Implementation { Name = "marketplace-mcp", Version = "0.1.0" };
    })
    .WithHttpTransport(options => options.SessionMode = HttpServerSessionMode.Stateless);

builder.Services.AddOptions<TradeMeOptions>()
    .BindConfiguration(TradeMeOptions.SectionName)
    .Validate(options => Enum.IsDefined(options.Environment), "TradeMe:Environment must be Sandbox or Production.")
    .Validate(options => TradeMeOptions.IsApiBaseUrl(options.SandboxBaseUrl),
        "TradeMe:SandboxBaseUrl must be an absolute HTTPS URL ending in a slash, without user info, a query or a fragment.")
    .Validate(options => TradeMeOptions.IsApiBaseUrl(options.ProductionBaseUrl),
        "TradeMe:ProductionBaseUrl must be an absolute HTTPS URL ending in a slash, without user info, a query or a fragment.")
    .ValidateOnStart();

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddTransient<OAuthSigningHandler>();
builder.Services.AddHttpClient<TradeMeClient>((services, client) =>
    {
        client.BaseAddress = services.GetRequiredService<IOptions<TradeMeOptions>>().Value.BaseUrl;
    })
    .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
    {
        AllowAutoRedirect = false,
        UseCookies = false
    })
    .RemoveAllLoggers()
    .AddHttpMessageHandler<OAuthSigningHandler>();

var app = builder.Build();

app.Use(async (context, next) =>
{
    var request = context.Request;
    if (request.Headers.TryGetValue("Origin", out var origin) &&
        (origin.Count != 1 || !string.Equals(origin[0], $"{request.Scheme}://{request.Host}",
            StringComparison.OrdinalIgnoreCase)))
    {
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        return;
    }

    await next(context);
});

app.MapMcp("/mcp");

app.Run();
