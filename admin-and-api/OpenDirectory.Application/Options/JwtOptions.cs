namespace OpenDirectory.Application.Options;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Issuer { get; set; } = "OpenBusinessDirectory";
    public string Audience { get; set; } = "OpenBusinessDirectory.Clients";

    /// <summary>HMAC signing key. Must be at least 32 characters; supply via configuration/environment, never source control.</summary>
    public string Secret { get; set; } = string.Empty;

    public int AccessTokenMinutes { get; set; } = 15;
    public int RefreshTokenDays { get; set; } = 30;
}
