using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using OpenDirectory.Application.Contracts.Api;

namespace OpenDirectory.Api.IntegrationTests;

public class ApiIntegrationTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory;

    public ApiIntegrationTests(ApiFactory factory)
    {
        _factory = factory;
        lock (factory) // fixture is shared by the class; initialise the schema once
        {
            if (string.IsNullOrEmpty(factory.CategoryId)) factory.Initialize();
        }
    }

    private static string Unique(string prefix) => $"{prefix}-{Guid.NewGuid():N}";

    private async Task<(HttpClient Client, AuthResponse Auth)> RegisterAsync(string? email = null)
    {
        var client = _factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/v1/auth/register", new
        {
            username = "u" + Guid.NewGuid().ToString("N")[..12],
            email = email ?? $"{Unique("u")}@test.com",
            password = "Passw0rd!",
            displayName = "Tester"
        }, Json.Options);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var auth = (await response.ReadAsync<AuthResponse>())!;
        client.Bearer(auth.AccessToken);
        return (client, auth);
    }

    private async Task<HttpClient> AdminClientAsync()
    {
        var client = _factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/v1/auth/login",
            new { email = ApiFactory.AdminEmail, password = ApiFactory.AdminPassword }, Json.Options);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        client.Bearer((await response.ReadAsync<AuthResponse>())!.AccessToken);
        return client;
    }

    private async Task<BusinessDetailDto> CreateBusinessAsync(HttpClient client, string? name = null)
    {
        var response = await client.PostAsJsonAsync("/api/v1/businesses", new
        {
            name = name ?? Unique("Biz"),
            categoryId = _factory.CategoryId,
            countryCode = "MM",
            city = "Yangon",
            description = "Test business"
        }, Json.Options);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.ReadAsync<BusinessDetailDto>())!;
    }

    private async Task<BusinessDetailDto> ApprovedBusinessAsync()
    {
        var (owner, _) = await RegisterAsync();
        var created = await CreateBusinessAsync(owner);
        var admin = await AdminClientAsync();
        var response = await admin.PatchAsJsonAsync($"/api/v1/admin/businesses/{created.Id}/status",
            new { status = "Approved", rowVersion = created.RowVersion }, Json.Options);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.ReadAsync<BusinessDetailDto>())!;
    }

    [Fact]
    public async Task Health_endpoints_respond()
    {
        var client = _factory.CreateClient();
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/health")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/health/ready")).StatusCode);
    }

    [Fact]
    public async Task Responses_carry_correlation_id_and_security_headers()
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Correlation-Id", "abc123");
        var response = await client.GetAsync("/api/v1/categories");
        Assert.Equal("abc123", response.Headers.GetValues("X-Correlation-Id").Single());
        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
    }

    [Fact]
    public async Task Register_login_and_profile_flow()
    {
        var email = $"{Unique("flow")}@test.com";
        var (client, auth) = await RegisterAsync(email);

        var me = await client.GetFromJsonAsync<UserDto>("/api/v1/users/me", Json.Options);
        Assert.Equal(email, me!.Email);

        var login = await _factory.CreateClient().PostAsJsonAsync("/api/v1/auth/login", new { email, password = "Passw0rd!" }, Json.Options);
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        // Logging in touches the user row (last_login_at), so reload to get the current version.
        me = await client.GetFromJsonAsync<UserDto>("/api/v1/users/me", Json.Options);
        var update = await client.PutAsJsonAsync("/api/v1/users/me",
            new { displayName = "Renamed", preferredLanguage = "my", rowVersion = me.RowVersion }, Json.Options);
        Assert.Equal(HttpStatusCode.OK, update.StatusCode);

        var stale = await client.PutAsJsonAsync("/api/v1/users/me",
            new { displayName = "Again", preferredLanguage = "en", rowVersion = me.RowVersion }, Json.Options);
        Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);
        Assert.Equal("CONCURRENCY_CONFLICT", await ErrorCode(stale));

        var refreshed = await _factory.CreateClient().PostAsJsonAsync("/api/v1/auth/refresh", new { refreshToken = auth.RefreshToken }, Json.Options);
        Assert.Equal(HttpStatusCode.OK, refreshed.StatusCode);
    }

    [Fact]
    public async Task Invalid_requests_return_problem_details_with_codes()
    {
        var client = _factory.CreateClient();

        var bad = await client.PostAsJsonAsync("/api/v1/auth/register", new { email = "nope", password = "1" }, Json.Options);
        Assert.Equal(HttpStatusCode.BadRequest, bad.StatusCode);
        Assert.Equal("VALIDATION_FAILED", await ErrorCode(bad));

        var wrong = await client.PostAsJsonAsync("/api/v1/auth/login", new { email = "x@y.com", password = "whatever1" }, Json.Options);
        Assert.Equal(HttpStatusCode.Unauthorized, wrong.StatusCode);
        Assert.Equal("INVALID_CREDENTIALS", await ErrorCode(wrong));
    }

    [Fact]
    public async Task Protected_endpoints_require_authentication_and_roles()
    {
        var anon = _factory.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await anon.GetAsync("/api/v1/users/me")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anon.GetAsync("/api/v1/businesses/favorites")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await anon.PostAsJsonAsync("/api/v1/businesses", new { name = "x" }, Json.Options)).StatusCode);

        var (user, _) = await RegisterAsync();
        Assert.Equal(HttpStatusCode.Forbidden, (await user.GetAsync("/api/v1/admin/users")).StatusCode);
    }

    [Fact]
    public async Task Business_lifecycle_with_approval_and_engagement()
    {
        var (owner, _) = await RegisterAsync();
        var created = await CreateBusinessAsync(owner);
        Assert.Equal("Pending", created.Status);

        var anon = _factory.CreateClient();
        Assert.Equal(HttpStatusCode.NotFound, (await anon.GetAsync($"/api/v1/businesses/{created.Id}")).StatusCode);

        var admin = await AdminClientAsync();
        var approve = await admin.PatchAsJsonAsync($"/api/v1/admin/businesses/{created.Id}/status",
            new { status = "Approved", rowVersion = created.RowVersion }, Json.Options);
        Assert.Equal(HttpStatusCode.OK, approve.StatusCode);

        var visible = await anon.GetFromJsonAsync<BusinessDetailDto>($"/api/v1/businesses/{created.Id}", Json.Options);
        Assert.Equal(created.Name, visible!.Name);

        var (fan, _) = await RegisterAsync();
        var like = await fan.PutAsync($"/api/v1/businesses/{created.Id}/like", null);
        Assert.Equal(1, (await like.ReadAsync<BusinessEngagementDto>())!.LikeCount);

        var fav = await fan.PutAsync($"/api/v1/businesses/{created.Id}/favorite", null);
        Assert.True((await fav.ReadAsync<BusinessEngagementDto>())!.IsFavorite);

        var rate = await fan.PutAsJsonAsync($"/api/v1/businesses/{created.Id}/rating", new { rating = 5, comment = "Excellent" }, Json.Options);
        var engagement = (await rate.ReadAsync<BusinessEngagementDto>())!;
        Assert.Equal(5, engagement.RatingAvg);
        Assert.Equal("Excellent", engagement.MyComment);

        var favorites = await fan.GetFromJsonAsync<PagedResult<BusinessSummaryDto>>("/api/v1/businesses/favorites", Json.Options);
        Assert.Contains(favorites!.Items, b => b.Id == created.Id && b.IsFavorite && b.IsLiked);

        var ratings = await anon.GetFromJsonAsync<PagedResult<RatingDto>>($"/api/v1/businesses/{created.Id}/ratings", Json.Options);
        Assert.Single(ratings!.Items);

        var search = await anon.GetFromJsonAsync<PagedResult<BusinessSummaryDto>>(
            $"/api/v1/businesses?search={Uri.EscapeDataString(created.Name)}&sort=TopRated&pageSize=5", Json.Options);
        Assert.Single(search!.Items);
        Assert.False(search.Items[0].IsLiked); // anonymous viewer

        // Owner edit with stale version after approval bumped it -> 409; with fresh version -> 200.
        var edit = new { name = "Renamed", categoryId = _factory.CategoryId, countryCode = "MM", rowVersion = created.RowVersion };
        var stale = await owner.PutAsJsonAsync($"/api/v1/businesses/{created.Id}", edit, Json.Options);
        Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);

        var fresh = await owner.PutAsJsonAsync($"/api/v1/businesses/{created.Id}", edit with { rowVersion = visible.RowVersion }, Json.Options);
        Assert.Equal(HttpStatusCode.OK, fresh.StatusCode);

        // Another user cannot delete; owner can.
        Assert.Equal(HttpStatusCode.Forbidden, (await fan.DeleteAsync($"/api/v1/businesses/{created.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await owner.DeleteAsync($"/api/v1/businesses/{created.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await anon.GetAsync($"/api/v1/businesses/{created.Id}")).StatusCode);
    }

    [Fact]
    public async Task Listings_page_with_has_more_flag()
    {
        for (var i = 0; i < 3; i++) await ApprovedBusinessAsync();
        var client = _factory.CreateClient();

        var first = await client.GetFromJsonAsync<PagedResult<BusinessSummaryDto>>("/api/v1/businesses?page=1&pageSize=2", Json.Options);
        Assert.Equal(2, first!.Items.Count);
        Assert.True(first.HasMore);

        var beyond = await client.GetFromJsonAsync<PagedResult<BusinessSummaryDto>>("/api/v1/businesses?page=999&pageSize=2", Json.Options);
        Assert.Empty(beyond!.Items);
        Assert.False(beyond.HasMore);
    }

    [Fact]
    public async Task Page_loads_are_recorded_in_page_activity_log()
    {
        var client = _factory.CreateClient();
        var screen = Unique("Screen");
        client.DefaultRequestHeaders.Add("X-Screen-Name", screen);
        client.DefaultRequestHeaders.Add("X-Device-Id", "device-42");
        client.DefaultRequestHeaders.Add("X-Platform", "ios");
        client.DefaultRequestHeaders.Add("Accept-Language", "my");

        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/v1/businesses?pageSize=1")).StatusCode);

        var log = _factory.WithDb(db => db.PageActivityLogs.Single(l => l.PageName == screen));
        Assert.Equal("device-42", log.DeviceId);
        Assert.Equal("ios", log.Platform);
        Assert.Equal("my", log.AppLanguage);
        Assert.Equal("GET", log.HttpMethod);
        Assert.Null(log.UserId);

        // Without the header the attribute's default name is used, and the user is captured when signed in.
        var (user, auth) = await RegisterAsync();
        await user.GetAsync("/api/v1/categories");
        var categories = _factory.WithDb(db => db.PageActivityLogs.Where(l => l.PageName == "Categories" && l.UserId == auth.User.Id).Count());
        Assert.Equal(1, categories);
    }

    [Fact]
    public async Task Catalog_lookups_return_data()
    {
        var client = _factory.CreateClient();
        var categories = await client.GetFromJsonAsync<List<CategoryDto>>("/api/v1/categories", Json.Options);
        var countries = await client.GetFromJsonAsync<List<CountryDto>>("/api/v1/countries", Json.Options);
        Assert.NotEmpty(categories!);
        Assert.Contains(countries!, c => c.Code == "MM");
    }

    private static async Task<string?> ErrorCode(HttpResponseMessage response)
    {
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return doc.RootElement.GetProperty("code").GetString();
    }
}
