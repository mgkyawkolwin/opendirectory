using System.Net.Http.Json;
using OpenDirectory.Presentation.Admin.Client.Api;
using OpenDirectory.Application.Contracts.Api;

namespace OpenDirectory.Presentation.Admin.Client.Auth;

/// <summary>
/// Owns the JWT access/refresh token pair: sign-in, silent refresh (single flight, refresh tokens rotate so
/// concurrent refreshes would be treated as token reuse), and sign-out.
/// </summary>
public sealed class AuthSession(IHttpClientFactory factory, ITokenStore store, TimeProvider time)
{
    private static readonly TimeSpan RefreshWindow = TimeSpan.FromSeconds(45);

    private readonly SemaphoreSlim _gate = new(1, 1);
    private StoredSession? _session;
    private bool _loaded;

    /// <summary>Raised whenever the signed-in state changes (sign-in, sign-out, session expiry).</summary>
    public event Action? Changed;

    /// <summary>Returns a valid access token, refreshing first when it is (about to be) expired.</summary>
    /// <param name="rejectedToken">A token the server just rejected; if it is still current it is refreshed.</param>
    public async Task<string?> GetAccessTokenAsync(string? rejectedToken = null, CancellationToken ct = default)
    {
        await _gate.WaitAsync(ct);
        try
        {
            await EnsureLoadedAsync();
            if (_session is null) return null;

            var expiring = _session.AccessTokenExpiresAt <= time.GetUtcNow().UtcDateTime + RefreshWindow;
            var rejected = rejectedToken is not null && rejectedToken == _session.AccessToken;
            if ((expiring || rejected) && !await RefreshAsync(ct))
                return _session is null || _session.AccessTokenExpiresAt <= time.GetUtcNow().UtcDateTime ? null : _session.AccessToken;

            return _session?.AccessToken;
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task SignInAsync(string email, string password, CancellationToken ct = default)
    {
        var client = factory.CreateClient(HttpClientNames.Anonymous);
        HttpResponseMessage response;
        try
        {
            response = await client.PostAsJsonAsync("bff/v1/auth/login",
                new LoginRequest { Email = email, Password = password }, ApiJson.Options, ct);
        }
        catch (HttpRequestException)
        {
            throw new ApiException(0, ApiException.NetworkErrorCode, "The server cannot be reached. Check your connection and try again.");
        }

        using (response)
        {
            await ApiException.EnsureSuccessAsync(response);
            var auth = await response.Content.ReadFromJsonAsync<AuthResponse>(ApiJson.Options, ct)
                ?? throw new ApiException(response.StatusCode, "EMPTY_RESPONSE", "The server returned an empty response.");
            await SetAsync(auth);
        }
    }

    public async Task SignOutAsync()
    {
        await _gate.WaitAsync();
        StoredSession? previous;
        try
        {
            await EnsureLoadedAsync();
            previous = _session;
            _session = null;
            await store.ClearAsync();
        }
        finally
        {
            _gate.Release();
        }

        Changed?.Invoke();

        // Best effort: revoke the refresh token server-side so a copied token is useless.
        if (previous is not null)
        {
            try
            {
                using var response = await factory.CreateClient(HttpClientNames.Anonymous)
                    .PostAsJsonAsync("bff/v1/auth/logout", new LogoutRequest { RefreshToken = previous.RefreshToken }, ApiJson.Options);
            }
            catch (HttpRequestException)
            {
                // The token also expires on its own.
            }
        }
    }

    // Must be called while holding the gate.
    private async Task<bool> RefreshAsync(CancellationToken ct)
    {
        if (_session is null) return false;

        try
        {
            using var response = await factory.CreateClient(HttpClientNames.Anonymous)
                .PostAsJsonAsync("bff/v1/auth/refresh", new RefreshRequest { RefreshToken = _session.RefreshToken }, ApiJson.Options, ct);

            if (response.IsSuccessStatusCode)
            {
                var auth = await response.Content.ReadFromJsonAsync<AuthResponse>(ApiJson.Options, ct);
                if (auth is not null)
                {
                    await SetAsync(auth, notify: true);
                    return true;
                }
            }
            else if ((int)response.StatusCode is 401 or 403)
            {
                // Refresh token expired, revoked or the account lost admin access: the session is over.
                _session = null;
                await store.ClearAsync();
                Changed?.Invoke();
            }
        }
        catch (HttpRequestException)
        {
            // Offline: keep the session, the next request will try again.
        }
        return false;
    }

    private async Task SetAsync(AuthResponse auth, bool notify = true)
    {
        _session = new StoredSession(auth.AccessToken, auth.RefreshToken, DateTime.SpecifyKind(auth.AccessTokenExpiresAt, DateTimeKind.Utc));
        _loaded = true;
        await store.SaveAsync(_session);
        if (notify) Changed?.Invoke();
    }

    private async Task EnsureLoadedAsync()
    {
        if (_loaded) return;
        _session = await store.LoadAsync();
        _loaded = true;
    }
}
