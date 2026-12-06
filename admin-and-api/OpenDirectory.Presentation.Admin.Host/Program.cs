using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.HttpOverrides;
using OpenDirectory.Presentation.Admin.Host.Endpoints;
using OpenDirectory.Application;
using OpenDirectory.Application.Abstractions;
using OpenDirectory.Infrastructure;
using OpenDirectory.Infrastructure.Persistence;
using OpenDirectory.Presentation.Web.Shared;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

// ---- Logging (same Serilog set-up as the public API) ------------------------------------------------------
builder.Host.UseSerilog((context, services, configuration) => configuration
    .ReadFrom.Configuration(context.Configuration)
    .ReadFrom.Services(services)
    .Enrich.FromLogContext());

// ---- Services -----------------------------------------------------------------------------------------
// The admin portal talks to the domain through the Application services directly; it never calls the public API.
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddPersistence(builder.Configuration);
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, HttpContextCurrentUser>();

builder.Services.AddJwtAuthentication(builder.Configuration);
builder.Services.AddAuthorization(o => o.AddPolicy(GatewayExtensions.AdminPolicy, p => p
    .RequireAuthenticatedUser()
    .RequireRole("Admin")));

builder.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    var permits = builder.Configuration.GetValue("RateLimiting:AuthPermitLimit", 10);
    o.AddPolicy(GatewayExtensions.AuthRateLimitPolicy, http => RateLimitPartition.GetFixedWindowLimiter(
        http.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = permits, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
});

builder.Services.AddHealthChecks().AddCheck<DatabaseHealthCheck>("database", tags: ["ready"]);

var app = builder.Build();

// ---- Pipeline -----------------------------------------------------------------------------------------
app.UseForwardedHeaders(new ForwardedHeadersOptions { ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto });
app.UseMiddleware<CorrelationIdMiddleware>();
app.UseMiddleware<SecurityHeadersMiddleware>();
app.UseSerilogRequestLogging();
app.UseMiddleware<ExceptionHandlingMiddleware>();

// app.UseBlazorFrameworkFiles();
// app.UseStaticFiles();
app.MapStaticAssets();

app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapGateway();
app.MapHealthChecks("/health", new() { Predicate = _ => false });
app.MapHealthChecks("/health/ready", new() { Predicate = check => check.Tags.Contains("ready") });

// Client-side routing: every other URL is served by the Blazor WebAssembly app.
app.MapFallbackToFile("index.html");

app.Run();

public partial class Program;
