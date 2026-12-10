var builder = WebApplication.CreateBuilder(args);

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

app.UseCors();

app.MapGet("/", () => "my_api is running");

app.MapGet("/api/health", () => Results.Ok(new
{
    status = "ok",
    stage = Environment.GetEnvironmentVariable("APP_STAGE") ?? "local",
    environment = app.Environment.EnvironmentName,
    timeUtc = DateTime.UtcNow
}));

app.MapGet("/api/hello", (string? name) => Results.Ok(new
{
    message = $"Hello, {(string.IsNullOrWhiteSpace(name) ? "Flutter" : name)}!"
}));

app.Run();
