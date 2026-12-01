# Marketplace MCP

Marketplace MCP is a single-user ASP.NET Core server for future Trade Me seller tools. The initial release exposes a stateless MCP Streamable HTTP endpoint at `/mcp`. Clients can connect and negotiate MCP without Trade Me credentials. The server currently advertises no tools and makes no Trade Me API calls.

## Local setup

Install the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0), then run these commands from the repository root.

```sh
dotnet restore
dotnet build --no-restore
dotnet test --no-build --no-restore
dotnet run --project src/MarketplaceMcp --no-build
```

The default listener is `http://127.0.0.1:5000`. If the port is occupied, pass a different loopback port with `-- --urls http://127.0.0.1:5100`.

## Trade Me configuration

`TradeMe:Environment` defaults to `Sandbox`, using `https://api.tmsandbox.co.nz/v1/`. The production base URL is `https://api.trademe.co.nz/v1/`. Set the environment to `Production` only after API approval and with matching production credentials. Both base URLs are configurable and must be absolute HTTPS URLs with a trailing slash, without user info, a query or a fragment.

For future authenticated requests, obtain the four credentials externally and use .NET User Secrets in Development. [The example configuration](src/MarketplaceMcp/appsettings.example.json) shows the key names and placeholder values. Put the actual credentials in a private JSON file outside the checkout, then import them with:

```sh
dotnet user-secrets set --project src/MarketplaceMcp < /path/to/private/trademe-secrets.json
ASPNETCORE_ENVIRONMENT=Development dotnet run --project src/MarketplaceMcp
```

For deployment, inject `TradeMe__ConsumerKey`, `TradeMe__ConsumerSecret`, `TradeMe__AccessToken`, and `TradeMe__AccessTokenSecret` through your secret manager or deployment environment. The corresponding endpoint settings are `TradeMe__Environment`, `TradeMe__SandboxBaseUrl`, and `TradeMe__ProductionBaseUrl`. The client checks for credentials when sending an authenticated request.

Trade Me OAuth authenticates outbound requests. The inbound MCP endpoint is unauthenticated and intended for loopback use. Before exposing it remotely, put it behind HTTPS and an authentication and authorization layer that limits access to the intended seller and clients. Configure `AllowedHosts` for the exact exposed host names. The default host filter permits loopback hosts and the endpoint rejects cross-origin browser requests.

## Test with MCP Inspector

With the server running and a Node.js version supported by [MCP Inspector](https://github.com/modelcontextprotocol/inspector), start the Inspector in a separate terminal.

```sh
npx @modelcontextprotocol/inspector
```

Open the Inspector URL printed in the terminal. Select **Streamable HTTP**, enter `http://127.0.0.1:5000/mcp`, and connect. Expect server name `marketplace-mcp` and no advertised tools. For a command-line handshake check with Inspector v2, use:

```sh
npx @modelcontextprotocol/inspector --cli http://127.0.0.1:5000/mcp --method initialize --format json
```

The xUnit suite checks OAuth signatures against known vectors, exercises the signed HTTP pipeline with a fake upstream, and checks MCP initialization and host/origin filtering in process. Live sandbox validation of signing and specific operations can be performed when the corresponding tools are added.

## Project structure

- `src/MarketplaceMcp/Program.cs` wires up the official MCP SDK, HTTP transport and dependencies.
- `src/MarketplaceMcp/TradeMe/` contains the typed API client, configuration and OAuth 1.0a HMAC-SHA1 signing handler. The handler signs each outgoing request using its URL and eligible parameters. The client constrains requests to the configured base URL and disables automatic redirects.
- `tests/MarketplaceMcp.Tests/` contains automated tests. Add operation-specific client methods, DTOs and tests alongside each future tool.

### Trade Me API definitions

The [unofficial definitions](https://github.com/nzduck/trademe-api-doc) include an incomplete OpenAPI 3.1 sample with modular paths and source links. As a sample comparison, the archived Trade Me category documentation and the OpenAPI definition both describe a public `GET /v1/categories/{number}.{file_format}` operation. Direct access to the [live Trade Me reference](https://developer.trademe.co.nz/api-reference) was blocked during implementation. Verify paths, parameters, schemas and permissions against the current official documentation before adding each tool.

[Kiota](https://github.com/microsoft/kiota) can generate a typed C# client from a curated OpenAPI document. [NSwag](https://github.com/RicoSuter/NSwag) can also generate C# clients, but its documented OpenAPI 3.0 support makes the sample's 3.1 schemas a compatibility check. Either approach requires maintaining and validating a subset of the specification, plus wiring in Trade Me's OAuth signing. The [dataset's usage terms](https://github.com/nzduck/trademe-api-doc/blob/main/LICENSE.md) describe reference and development use but do not clearly grant redistribution rights for the derived definitions. The foundation uses a typed `HttpClient` and includes no third-party definitions or generated code.
