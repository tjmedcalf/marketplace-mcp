# AGENTS.md

## Project overview

Marketplace MCP is a lightweight Model Context Protocol (MCP) server wrapping the Trade Me REST API, enabling AI assistants to create and manage marketplace listings.

The initial implementation is a single-user proof of concept. Avoid designing for multi-user or commercial usage unless explicitly requested.

## Technology

- C# / .NET 10
- ASP.NET Core
- Official MCP C# SDK
- Streamable HTTP transport
- xUnit

Prefer built-in .NET capabilities over third-party dependencies where practical.

## Architecture

- Maintain a clear separation between MCP tools, the Trade Me API client and authentication.
- Keep MCP tool implementations lightweight.
- The MCP endpoint is `/mcp` and uses stateless Streamable HTTP. Register each tool only when its implementation is requested.
- Expose meaningful seller operations rather than directly mirroring REST endpoints.
- Use strongly typed request and response models.
- Use dependency injection and strongly typed configuration.
- Avoid premature abstraction, unnecessary interfaces, repository patterns, CQRS and additional architectural layers.
- Introduce abstractions when there is a demonstrated need, not an anticipated one.

## Trade Me API

Official reference:
https://developer.trademe.co.nz/api-reference

Unofficial structured API definitions:
https://github.com/nzduck/trademe-api-doc

- Treat official documentation as the source of truth.
- Verify endpoint paths, request parameters, response schemas and authentication requirements.
- Do not invent undocumented API behaviour.
- Implement only the endpoints and DTOs required by the current task.
- Support both sandbox and production environments through configuration.
- Default to the sandbox during development.

## Authentication and security

- Use OAuth 1.0a for authenticated Trade Me API requests.
- Route authenticated requests through the typed `TradeMeClient` and its signing handler. Keep credentials and authorization headers out of logs.
- Keep request signing separate from business logic.
- Obtain credentials through configuration, using .NET User Secrets locally and environment variables for deployment.
- Never commit or log credentials, tokens or secrets.
- Bind to localhost by default.
- Require HTTPS and inbound authentication and authorization before exposing the MCP endpoint remotely. Outbound Trade Me credentials do not authenticate MCP clients.
- Do not implement multi-user authentication unless requested.
- Publishing listings or incurring fees requires explicit user approval.

## Coding conventions

- Follow existing repository conventions.
- Prefer readable, idiomatic C#.
- Enable nullable reference types.
- Use asynchronous APIs for I/O operations.
- Propagate cancellation tokens where appropriate.
- Avoid unnecessary comments that merely restate the code.
- Avoid unrelated refactoring or formatting changes.
- Add dependencies only when they provide a clear benefit.

## Testing

- Use xUnit for automated tests.
- Run `dotnet build` and `dotnet test` from the repository root.
- Mock external HTTP requests.
- Automated tests must not require live credentials or network access.
- Cover meaningful behaviour, error handling and edge cases rather than targeting arbitrary coverage percentages.
- Validate OAuth request signing against known test vectors.
- Test MCP tool discovery and invocation where appropriate.
- Perform live sandbox integration testing only when explicitly requested.
- Never create or modify production listings during testing.

## Incremental development

Development is intentionally incremental.

- Implement only the functionality explicitly requested in the current task.
- Do not proactively implement additional MCP tools or API endpoints.
- Keep changes small, focused and independently reviewable.
- Avoid speculative infrastructure or abstractions for future features.
- Preserve existing public contracts unless changes are necessary for the requested task.
- Update relevant documentation alongside implementation changes.

## Git

- Do not commit, push, create branches or open pull requests unless explicitly requested.
- Preserve existing uncommitted changes.
- Do not revert changes made by the developer.
- Keep each implementation suitable for an atomic commit.

## Task completion

Before completing a task:

- Run relevant builds and tests.
- Review changes for unnecessary complexity and unintended scope expansion.
- Summarise the implementation and significant architectural decisions.
- Report test results, limitations and unresolved issues.
- Stop once the requested scope is complete.
