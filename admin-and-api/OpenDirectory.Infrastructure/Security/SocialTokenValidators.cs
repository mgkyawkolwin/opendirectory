using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OpenDirectory.Application.Abstractions;
using OpenDirectory.Domain.Enums;

namespace OpenDirectory.Infrastructure.Security;

public sealed class SocialAuthOptions
{
    public const string SectionName = "SocialAuth";

    /// <summary>Accepted OAuth client ids (web/iOS/Android) for Google id tokens.</summary>
    public string[] GoogleClientIds { get; set; } = [];

    public string? FacebookAppId { get; set; }
    public string? FacebookAppSecret { get; set; }
}

/// <summary>Validates Google id tokens through Google's tokeninfo endpoint.</summary>
internal sealed class GoogleTokenValidator(
    HttpClient http,
    IOptions<SocialAuthOptions> options,
    ILogger<GoogleTokenValidator> logger) : ISocialTokenValidator
{
    public ExternalProvider Provider => ExternalProvider.Google;

    public async Task<SocialProfile?> ValidateAsync(string token, CancellationToken ct)
    {
        var clientIds = options.Value.GoogleClientIds;
        if (clientIds.Length == 0)
        {
            logger.LogWarning("Google sign-in attempted but no client ids are configured");
            return null;
        }

        try
        {
            using var response = await http.GetAsync($"https://oauth2.googleapis.com/tokeninfo?id_token={Uri.EscapeDataString(token)}", ct);
            if (!response.IsSuccessStatusCode) return null;

            var info = await response.Content.ReadFromJsonAsync<GoogleTokenInfo>(ct);
            if (info is null || string.IsNullOrEmpty(info.Sub) || !clientIds.Contains(info.Aud)) return null;

            var email = string.Equals(info.EmailVerified, "true", StringComparison.OrdinalIgnoreCase) ? info.Email : null;
            return new SocialProfile(info.Sub, email, info.Name, info.Picture);
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException or TaskCanceledException)
        {
            logger.LogError(ex, "Google token validation failed");
            return null;
        }
    }

    private sealed record GoogleTokenInfo(
        [property: JsonPropertyName("sub")] string? Sub,
        [property: JsonPropertyName("aud")] string? Aud,
        [property: JsonPropertyName("email")] string? Email,
        [property: JsonPropertyName("email_verified")] string? EmailVerified,
        [property: JsonPropertyName("name")] string? Name,
        [property: JsonPropertyName("picture")] string? Picture);
}

/// <summary>Validates Facebook user access tokens via the Graph API (debug_token + me).</summary>
internal sealed class FacebookTokenValidator(
    HttpClient http,
    IOptions<SocialAuthOptions> options,
    ILogger<FacebookTokenValidator> logger) : ISocialTokenValidator
{
    private const string Graph = "https://graph.facebook.com/v19.0";

    public ExternalProvider Provider => ExternalProvider.Facebook;

    public async Task<SocialProfile?> ValidateAsync(string token, CancellationToken ct)
    {
        var o = options.Value;
        if (string.IsNullOrEmpty(o.FacebookAppId) || string.IsNullOrEmpty(o.FacebookAppSecret))
        {
            logger.LogWarning("Facebook sign-in attempted but the app is not configured");
            return null;
        }

        try
        {
            var appToken = $"{o.FacebookAppId}|{o.FacebookAppSecret}";
            var debug = await http.GetFromJsonAsync<DebugResponse>(
                $"{Graph}/debug_token?input_token={Uri.EscapeDataString(token)}&access_token={Uri.EscapeDataString(appToken)}", ct);
            if (debug?.Data is not { IsValid: true } data || data.AppId != o.FacebookAppId) return null;

            var me = await http.GetFromJsonAsync<MeResponse>(
                $"{Graph}/me?fields=id,name,email,picture.type(large)&access_token={Uri.EscapeDataString(token)}", ct);
            if (me is null || string.IsNullOrEmpty(me.Id)) return null;

            return new SocialProfile(me.Id, me.Email, me.Name, me.Picture?.Data?.Url);
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException or TaskCanceledException)
        {
            logger.LogError(ex, "Facebook token validation failed");
            return null;
        }
    }

    private sealed record DebugResponse([property: JsonPropertyName("data")] DebugData? Data);

    private sealed record DebugData(
        [property: JsonPropertyName("is_valid")] bool IsValid,
        [property: JsonPropertyName("app_id")] string? AppId);

    private sealed record MeResponse(
        [property: JsonPropertyName("id")] string? Id,
        [property: JsonPropertyName("name")] string? Name,
        [property: JsonPropertyName("email")] string? Email,
        [property: JsonPropertyName("picture")] PictureWrapper? Picture);

    private sealed record PictureWrapper([property: JsonPropertyName("data")] PictureData? Data);

    private sealed record PictureData([property: JsonPropertyName("url")] string? Url);
}
