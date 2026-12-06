using OpenDirectory.Domain.Entities;
using OpenDirectory.Domain.Enums;
using OpenDirectory.Application.Contracts.Api;

namespace OpenDirectory.Application.Abstractions;

public interface IClock
{
    DateTime UtcNow { get; }
}

public interface ICurrentUser
{
    string? UserId { get; }
    bool IsAuthenticated { get; }
    bool IsAdmin { get; }

    /// <summary>Language the caller asked for (Accept-Language), e.g. "en" or "my"; null when not given.</summary>
    string? Language => null;
}

public interface IPasswordHasher
{
    string Hash(string password);
    bool Verify(string password, string hash);
}

public sealed record AccessToken(string Value, DateTime ExpiresAt);

public sealed record GeneratedRefreshToken(string Value, string Hash, DateTime ExpiresAt);

public interface ITokenService
{
    AccessToken CreateAccessToken(User user);
    GeneratedRefreshToken CreateRefreshToken();
    string HashRefreshToken(string token);
}

public interface IObjectStorageUrlSigner
{
    string? SignReadUrl(string? objectName);

    /// <summary>Turns a (possibly signed) URL of our bucket back into its object name; anything else is returned trimmed.</summary>
    string? ToObjectName(string? value);
}

public sealed record UploadedBusinessMedia(string ObjectName, string SignedUrl);

public interface IBusinessMediaStorage
{
    Task<UploadedBusinessMedia> UploadImageAsync(
        BusinessMediaKind kind,
        Stream content,
        string? contentType,
        string? fileName,
        CancellationToken ct);
}

public interface IMapLinkPreviewResolver
{
    Task<string?> GetPreviewImageUrlAsync(string mapLocationUrl, CancellationToken ct);
}

public sealed record SocialProfile(string ProviderKey, string? Email, string? Name, string? PictureUrl);

public interface ISocialTokenValidator
{
    ExternalProvider Provider { get; }

    /// <summary>Validates the provider token and returns the profile, or null when the token is invalid.</summary>
    Task<SocialProfile?> ValidateAsync(string token, CancellationToken ct);
}

public interface IUnitOfWork
{
    Task SaveChangesAsync(CancellationToken ct = default);

    /// <summary>Executes the work in a single database transaction.</summary>
    Task ExecuteInTransactionAsync(Func<Task> work, CancellationToken ct = default);

    /// <summary>Sets the version the client last saw so the update is rejected if the row changed since.</summary>
    void SetExpectedRowVersion<TEntity>(TEntity entity, int rowVersion) where TEntity : Domain.Common.BaseEntity;
}
