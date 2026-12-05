using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;
using OpenDirectory.Presentation.Admin.Client.Api;
using OpenDirectory.Presentation.Admin.Client.Auth;
using OpenDirectory.Application.Contracts.Api;
using OpenDirectory.Application.Contracts.Admin;

namespace OpenDirectory.Admin.Tests;

internal sealed class InMemoryTokenStore : ITokenStore
{
    public StoredSession? Session { get; set; }

    public ValueTask<StoredSession?> LoadAsync() => ValueTask.FromResult(Session);

    public ValueTask SaveAsync(StoredSession session)
    {
        Session = session;
        return ValueTask.CompletedTask;
    }

    public ValueTask ClearAsync()
    {
        Session = null;
        return ValueTask.CompletedTask;
    }
}

internal sealed class StubHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
{
    public List<(HttpMethod Method, string Path, string? Auth, string? Body)> Calls { get; } = [];

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        var body = request.Content is null ? null : await request.Content.ReadAsStringAsync(ct);
        Calls.Add((request.Method, request.RequestUri!.AbsolutePath, request.Headers.Authorization?.ToString(), body));
        return respond(request);
    }
}

internal sealed class StubFactory(Func<string, HttpClient> create) : IHttpClientFactory
{
    public HttpClient CreateClient(string name) => create(name);
}

internal sealed class FakeTime(DateTimeOffset now) : TimeProvider
{
    public DateTimeOffset Now { get; set; } = now;

    public override DateTimeOffset GetUtcNow() => Now;
}

internal static class Helpers
{
    public static readonly Uri BaseAddress = new("http://localhost/");

    public static string Token(string role = "Admin", string name = "Ada Admin")
    {
        var header = JwtParser.Encode("""{"alg":"HS256","typ":"JWT"}""");
        var payload = JwtParser.Encode(JsonSerializer.Serialize(new Dictionary<string, object>
        {
            ["sub"] = "11111111-1111-1111-1111-111111111111",
            ["email"] = "ada@example.com",
            ["name"] = name,
            ["role"] = role
        }));
        return $"{header}.{payload}.signature";
    }

    public static AuthResponse Auth(string access, string refresh, DateTime expires) =>
        new(access, refresh, expires, new UserDto("507f1f77bcf86cd799439011", "ada@example.com", "Ada Admin", null, "Admin", "en", true, 1));

    public static HttpResponseMessage Json(object payload, HttpStatusCode status = HttpStatusCode.OK) =>
        new(status) { Content = JsonContent.Create(payload, options: ApiJson.Options) };

    public static HttpClient Client(HttpMessageHandler handler, DelegatingHandler? outer = null)
    {
        if (outer is not null) outer.InnerHandler = handler;
        return new HttpClient(outer ?? handler) { BaseAddress = BaseAddress };
    }
}

public class JwtParserTests
{
    [Fact]
    public void Builds_a_principal_with_name_email_and_role()
    {
        var principal = JwtParser.ToPrincipal(Helpers.Token());

        Assert.True(principal.Identity!.IsAuthenticated);
        Assert.Equal("Ada Admin", principal.Identity.Name);
        Assert.True(principal.IsInRole("Admin"));
        Assert.False(principal.IsInRole("User"));
        Assert.Equal("ada@example.com", principal.FindFirst("email")?.Value);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-a-jwt")]
    [InlineData("a.b")]
    [InlineData("a.%%%.c")]
    public void Malformed_tokens_yield_no_claims(string token)
    {
        Assert.Empty(JwtParser.ParseClaims(token));
    }

    [Theory]
    [InlineData("Ada Admin", "AA")]
    [InlineData("Administrator", "AD")]
    [InlineData("kyaw", "KY")]
    [InlineData("  ", "?")]
    [InlineData(null, "?")]
    public void Initials_are_derived_from_the_display_name(string? name, string expected)
    {
        Assert.Equal(expected, JwtParser.Initials(name));
    }
}

public class AuthSessionTests
{
    private static readonly DateTimeOffset Now = new(2030, 1, 1, 12, 0, 0, TimeSpan.Zero);

    private static (AuthSession Session, InMemoryTokenStore Store, StubHandler Handler, FakeTime Time) Create(
        Func<HttpRequestMessage, HttpResponseMessage> respond)
    {
        var handler = new StubHandler(respond);
        var store = new InMemoryTokenStore();
        var time = new FakeTime(Now);
        var session = new AuthSession(new StubFactory(_ => Helpers.Client(handler)), store, time);
        return (session, store, handler, time);
    }

    [Fact]
    public async Task Sign_in_stores_the_token_pair_and_raises_changed()
    {
        var access = Helpers.Token();
        var (session, store, handler, _) = Create(_ => Helpers.Json(Helpers.Auth(access, "refresh-1", Now.UtcDateTime.AddMinutes(15))));
        var raised = 0;
        session.Changed += () => raised++;

        await session.SignInAsync("ada@example.com", "Passw0rd!");

        Assert.Equal(access, store.Session!.AccessToken);
        Assert.Equal("refresh-1", store.Session.RefreshToken);
        Assert.Equal(1, raised);
        Assert.Equal("/bff/v1/auth/login", handler.Calls.Single().Path);
        Assert.Equal(access, await session.GetAccessTokenAsync());
    }

