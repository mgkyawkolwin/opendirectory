using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using OpenDirectory.Application.Abstractions;
using OpenDirectory.Application.Services;
using OpenDirectory.Domain.Entities;
using OpenDirectory.Domain.Enums;
using OpenDirectory.Infrastructure.Persistence;
using OpenDirectory.Application.Contracts.Api;
using OpenDirectory.Application.Contracts.Admin;

namespace OpenDirectory.Admin.Tests;

public class GatewayTests : IClassFixture<AdminHostFactory>
{
    private const string Api = "/bff/v1";
    private readonly AdminHostFactory _factory;

    public GatewayTests(AdminHostFactory factory)
    {
        _factory = factory;
        lock (factory) // the fixture is shared by the class; initialise the schema once
        {
            if (string.IsNullOrEmpty(factory.CategoryId)) factory.Initialize();
        }
    }

    private static string Unique(string prefix) => $"{prefix}-{Guid.NewGuid():N}";

    private async Task<AuthResponse> LoginAsync(string email = AdminHostFactory.AdminEmail, string password = AdminHostFactory.AdminPassword)
    {
        var response = await _factory.CreateClient().PostAsJsonAsync($"{Api}/auth/login", new { email, password }, Json.Options);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.ReadAsync<AuthResponse>())!;
    }

    private async Task<HttpClient> AdminClientAsync()
    {
        var client = _factory.CreateClient();
        client.Bearer((await LoginAsync()).AccessToken);
        return client;
    }

    private static async Task<string?> ErrorCodeAsync(HttpResponseMessage response)
    {
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return doc.RootElement.TryGetProperty("code", out var code) ? code.GetString() : null;
    }

    // ---- Authentication ------------------------------------------------------------------------------

    [Fact]
    public async Task Admin_can_sign_in_and_refresh_tokens()
    {
        var auth = await LoginAsync();
        Assert.Equal("Admin", auth.User.Role);
        Assert.False(string.IsNullOrWhiteSpace(auth.AccessToken));

        var response = await _factory.CreateClient().PostAsJsonAsync($"{Api}/auth/refresh", new { refreshToken = auth.RefreshToken }, Json.Options);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var refreshed = (await response.ReadAsync<AuthResponse>())!;
        Assert.NotEqual(auth.RefreshToken, refreshed.RefreshToken);

        // Rotation: the old refresh token is now burnt.
        var replay = await _factory.CreateClient().PostAsJsonAsync($"{Api}/auth/refresh", new { refreshToken = auth.RefreshToken }, Json.Options);
        Assert.Equal(HttpStatusCode.Unauthorized, replay.StatusCode);
    }

    [Fact]
    public async Task Logout_revokes_the_refresh_token()
    {
        var auth = await LoginAsync();
        var client = _factory.CreateClient();

        var logout = await client.PostAsJsonAsync($"{Api}/auth/logout", new { refreshToken = auth.RefreshToken }, Json.Options);
        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);

        var refresh = await client.PostAsJsonAsync($"{Api}/auth/refresh", new { refreshToken = auth.RefreshToken }, Json.Options);
        Assert.Equal(HttpStatusCode.Unauthorized, refresh.StatusCode);
    }

    [Fact]
    public async Task Regular_users_cannot_sign_in_to_the_portal()
    {
        var response = await _factory.CreateClient().PostAsJsonAsync($"{Api}/auth/login",
            new { email = AdminHostFactory.MemberEmail, password = AdminHostFactory.MemberPassword }, Json.Options);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal("ADMIN_REQUIRED", await ErrorCodeAsync(response));
    }

    [Fact]
    public async Task Wrong_password_is_rejected()
    {
        var response = await _factory.CreateClient().PostAsJsonAsync($"{Api}/auth/login",
            new { email = AdminHostFactory.AdminEmail, password = "nope-nope-1" }, Json.Options);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("INVALID_CREDENTIALS", await ErrorCodeAsync(response));
    }

    [Fact]
    public async Task Secured_endpoints_require_an_admin_token()
    {
        var anonymous = _factory.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync($"{Api}/dashboard")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync($"{Api}/users")).StatusCode);

        // A valid token of a non-admin (issued by the shared token service, e.g. from the mobile app).
        string memberToken;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var member = db.Users.Single(u => u.Id == _factory.MemberId);
            memberToken = scope.ServiceProvider.GetRequiredService<ITokenService>().CreateAccessToken(member).Value;
        }

        var memberClient = _factory.CreateClient();
        memberClient.Bearer(memberToken);
        Assert.Equal(HttpStatusCode.Forbidden, (await memberClient.GetAsync($"{Api}/dashboard")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await memberClient.GetAsync($"{Api}/businesses")).StatusCode);
    }

    [Fact]
    public async Task Unknown_gateway_routes_are_404_not_the_spa()
    {
        var response = await _factory.CreateClient().GetAsync($"{Api}/does-not-exist");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    // ---- Dashboard -----------------------------------------------------------------------------------

    [Fact]
    public async Task Dashboard_returns_series_and_breakdowns()
    {
        var client = await AdminClientAsync();
        var response = await client.GetAsync($"{Api}/dashboard?days=14");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var dashboard = (await response.ReadAsync<DashboardDto>())!;
        Assert.Equal(14, dashboard.Days);
        Assert.Equal(14, dashboard.PageViews.Count);
        Assert.Equal(5, dashboard.RatingDistribution.Count);
        Assert.True(dashboard.Kpis.TotalUsers >= 2);
    }

    // ---- Users ---------------------------------------------------------------------------------------

    [Fact]
    public async Task User_lifecycle_create_search_update_and_reset_password()
    {
        var client = await AdminClientAsync();
        var email = $"{Unique("new")}@test.com";

        var username = "u" + Guid.NewGuid().ToString("N")[..12];

        var create = await client.PostAsJsonAsync($"{Api}/users",
            new { username, email, password = "Passw0rd!", displayName = "Created In Test", role = "User", preferredLanguage = "en" }, Json.Options);
        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        var created = (await create.ReadAsync<AdminUserDto>())!;

        var duplicate = await client.PostAsJsonAsync($"{Api}/users",
            new { username = username + "x", email, password = "Passw0rd!", displayName = "Dup", role = "User", preferredLanguage = "en" }, Json.Options);
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
        Assert.Equal("EMAIL_TAKEN", await ErrorCodeAsync(duplicate));

        var list = (await (await client.GetAsync($"{Api}/users?search={Uri.EscapeDataString(email)}&role=User&isActive=true")).ReadAsync<PagedResult<AdminUserDto>>())!;
        Assert.Single(list.Items);

        var update = await client.PutAsJsonAsync($"{Api}/users/{created.Id}",
            new { displayName = "Renamed", role = "Admin", rowVersion = created.RowVersion }, Json.Options);
        Assert.Equal(HttpStatusCode.OK, update.StatusCode);
        var updated = (await update.ReadAsync<AdminUserDto>())!;
        Assert.Equal("Renamed", updated.DisplayName);
        Assert.Equal("Admin", updated.Role);

        // A stale row version is a conflict.
        var stale = await client.PutAsJsonAsync($"{Api}/users/{created.Id}",
            new { isActive = false, rowVersion = created.RowVersion }, Json.Options);
        Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);

        var reset = await client.PostAsJsonAsync($"{Api}/users/{created.Id}/reset-password", new { newPassword = "Br4ndNewPass" }, Json.Options);
        Assert.Equal(HttpStatusCode.NoContent, reset.StatusCode);

        // The new credentials work (the user is an admin now) and the old ones do not.
        await LoginAsync(email, "Br4ndNewPass");
        var old = await _factory.CreateClient().PostAsJsonAsync($"{Api}/auth/login", new { email, password = "Passw0rd!" }, Json.Options);
        Assert.Equal(HttpStatusCode.Unauthorized, old.StatusCode);
    }

    [Fact]
    public async Task Weak_password_is_rejected_with_field_errors()
    {
        var client = await AdminClientAsync();
        var response = await client.PostAsJsonAsync($"{Api}/users",
            new { email = $"{Unique("weak")}@test.com", password = "short", displayName = "Weak", role = "User", preferredLanguage = "en" }, Json.Options);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("VALIDATION_FAILED", await ErrorCodeAsync(response));
    }

    [Fact]
    public async Task Admin_cannot_disable_their_own_account()
    {
        var auth = await LoginAsync();
        var client = _factory.CreateClient();
        client.Bearer(auth.AccessToken);

        var me = (await (await client.GetAsync($"{Api}/users/{auth.User.Id}")).ReadAsync<AdminUserDto>())!;
        var response = await client.PutAsJsonAsync($"{Api}/users/{auth.User.Id}", new { isActive = false, rowVersion = me.RowVersion }, Json.Options);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Equal("CANNOT_CHANGE_OWN_ACCESS", await ErrorCodeAsync(response));
    }

    // ---- Businesses ----------------------------------------------------------------------------------

    [Fact]
    public async Task Business_lifecycle_create_edit_moderate_and_delete()
    {
        var client = await AdminClientAsync();
        var name = Unique("Biz");

        var create = await client.PostAsJsonAsync($"{Api}/businesses",
            new { name, categoryId = _factory.CategoryId, countryCode = "mm", city = "Yangon", description = "From the admin portal" }, Json.Options);
        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        var created = (await create.ReadAsync<BusinessDetailDto>())!;
        Assert.Equal("Approved", created.Status); // admin-created listings are published immediately

        var list = (await (await client.GetAsync($"{Api}/businesses?search={name}&status=Approved")).ReadAsync<PagedResult<BusinessSummaryDto>>())!;
        Assert.Single(list.Items);

        var update = await client.PutAsJsonAsync($"{Api}/businesses/{created.Id}",
            new { name = name + " Edited", categoryId = _factory.CategoryId, countryCode = "MM", city = "Mandalay", rowVersion = created.RowVersion }, Json.Options);
        Assert.Equal(HttpStatusCode.OK, update.StatusCode);
        var updated = (await update.ReadAsync<BusinessDetailDto>())!;
        Assert.Equal("Mandalay", updated.City);

        var disable = await client.PutAsJsonAsync($"{Api}/businesses/{created.Id}/status", new { status = "Disabled", rowVersion = updated.RowVersion }, Json.Options);
        Assert.Equal(HttpStatusCode.OK, disable.StatusCode);
        Assert.Equal("Disabled", (await disable.ReadAsync<BusinessDetailDto>())!.Status);

        // Hidden from the public listing but still readable by the admin.
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync($"{Api}/businesses/{created.Id}")).StatusCode);

        var ratings = await client.GetAsync($"{Api}/businesses/{created.Id}/ratings");
        Assert.Equal(HttpStatusCode.OK, ratings.StatusCode);

        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync($"{Api}/businesses/{created.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"{Api}/businesses/{created.Id}")).StatusCode);
    }

    [Fact]
    public async Task Business_with_unknown_category_is_rejected()
    {
        var client = await AdminClientAsync();
        var response = await client.PostAsJsonAsync($"{Api}/businesses",
            new { name = "Nowhere", categoryId = "ffffffffffffffffffffffff", countryCode = "MM" }, Json.Options);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("CATEGORY_NOT_FOUND", await ErrorCodeAsync(response));
    }

    // ---- Catalog & activity --------------------------------------------------------------------------

    [Fact]
    public async Task Catalog_lists_categories_and_countries()
    {
        var client = await AdminClientAsync();
        var categories = (await (await client.GetAsync($"{Api}/catalog/categories")).ReadAsync<List<CategoryDto>>())!;
        var countries = (await (await client.GetAsync($"{Api}/catalog/countries")).ReadAsync<List<CountryDto>>())!;

        Assert.Contains(categories, c => c.Id == _factory.CategoryId);
        Assert.Contains(countries, c => c.Code == "MM");
    }

    [Fact]
    public async Task Activity_log_can_be_filtered_by_platform()
    {
        using (var scope = _factory.Services.CreateScope())
        {
            await scope.ServiceProvider.GetRequiredService<IPageActivityService>().RecordAsync(
                new PageActivityEntry(null, "Home", "GET", "/api/v1/businesses", null, "dev-x", "ios", "en", "10.1.1.1", "xunit"), default);
        }

        var client = await AdminClientAsync();
        var page = (await (await client.GetAsync($"{Api}/activity?platform=ios&search=dev-x")).ReadAsync<PagedResult<ActivityLogDto>>())!;

        Assert.Single(page.Items);
        Assert.Equal("Home", page.Items[0].PageName);
    }

    [Fact]
    public async Task Health_endpoint_is_public()
    {
        Assert.Equal(HttpStatusCode.OK, (await _factory.CreateClient().GetAsync("/health")).StatusCode);
    }
}
