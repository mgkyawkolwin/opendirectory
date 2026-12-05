using Google.Apis.Auth.OAuth2;
using Google.Cloud.Storage.V1;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using OpenDirectory.Application.Abstractions;
using OpenDirectory.Application.Contracts.Api;

namespace OpenDirectory.Infrastructure.Security;

internal sealed class GoogleCloudBusinessMediaStorage : IBusinessMediaStorage
{
    private const string BucketNameKey = "OPEN_DIRECTORY_BUCKET_NAME";
    private const string CredentialsPathKey = "OPEN_DIRECTORY_JSON_FILE_PATH";

    private readonly ILogger<GoogleCloudBusinessMediaStorage> _logger;
    private readonly IObjectStorageUrlSigner _urlSigner;
    private readonly string? _bucketName;
    private readonly StorageClient? _storageClient;

    public GoogleCloudBusinessMediaStorage(
        IConfiguration configuration,
        ILogger<GoogleCloudBusinessMediaStorage> logger,
        IObjectStorageUrlSigner urlSigner)
    {
        _logger = logger;
        _urlSigner = urlSigner;
        _bucketName = GetSetting(configuration, BucketNameKey);
        var credentialPath = GetSetting(configuration, CredentialsPathKey);

        if (string.IsNullOrWhiteSpace(_bucketName) || string.IsNullOrWhiteSpace(credentialPath))
        {
            _logger.LogWarning("GCS upload is disabled because bucket name or credential path is missing.");
            return;
        }

        if (!File.Exists(credentialPath))
        {
            _logger.LogWarning("GCS upload is disabled because credential file was not found at {CredentialPath}.", credentialPath);
            return;
        }

        try
        {
            var credential = GoogleCredential.FromFile(credentialPath);
            _storageClient = StorageClient.Create(credential);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to initialize GCS storage client from {CredentialPath}.", credentialPath);
        }
    }

    public async Task<UploadedBusinessMedia> UploadImageAsync(
        BusinessMediaKind kind,
        Stream content,
        string? contentType,
        string? fileName,
        CancellationToken ct)
    {
        if (_storageClient is null || string.IsNullOrWhiteSpace(_bucketName))
            throw new InvalidOperationException("Business media upload is not configured.");

        var safeContentType = string.IsNullOrWhiteSpace(contentType) ? "application/octet-stream" : contentType.Trim();
        var objectName = BuildObjectName(kind, fileName, safeContentType);

        await _storageClient.UploadObjectAsync(_bucketName, objectName, safeContentType, content, cancellationToken: ct);

        var signedUrl = _urlSigner.SignReadUrl(objectName) ?? objectName;
        return new UploadedBusinessMedia(objectName, signedUrl);
    }

    private static string BuildObjectName(BusinessMediaKind kind, string? fileName, string contentType)
    {
        var prefix = kind switch
        {
            BusinessMediaKind.Banner => "businesses/banners",
            BusinessMediaKind.Logo => "businesses/logos",
            BusinessMediaKind.Gallery => "businesses/gallery",
            BusinessMediaKind.Avatar => "users/avatars",
            BusinessMediaKind.IdDocument => "users/identity",
            BusinessMediaKind.ClaimDocument => "businesses/claims",
            _ => "businesses/media"
        };
        var extension = GetExtension(fileName, contentType);
        return $"{prefix}/{DateTime.UtcNow:yyyyMMddHHmmssfff}-{Guid.NewGuid():N}{extension}";
    }

    private static string GetExtension(string? fileName, string contentType)
    {
        var ext = Path.GetExtension(fileName ?? string.Empty);
        if (!string.IsNullOrWhiteSpace(ext) && ext.Length <= 10)
            return ext.ToLowerInvariant();

        return contentType.ToLowerInvariant() switch
        {
            "image/jpeg" => ".jpg",
            "image/png" => ".png",
            "image/webp" => ".webp",
            "image/gif" => ".gif",
            "application/pdf" => ".pdf",
            _ => ".bin"
        };
    }

    private static string? GetSetting(IConfiguration configuration, string key)
    {
        var appSettingValue = configuration[key];
        if (!string.IsNullOrWhiteSpace(appSettingValue))
            return appSettingValue.Trim();

        var environmentValue = Environment.GetEnvironmentVariable(key);
        if (!string.IsNullOrWhiteSpace(environmentValue))
            return environmentValue.Trim();

        return null;
    }
}
