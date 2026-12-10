---
name: add-endpoint
description: Add or change an HTTP endpoint in my_api following the project's conventions - minimal API route in Program.cs, xUnit integration tests with WebApplicationFactory, and the README endpoints table. Use when the user asks for a new API route, endpoint or response change in my_api, or types /add-endpoint.
argument-hint: <METHOD /api/path - what it does>
---

# Add an endpoint

If not already on a feature branch, start with the `new-feature` skill (branch first, pull request at the end).

## 1. Code: `src/my_api/Program.cs`

- Use minimal APIs: `app.MapGet`, `app.MapPost`, `app.MapPut`, `app.MapDelete`.
- Put API routes under `/api/...`. Add them **before** `app.Run();`.
- Return `Results.Ok(new { ... })`; ASP.NET serialises property names in camelCase.
- Validate input and return `Results.BadRequest(new { error = "..." })` for bad input,
  `Results.NotFound()` when something doesn't exist.
- Keep endpoints small. If the logic grows beyond a few lines, move it into a class in
  `src/my_api/` and register it with `builder.Services`.

Example:
```csharp
app.MapGet("/api/time", () => Results.Ok(new { timeUtc = DateTime.UtcNow }));
```

## 2. Tests: `tests/my_api.Tests/`

- Add tests to `ApiEndpointTests.cs`, or a new `<Feature>EndpointTests.cs` with the same setup:
  `IClassFixture<WebApplicationFactory<Program>>` and `factory.CreateClient()`.
- Deserialize responses into a private `sealed record` (e.g. `private sealed record TimeResponse(DateTime TimeUtc);`).
- Cover: the normal case, variations with `[Theory]` + `[InlineData]`, and at least one bad-input case
  if the endpoint takes input.
- Run `dotnet test my_api.slnx`; all tests must pass.

## 3. Docs: `README.md`

Add a row to the **Endpoints** table: method, path, what it returns.

## Things to know (AWS Lambda)

- **No infrastructure change is needed.** API Gateway forwards every path (`/{proxy+}`) to the app.
- **CORS** already allows any method and header for the sites in `AllowedOrigins`.
- **Stateless:** Lambda can run several copies and recycle them at any time, so data kept in memory
  (static lists, dictionaries) is lost and not shared. Real data needs a database (e.g. DynamoDB).
- **Fast responses:** API Gateway times out after 30 seconds; the Lambda timeout is also 30 seconds.
- **No secrets in code.** Configuration goes in `appsettings.json` (non-secret) or Parameter Store.

## Finish

Continue with the `new-feature` skill from "Verify locally": build, test, commit, push, pull request, watch CI.
