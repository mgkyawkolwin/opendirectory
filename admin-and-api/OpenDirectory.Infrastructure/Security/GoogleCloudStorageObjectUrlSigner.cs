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
        if (Uri.TryCreate(normalizedObjectName, UriKind.Absolute, out var absolute)
            && (absolute.Scheme == Uri.UriSchemeHttp || absolute.Scheme == Uri.UriSchemeHttps))
        {
            // A URL of our own bucket (e.g. an expired signed URL echoed back by a client) is re-signed;
            // any other URL (social avatars and the like) is returned untouched.
            var extracted = ExtractObjectName(absolute);
            if (extracted is null) return normalizedObjectName;
            normalizedObjectName = extracted;
        }

        if (_urlSigner is null || string.IsNullOrWhiteSpace(_bucketName))
            return normalizedObjectName;

        try
        {
            return _urlSigner.Sign(_bucketName, normalizedObjectName, TimeSpan.FromMinutes(10));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to sign object {ObjectName} in bucket {BucketName}.", normalizedObjectName, _bucketName);
            return normalizedObjectName;
        }
    }

    public string? ToObjectName(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        var trimmed = value.Trim();
        return Uri.TryCreate(trimmed, UriKind.Absolute, out var absolute)
            && (absolute.Scheme == Uri.UriSchemeHttp || absolute.Scheme == Uri.UriSchemeHttps)
            ? ExtractObjectName(absolute) ?? trimmed
            : trimmed;
    }

    private string? ExtractObjectName(Uri url)
    {
        if (string.IsNullOrWhiteSpace(_bucketName)) return null;

        var path = Uri.UnescapeDataString(url.AbsolutePath).TrimStart('/');
        if (url.Host.Equals("storage.googleapis.com", StringComparison.OrdinalIgnoreCase))
        {
            var prefix = _bucketName + "/";
            return path.StartsWith(prefix, StringComparison.Ordinal) && path.Length > prefix.Length ? path[prefix.Length..] : null;
        }

        return url.Host.Equals($"{_bucketName}.storage.googleapis.com", StringComparison.OrdinalIgnoreCase) && path.Length > 0
            ? path
            : null;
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