    [Fact]
    public async Task Sign_in_failure_surfaces_the_server_error_code()
    {
        var (session, store, _, _) = Create(_ => Helpers.Json(
            new { title = "Administrator access is required.", status = 403, code = "ADMIN_REQUIRED" }, HttpStatusCode.Forbidden));

        var error = await Assert.ThrowsAsync<ApiException>(() => session.SignInAsync("member@example.com", "Passw0rd!"));

        Assert.Equal("ADMIN_REQUIRED", error.Code);
        Assert.Equal(HttpStatusCode.Forbidden, error.Status);
        Assert.Null(store.Session);
    }

    [Fact]
    public async Task Expiring_access_token_is_refreshed_once_even_for_concurrent_callers()
    {
        var fresh = Helpers.Token(name: "Fresh");
        var refreshCalls = 0;
        var (session, store, handler, _) = Create(_ =>
        {
            Interlocked.Increment(ref refreshCalls);
            return Helpers.Json(Helpers.Auth(fresh, "refresh-2", Now.UtcDateTime.AddMinutes(15)));
        });
        store.Session = new StoredSession("stale", "refresh-1", Now.UtcDateTime.AddSeconds(10)); // inside the refresh window

        var tokens = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => session.GetAccessTokenAsync()));

        Assert.All(tokens, t => Assert.Equal(fresh, t));
        Assert.Equal(1, refreshCalls);
        Assert.Contains("refresh-1", handler.Calls.Single().Body);
        Assert.Equal("refresh-2", store.Session!.RefreshToken);
    }

    [Fact]
    public async Task Valid_access_token_is_returned_without_calling_the_server()
    {
        var (session, store, handler, _) = Create(_ => throw new InvalidOperationException("no call expected"));
        store.Session = new StoredSession("still-good", "refresh-1", Now.UtcDateTime.AddMinutes(10));

        Assert.Equal("still-good", await session.GetAccessTokenAsync());
        Assert.Empty(handler.Calls);
    }

    [Fact]
    public async Task Rejected_refresh_token_ends_the_session()
    {
        var (session, store, _, _) = Create(_ => Helpers.Json(
            new { title = "Invalid refresh token.", status = 401, code = "INVALID_REFRESH_TOKEN" }, HttpStatusCode.Unauthorized));
        store.Session = new StoredSession("stale", "revoked", Now.UtcDateTime.AddSeconds(-5));
        var raised = 0;
        session.Changed += () => raised++;

        Assert.Null(await session.GetAccessTokenAsync());
        Assert.Null(store.Session);
        Assert.Equal(1, raised);
    }

    [Fact]
    public async Task Offline_refresh_keeps_the_session_for_a_later_retry()
    {
        var (session, store, _, _) = Create(_ => throw new HttpRequestException("offline"));
        store.Session = new StoredSession("stale", "refresh-1", Now.UtcDateTime.AddSeconds(10));

        // Still valid for a few seconds, so it can be used while the refresh is retried later.
        Assert.Equal("stale", await session.GetAccessTokenAsync());
        Assert.NotNull(store.Session);
    }

    [Fact]
    public async Task Sign_out_clears_the_session_and_revokes_the_refresh_token()
    {
        var (session, store, handler, _) = Create(_ => new HttpResponseMessage(HttpStatusCode.NoContent));
        store.Session = new StoredSession("a", "refresh-1", Now.UtcDateTime.AddMinutes(10));
        var raised = 0;
        session.Changed += () => raised++;

        await session.SignOutAsync();

        Assert.Null(store.Session);
        Assert.Equal(1, raised);
        var call = handler.Calls.Single();
        Assert.Equal("/bff/v1/auth/logout", call.Path);
        Assert.Contains("refresh-1", call.Body);
        Assert.Null(await session.GetAccessTokenAsync());
    }
}

