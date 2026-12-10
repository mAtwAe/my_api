var builder = WebApplication.CreateBuilder(args);

// On AWS (APP_STAGE is "dev" or "prod"), load settings from AWS Systems Manager Parameter Store.
// A parameter named /my-api/<stage>/Greeting becomes the setting "Greeting", and
// /my-api/<stage>/AllowedOrigins/0 becomes "AllowedOrigins:0". These override appsettings.json.
// Settings are re-read every 5 minutes. Locally and in tests (no APP_STAGE) this is skipped.
var stage = Environment.GetEnvironmentVariable("APP_STAGE");
if (!string.IsNullOrWhiteSpace(stage))
{
    builder.Configuration.AddSystemsManager($"/my-api/{stage}", optional: true, reloadAfter: TimeSpan.FromMinutes(5));
}

// When running on AWS Lambda, requests come from API Gateway (HTTP API).
// When running locally (dotnet run), this does nothing and Kestrel is used as normal.
builder.Services.AddAWSLambdaHosting(LambdaEventSource.HttpApi);

// CORS: which websites are allowed to call this API from the browser.
// Allowed sites are listed in appsettings.json under "AllowedOrigins".
// In Development, any http://localhost:<port> is also allowed (flutter run uses a random port).
var allowedOrigins = builder.Configuration.GetSection("AllowedOrigins").Get<string[]>() ?? [];
var isDevelopment = builder.Environment.IsDevelopment();

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy => policy
        .SetIsOriginAllowed(origin =>
            allowedOrigins.Contains(origin, StringComparer.OrdinalIgnoreCase) ||
            (isDevelopment && Uri.TryCreate(origin, UriKind.Absolute, out var uri) && uri.IsLoopback))
        .AllowAnyHeader()
        .AllowAnyMethod());
});

var app = builder.Build();

// Server errors: log a "SERVER_ERROR" line for any unhandled exception or 5xx response.
// On AWS, a CloudWatch metric filter counts these lines; the alarm on that count rolls back
// a gradual (canary) deployment automatically. Do not change the "SERVER_ERROR" text.
app.Use(async (context, next) =>
{
    try
    {
        await next(context);
        if (context.Response.StatusCode >= 500)
        {
            app.Logger.LogError("SERVER_ERROR {StatusCode} {Method} {Path}",
                context.Response.StatusCode, context.Request.Method, context.Request.Path);
        }
    }
    catch (Exception ex) when (!context.Response.HasStarted)
    {
        app.Logger.LogError(ex, "SERVER_ERROR unhandled exception {Method} {Path}",
            context.Request.Method, context.Request.Path);
        context.Response.Clear();
        context.Response.StatusCode = StatusCodes.Status500InternalServerError;
        await context.Response.WriteAsJsonAsync(new { error = "Internal server error" });
    }
});

app.UseCors();

app.MapGet("/", () => "my_api is running");

app.MapGet("/api/health", () => Results.Ok(new
{
    status = "ok",
    stage = stage ?? "local",
    environment = app.Environment.EnvironmentName,
    timeUtc = DateTime.UtcNow
}));

// "Greeting" comes from appsettings.json, or Parameter Store on AWS (read on each request,
// so a changed parameter shows up after the next 5-minute reload).
app.MapGet("/api/hello", (string? name, IConfiguration config) => Results.Ok(new
{
    message = $"{config["Greeting"] ?? "Hello"}, {(string.IsNullOrWhiteSpace(name) ? "Flutter" : name)}!"
}));

app.Run();
