using System.Security.Claims;
using System.Text;
using System.Text.Json;

namespace OpenDirectory.Presentation.Admin.Client.Auth;

/// <summary>Reads claims out of the (already server-validated) access token to build the UI identity.</summary>
public static class JwtParser
{
    public const string AuthenticationType = "jwt";

    public static ClaimsPrincipal ToPrincipal(string accessToken)
    {
        var claims = ParseClaims(accessToken);
        var identity = new ClaimsIdentity(claims, AuthenticationType, nameType: "name", roleType: "role");
        return new ClaimsPrincipal(identity);
    }

    public static IReadOnlyList<Claim> ParseClaims(string accessToken)
    {
        var parts = accessToken.Split('.');
        if (parts.Length != 3) return [];

        try
        {
            using var document = JsonDocument.Parse(Decode(parts[1]));
            var claims = new List<Claim>();
            foreach (var property in document.RootElement.EnumerateObject())
            {
                if (property.Value.ValueKind == JsonValueKind.Array)
                    claims.AddRange(property.Value.EnumerateArray().Select(v => new Claim(property.Name, v.ToString())));
                else
                    claims.Add(new Claim(property.Name, property.Value.ToString()));
            }
            return claims;
        }
        catch (Exception ex) when (ex is JsonException or FormatException)
        {
            return [];
        }
    }

    private static byte[] Decode(string base64Url)
    {
        var padded = base64Url.Replace('-', '+').Replace('_', '/');
        padded = padded.PadRight(padded.Length + (4 - padded.Length % 4) % 4, '=');
        return Convert.FromBase64String(padded);
    }

    public static string Initials(string? name)
    {
        if (string.IsNullOrWhiteSpace(name)) return "?";
        var parts = name.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var text = parts.Length == 1 ? parts[0][..Math.Min(2, parts[0].Length)] : $"{parts[0][0]}{parts[^1][0]}";
        return text.ToUpperInvariant();
    }

    internal static string Encode(string json) =>
        Convert.ToBase64String(Encoding.UTF8.GetBytes(json)).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}
