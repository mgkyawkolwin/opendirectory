using System.Text.Json;
using Microsoft.JSInterop;

namespace OpenDirectory.Presentation.Admin.Client.Auth;

public sealed record StoredSession(string AccessToken, string RefreshToken, DateTime AccessTokenExpiresAt);

/// <summary>Persists the JWT pair in the browser so a page reload keeps the admin signed in.</summary>
public interface ITokenStore
{
    ValueTask<StoredSession?> LoadAsync();
    ValueTask SaveAsync(StoredSession session);
    ValueTask ClearAsync();
}

public sealed class LocalStorageTokenStore(IJSRuntime js) : ITokenStore
{
    private const string Key = "obd.admin.session";

    public async ValueTask<StoredSession?> LoadAsync()
    {
        var json = await js.InvokeAsync<string?>("localStorage.getItem", Key);
        if (string.IsNullOrWhiteSpace(json)) return null;

        try
        {
            return JsonSerializer.Deserialize<StoredSession>(json);
        }
        catch (JsonException)
        {
            await ClearAsync();
            return null;
        }
    }

    public ValueTask SaveAsync(StoredSession session) =>
        js.InvokeVoidAsync("localStorage.setItem", Key, JsonSerializer.Serialize(session));

    public ValueTask ClearAsync() => js.InvokeVoidAsync("localStorage.removeItem", Key);
}