public class AuthorizedHandlerTests
{
    private static readonly DateTimeOffset Now = new(2030, 1, 1, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task Attaches_the_bearer_token()
    {
        var store = new InMemoryTokenStore { Session = new StoredSession("tok-1", "r1", Now.UtcDateTime.AddMinutes(10)) };
        var authHandler = new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.OK));
        var session = new AuthSession(new StubFactory(_ => Helpers.Client(authHandler)), store, new FakeTime(Now));
        var inner = new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.OK));
        var client = Helpers.Client(inner, new AuthorizedHandler(session));

        await client.GetAsync("bff/v1/users");

        Assert.Equal("Bearer tok-1", inner.Calls.Single().Auth);
    }

    [Fact]
    public async Task Retries_once_with_a_fresh_token_after_a_401_and_resends_the_body()
    {
        var store = new InMemoryTokenStore { Session = new StoredSession("tok-old", "r1", Now.UtcDateTime.AddMinutes(10)) };
        var authHandler = new StubHandler(_ => Helpers.Json(Helpers.Auth("tok-new", "r2", Now.UtcDateTime.AddMinutes(15))));
        var session = new AuthSession(new StubFactory(_ => Helpers.Client(authHandler)), store, new FakeTime(Now));
        var inner = new StubHandler(request =>
            request.Headers.Authorization?.Parameter == "tok-new"
                ? new HttpResponseMessage(HttpStatusCode.OK)
                : new HttpResponseMessage(HttpStatusCode.Unauthorized));
        var client = Helpers.Client(inner, new AuthorizedHandler(session));

        var response = await client.PutAsJsonAsync("bff/v1/users/1", new { displayName = "x" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(2, inner.Calls.Count);
        Assert.Equal("Bearer tok-old", inner.Calls[0].Auth);
        Assert.Equal("Bearer tok-new", inner.Calls[1].Auth);
        Assert.Equal(inner.Calls[0].Body, inner.Calls[1].Body);
        Assert.Contains("displayName", inner.Calls[1].Body);
    }

    [Fact]
    public async Task Returns_the_401_when_the_refresh_does_not_help()
    {
        var store = new InMemoryTokenStore { Session = new StoredSession("tok-old", "r1", Now.UtcDateTime.AddMinutes(10)) };
        var authHandler = new StubHandler(_ => Helpers.Json(new { title = "no", status = 401 }, HttpStatusCode.Unauthorized));
        var session = new AuthSession(new StubFactory(_ => Helpers.Client(authHandler)), store, new FakeTime(Now));
        var inner = new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.Unauthorized));
        var client = Helpers.Client(inner, new AuthorizedHandler(session));

        var response = await client.GetAsync("bff/v1/users");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Single(inner.Calls);
        Assert.Null(store.Session);
    }
}

public class GatewayClientTests
{
    private static GatewayClient Create(Func<HttpRequestMessage, HttpResponseMessage> respond, out StubHandler handler)
    {
        handler = new StubHandler(respond);
        var local = handler;
        return new GatewayClient(new StubFactory(_ => Helpers.Client(local)));
    }

    [Fact]
    public void Query_skips_empty_values_and_escapes_the_rest()
    {
        var query = GatewayClient.Query(("search", "a b&c"), ("empty", ""), ("none", null), ("page", 2), ("active", true));

        Assert.Equal("?search=a%20b%26c&page=2&active=true", query);
        Assert.Equal(string.Empty, GatewayClient.Query(("x", null)));
    }

    [Fact]
    public async Task Maps_problem_json_to_an_api_exception_with_field_errors()
    {
        var client = Create(_ => Helpers.Json(new
        {
            title = "Validation failed",
            status = 400,
            code = "VALIDATION_FAILED",
            errors = new Dictionary<string, string[]> { ["email"] = ["Email is not valid."], ["password"] = ["Password is too short."] }
        }, HttpStatusCode.BadRequest), out _);

        var error = await Assert.ThrowsAsync<ApiException>(() => client.GetAsync<UserDto>("users"));

        Assert.Equal("VALIDATION_FAILED", error.Code);
        Assert.Equal(2, error.Errors.Count);
        Assert.Equal("Email is not valid. Password is too short.", error.Display);
    }

    [Fact]
    public async Task Non_json_errors_fall_back_to_friendly_status_text()
    {
        var client = Create(_ => new HttpResponseMessage(HttpStatusCode.TooManyRequests) { Content = new StringContent("slow down") }, out _);

        var error = await Assert.ThrowsAsync<ApiException>(() => client.GetAsync<UserDto>("users"));

        Assert.Equal(HttpStatusCode.TooManyRequests, error.Status);
        Assert.Contains("Too many attempts", error.Message);
    }

    [Fact]
    public async Task Network_failures_become_a_network_error()
    {
        var client = Create(_ => throw new HttpRequestException("boom"), out _);

        var error = await Assert.ThrowsAsync<ApiException>(() => client.GetAsync<UserDto>("users"));

        Assert.Equal(ApiException.NetworkErrorCode, error.Code);
    }

    [Fact]
    public async Task Sends_json_bodies_with_string_enums_to_the_gateway_prefix()
    {
        var created = new AdminUserDto("507f1f77bcf86cd799439012", "a@b.com", "A", null, "Admin", "en", true, DateTime.UtcNow, null, 1);
        var client = Create(_ => Helpers.Json(created, HttpStatusCode.Created), out var handler);

        var result = await new UsersApi(client).CreateAsync(new AdminCreateUserRequest
        {
            Username = "ab_user",
            Email = "a@b.com",
            Password = "Passw0rd!",
            DisplayName = "A",
            Role = OpenDirectory.Domain.Enums.UserRole.Admin
        });

        Assert.Equal(created.Id, result.Id);
        var call = handler.Calls.Single();
        Assert.Equal("/bff/v1/users", call.Path);
        Assert.Contains("\"role\":\"Admin\"", call.Body);
    }
}
