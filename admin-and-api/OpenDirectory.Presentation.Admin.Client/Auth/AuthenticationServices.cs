using System.Net;
using System.Net.Http.Headers;
using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;

namespace OpenDirectory.Presentation.Admin.Client.Auth;

public sealed class AdminAuthenticationStateProvider : AuthenticationStateProvider, IDisposable
{
    private static readonly AuthenticationState Anonymous = new(new ClaimsPrincipal(new ClaimsIdentity()));

    private readonly AuthSession _session;

    public AdminAuthenticationStateProvider(AuthSession session)
    {
        _session = session;
        _session.Changed += OnSessionChanged;
    }

    public override async Task<AuthenticationState> GetAuthenticationStateAsync()
    {
        var token = await _session.GetAccessTokenAsync();
        if (token is null) return Anonymous;

        var principal = JwtParser.ToPrincipal(token);
        return principal.IsInRole("Admin") ? new AuthenticationState(principal) : Anonymous;
    }

    private void OnSessionChanged() => NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());

    public void Dispose() => _session.Changed -= OnSessionChanged;
}

/// <summary>Adds the bearer token to gateway calls and transparently retries once after a 401 with a fresh token.</summary>
public sealed class AuthorizedHandler(AuthSession session) : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        var token = await session.GetAccessTokenAsync(ct: ct);

        // The request body has to be re-sendable for the retry.
        byte[]? body = null;
        if (request.Content is not null) body = await request.Content.ReadAsByteArrayAsync(ct);

        if (token is not null) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var response = await base.SendAsync(request, ct);

        if (response.StatusCode != HttpStatusCode.Unauthorized || token is null) return response;

        var fresh = await session.GetAccessTokenAsync(rejectedToken: token, ct: ct);
        if (fresh is null || fresh == token) return response;

        response.Dispose();
        using var retry = Clone(request, body, fresh);
        return await base.SendAsync(retry, ct);
    }

    private static HttpRequestMessage Clone(HttpRequestMessage original, byte[]? body, string token)
    {
        var clone = new HttpRequestMessage(original.Method, original.RequestUri) { Version = original.Version };
        foreach (var header in original.Headers.Where(h => !h.Key.Equals("Authorization", StringComparison.OrdinalIgnoreCase)))
            clone.Headers.TryAddWithoutValidation(header.Key, header.Value);
        clone.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        if (body is not null && original.Content is not null)
        {
            clone.Content = new ByteArrayContent(body);
            foreach (var header in original.Content.Headers)
                clone.Content.Headers.TryAddWithoutValidation(header.Key, header.Value);
        }
        return clone;
    }
}
