using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using MudBlazor.Services;
using OpenDirectory.Presentation.Admin.Client;
using OpenDirectory.Presentation.Admin.Client.Api;
using OpenDirectory.Presentation.Admin.Client.Auth;
using OpenDirectory.Presentation.Admin.Client.Services;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

var baseAddress = new Uri(builder.HostEnvironment.BaseAddress);

// ---- Authentication (JWT + refresh token) -------------------------------------------------------------
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<ITokenStore, LocalStorageTokenStore>();
builder.Services.AddSingleton<AuthSession>();
builder.Services.AddTransient<AuthorizedHandler>();
builder.Services.AddAuthorizationCore();
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddScoped<AuthenticationStateProvider, AdminAuthenticationStateProvider>();

builder.Services.AddHttpClient(HttpClientNames.Anonymous, c => c.BaseAddress = baseAddress);
builder.Services.AddHttpClient(HttpClientNames.Gateway, c => c.BaseAddress = baseAddress)
    .AddHttpMessageHandler<AuthorizedHandler>();

// ---- Gateway clients ----------------------------------------------------------------------------------
builder.Services.AddScoped<GatewayClient>();
builder.Services.AddScoped<IDashboardApi, DashboardApi>();
builder.Services.AddScoped<IAppInfoApi, AppInfoApi>();
builder.Services.AddScoped<IUsersApi, UsersApi>();
builder.Services.AddScoped<IBusinessesApi, BusinessesApi>();
builder.Services.AddScoped<IClaimsApi, ClaimsApi>();
builder.Services.AddScoped<ICatalogApi, CatalogApi>();
builder.Services.AddScoped<IRatingReportsApi, RatingReportsApi>();
builder.Services.AddScoped<IActivityApi, ActivityApi>();
builder.Services.AddScoped<ISupportMessagesApi, SupportMessagesApi>();
builder.Services.AddScoped<IBusinessReportsApi, BusinessReportsApi>();
builder.Services.AddScoped<IBannersApi, BannersApi>();

// ---- UI -----------------------------------------------------------------------------------------------
builder.Services.AddSingleton<ThemeService>();
builder.Services.AddMudServices(config =>
{
    config.SnackbarConfiguration.PositionClass = MudBlazor.Defaults.Classes.Position.BottomRight;
    config.SnackbarConfiguration.VisibleStateDuration = 4000;
});

var host = builder.Build();
await host.Services.GetRequiredService<ThemeService>().InitializeAsync();
await host.RunAsync();
