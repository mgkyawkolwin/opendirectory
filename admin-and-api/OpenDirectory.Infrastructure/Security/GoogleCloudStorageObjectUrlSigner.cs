using Google.Cloud.Storage.V1;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using OpenDirectory.Application.Abstractions;

namespace OpenDirectory.Infrastructure.Security;

internal sealed class GoogleCloudStorageObjectUrlSigner : IObjectStorageUrlSigner
{
    private const string BucketNameKey = "OPEN_DIRECTORY_BUCKET_NAME";
    private const string CredentialsPathKey = "OPEN_DIRECTORY_JSON_FILE_PATH";

    private readonly ILogger<GoogleCloudStorageObjectUrlSigner> _logger;
    private readonly string? _bucketName;
    private readonly UrlSigner? _urlSigner;

    public GoogleCloudStorageObjectUrlSigner(IConfiguration configuration, ILogger<GoogleCloudStorageObjectUrlSigner> logger)
    {
        _logger = logger;
        _bucketName = GetSetting(configuration, BucketNameKey);
        var credentialPath = GetSetting(configuration, CredentialsPathKey);

        if (string.IsNullOrWhiteSpace(_bucketName) || string.IsNullOrWhiteSpace(credentialPath))
        {
            _logger.LogWarning("GCS signing is disabled because bucket name or credential path is missing.");
            return;
        }

        if (!File.Exists(credentialPath))
        {
            _logger.LogWarning("GCS signing is disabled because credential file was not found at {CredentialPath}.", credentialPath);
            return;
        }

        try
        {
            _urlSigner = UrlSigner.FromCredentialFile(credentialPath);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to initialize GCS URL signer from {CredentialPath}.", credentialPath);
        }
    }

    public string? SignReadUrl(string? objectName)
    {
        if (string.IsNullOrWhiteSpace(objectName))
            return null;

        var normalizedObjectName = objectName.Trim();
        if (_urlSigner is null || string.IsNullOrWhiteSpace(_bucketName))
            return normalizedObjectName;

        try
        {
            return _urlSigner.Sign(_bucketName, normalizedObjectName, TimeSpan.FromMinutes(1));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to sign object {ObjectName} in bucket {BucketName}.", normalizedObjectName, _bucketName);
            return normalizedObjectName;
        }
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
