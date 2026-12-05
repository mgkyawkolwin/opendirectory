using FluentValidation;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OpenDirectory.Application.Abstractions;
using OpenDirectory.Application.Common;
using OpenDirectory.Application.Options;
using OpenDirectory.Domain.Entities;
using OpenDirectory.Domain.Enums;
using OpenDirectory.Domain.Exceptions;
using OpenDirectory.Application.Contracts.Api;

namespace OpenDirectory.Application.Services;

public sealed class AuthService(
    IUserRepository users,
    IRefreshTokenRepository refreshTokens,
    IUnitOfWork unitOfWork,
    IPasswordHasher passwordHasher,
    ITokenService tokenService,
    IEnumerable<ISocialTokenValidator> socialValidators,
    IClock clock,
    IObjectStorageUrlSigner urlSigner,
    IValidator<RegisterRequest> registerValidator,
    IValidator<LoginRequest> loginValidator,
    IValidator<SocialLoginRequest> socialValidator,
    IValidator<RefreshRequest> refreshValidator,
    ILogger<AuthService> logger) : IAuthService
{
    public async Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken ct)
    {
        request = request with { AvatarUrl = urlSigner.ToObjectName(request.AvatarUrl) };
        await registerValidator.ValidateAndThrowAsync(request, ct);

        var username = NormalizeUsername(request.Username);
        if (await users.GetByUsernameAsync(username, ct) is not null)
            throw new ConflictException(ErrorCodes.UsernameTaken, "This user name is already taken.");

        var email = request.Email.NullIfBlank() is { } given ? NormalizeEmail(given) : string.Empty;
        if (email.Length > 0 && await users.GetByEmailAsync(email, ct) is not null)
            throw new ConflictException(ErrorCodes.EmailTaken, "An account with this email already exists.");

        var user = new User
        {
            Username = username,
            Email = email,
            PasswordHash = passwordHasher.Hash(request.Password),
            DisplayName = request.DisplayName.Trim(),
            Phone = request.Phone.NullIfBlank(),
            Address = request.Address.NullIfBlank(),
            State = request.State.NullIfBlank(),
            City = request.City.NullIfBlank(),
            CountryCode = request.CountryCode.NormalizeCountryCode(),
            AvatarUrl = request.AvatarUrl,
            PreferredLanguage = request.PreferredLanguage ?? "en",
            LastLoginAt = clock.UtcNow
        };
        users.Add(user);

        var response = await IssueAsync(user, request.DeviceId, ct);
        logger.LogInformation("User registered {UserId}", user.Id);
        return response;
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct)
    {
        await loginValidator.ValidateAndThrowAsync(request, ct);

        var identifier = (request.Username.NullIfBlank() ?? request.Email).Trim().ToLowerInvariant();
        var user = identifier.Contains('@')
            ? await users.GetByEmailAsync(identifier, ct)
            : await users.GetByUsernameAsync(identifier, ct);
        if (user?.PasswordHash is null || !passwordHasher.Verify(request.Password, user.PasswordHash))
        {
            logger.LogWarning("Failed login attempt");
            throw new UnauthorizedAppException(ErrorCodes.InvalidCredentials, "Invalid user name or password.");
        }

        EnsureActive(user);
        await EnsureUsernameAsync(user, ct);
        user.LastLoginAt = clock.UtcNow;
        var response = await IssueAsync(user, request.DeviceId, ct);
        logger.LogInformation("User logged in {UserId}", user.Id);
        return response;
    }

    public async Task<AuthResponse> SocialLoginAsync(SocialLoginRequest request, CancellationToken ct)
    {
        await socialValidator.ValidateAndThrowAsync(request, ct);

        var provider = Enum.Parse<ExternalProvider>(request.Provider, true);
        var validator = socialValidators.FirstOrDefault(v => v.Provider == provider)
            ?? throw new BusinessRuleException(ErrorCodes.SocialNotConfigured, "This sign-in provider is not available.");

        var profile = await validator.ValidateAsync(request.Token, ct)
            ?? throw new UnauthorizedAppException(ErrorCodes.SocialTokenInvalid, "The sign-in token is invalid.");

        var user = await users.GetByExternalLoginAsync(provider, profile.ProviderKey, ct);
        if (user is null)
        {
            if (string.IsNullOrWhiteSpace(profile.Email))
                throw new BusinessRuleException(ErrorCodes.SocialEmailRequired, "The provider did not return an email address.");

            var email = NormalizeEmail(profile.Email);
            user = await users.GetByEmailAsync(email, ct);
            if (user is null)
            {
                user = new User
                {
                    Email = email,
                    DisplayName = (profile.Name.NullIfBlank() ?? email.Split('@')[0]).Truncate(100),
                    AvatarUrl = profile.PictureUrl.NullIfBlank()?.Truncate(500),
                    PreferredLanguage = request.PreferredLanguage ?? "en"
                };
                users.Add(user);
            }

            users.AddExternalLogin(new UserExternalLogin { UserId = user.Id, Provider = provider, ProviderKey = profile.ProviderKey });
        }

        EnsureActive(user);
        await EnsureUsernameAsync(user, ct);
        user.LastLoginAt = clock.UtcNow;
        var response = await IssueAsync(user, request.DeviceId, ct);
        logger.LogInformation("User signed in with {Provider} {UserId}", provider, user.Id);
        return response;
    }

    public async Task<AuthResponse> RefreshAsync(RefreshRequest request, CancellationToken ct)
    {
        await refreshValidator.ValidateAndThrowAsync(request, ct);

        var now = clock.UtcNow;
        var stored = await refreshTokens.GetByHashAsync(tokenService.HashRefreshToken(request.RefreshToken), ct)
            ?? throw new UnauthorizedAppException(ErrorCodes.InvalidRefreshToken, "Invalid refresh token.");

        if (stored.RevokedAt is not null)
        {
            // A revoked token being replayed suggests theft: invalidate every session of the user.
            logger.LogWarning("Revoked refresh token reuse detected for user {UserId}", stored.UserId);
            await refreshTokens.RevokeAllForUserAsync(stored.UserId, now, ct);
            throw new UnauthorizedAppException(ErrorCodes.InvalidRefreshToken, "Invalid refresh token.");
        }

        if (stored.ExpiresAt <= now)
            throw new UnauthorizedAppException(ErrorCodes.InvalidRefreshToken, "Refresh token expired.");

        var user = await users.GetByIdAsync(stored.UserId, ct)
            ?? throw new UnauthorizedAppException(ErrorCodes.InvalidRefreshToken, "Invalid refresh token.");
        EnsureActive(user);

        stored.RevokedAt = now;
        return await IssueAsync(user, request.DeviceId ?? stored.DeviceId, ct);
    }

    public async Task LogoutAsync(LogoutRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.RefreshToken)) return;

        var stored = await refreshTokens.GetByHashAsync(tokenService.HashRefreshToken(request.RefreshToken), ct);
        if (stored is { RevokedAt: null })
        {
            stored.RevokedAt = clock.UtcNow;
            await unitOfWork.SaveChangesAsync(ct);
        }
    }

    private async Task<AuthResponse> IssueAsync(User user, string? deviceId, CancellationToken ct)
    {
        var access = tokenService.CreateAccessToken(user);
        var refresh = tokenService.CreateRefreshToken();
        refreshTokens.Add(new RefreshToken
        {
            UserId = user.Id,
            TokenHash = refresh.Hash,
            ExpiresAt = refresh.ExpiresAt,
            DeviceId = deviceId?.Truncate(100)
        });
        await unitOfWork.SaveChangesAsync(ct);
        return new AuthResponse(access.Value, refresh.Value, access.ExpiresAt, user.ToDto(urlSigner));
    }

    private static void EnsureActive(User user)
    {
        if (!user.IsActive)
            throw new ForbiddenException(ErrorCodes.UserDisabled, "This account has been disabled.");
    }

    private static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();

    private static string NormalizeUsername(string username) => username.Trim().ToLowerInvariant();

    /// <summary>Accounts created before user names existed (and social sign-ups) get one derived from their email.</summary>
    private async Task EnsureUsernameAsync(User user, CancellationToken ct)
    {
        if (!string.IsNullOrEmpty(user.Username)) return;

        var local = user.Email.Split('@')[0].ToLowerInvariant();
        var baseName = new string(local.Where(c => char.IsAsciiLetterOrDigit(c) || c is '.' or '_' or '-').ToArray());
        if (baseName.Length < 3) baseName = "user" + baseName;
        baseName = baseName.Truncate(24);

        var candidate = baseName;
        for (var n = 2; await users.GetByUsernameAsync(candidate, ct) is not null; n++)
            candidate = $"{baseName}{n}";
        user.Username = candidate;
    }
}

internal static class StringExtensions
{
    public static string Truncate(this string value, int max) => value.Length <= max ? value : value[..max];
}
