using System.Net;
using System.Text;
using Microsoft.AspNetCore.Mvc.Testing;
using ModelContextProtocol.Client;

namespace MarketplaceMcp.Tests;

public sealed class McpEndpointTests(WebApplicationFactory<Program> app)
    : IClassFixture<WebApplicationFactory<Program>>
{
    [Fact]
    public async Task InitializesWithoutTradeMeCredentialsAndAdvertisesNoTools()
    {
        using var httpClient = app.CreateClient();
        var transport = new HttpClientTransport(new HttpClientTransportOptions
        {
            Endpoint = new Uri(httpClient.BaseAddress!, "/mcp"),
            TransportMode = HttpTransportMode.StreamableHttp
        }, httpClient);

        await using var client = await McpClient.CreateAsync(transport);

        Assert.Equal("marketplace-mcp", client.ServerInfo?.Name);
        Assert.Null(client.SessionId);
        Assert.Null(client.ServerCapabilities.Tools);
    }

    [Fact]
    public async Task RejectsCrossOriginRequests()
    {
        using var client = app.CreateClient();
        using var request = CreateInitializeRequest();
        request.Headers.Add("Origin", "https://untrusted.test");

        using var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task RejectsUnconfiguredHostNames()
    {
        using var client = app.CreateClient();
        using var request = CreateInitializeRequest();
        request.Headers.Host = "untrusted.test";

        using var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private static HttpRequestMessage CreateInitializeRequest()
    {
        var message = new HttpRequestMessage(HttpMethod.Post, "/mcp")
        {
            Content = new StringContent(
                """
                {"jsonrpc":"2.0","id":1,"method":"initialize","params":{
                  "protocolVersion":"2025-11-25","capabilities":{},
                  "clientInfo":{"name":"marketplace-mcp-tests","version":"1.0.0"}
                }}
                """, Encoding.UTF8, "application/json")
        };
        message.Headers.Accept.ParseAdd("application/json, text/event-stream");
        return message;
    }
}
