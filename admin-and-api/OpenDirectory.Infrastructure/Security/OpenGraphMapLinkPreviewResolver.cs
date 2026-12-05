using System.Net;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;
using OpenDirectory.Application.Abstractions;

namespace OpenDirectory.Infrastructure.Security;

internal sealed partial class OpenGraphMapLinkPreviewResolver(HttpClient httpClient, ILogger<OpenGraphMapLinkPreviewResolver> logger) : IMapLinkPreviewResolver
{
    public async Task<string?> GetPreviewImageUrlAsync(string mapLocationUrl, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(mapLocationUrl))
            return null;

        if (!Uri.TryCreate(mapLocationUrl, UriKind.Absolute, out var uri))
            return null;

        if (uri.Scheme is not ("http" or "https"))
            return null;

        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, uri);
            request.Headers.UserAgent.ParseAdd("OpenDirectoryBot/1.0");
            using var response = await httpClient.SendAsync(request, ct);
            if (!response.IsSuccessStatusCode)
                return null;

            var html = await response.Content.ReadAsStringAsync(ct);
            var imageUrl = ParseOpenGraphImageUrl(html);
            if (string.IsNullOrWhiteSpace(imageUrl))
                return null;

            imageUrl = WebUtility.HtmlDecode(imageUrl.Trim());
            if (!Uri.TryCreate(imageUrl, UriKind.Absolute, out var absoluteImage))
            {
                absoluteImage = new Uri(uri, imageUrl);
            }

            return absoluteImage.Scheme is "http" or "https" ? absoluteImage.AbsoluteUri : null;
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Failed to resolve map link preview image for {MapUrl}", mapLocationUrl);
            return null;
        }
    }

    private static string? ParseOpenGraphImageUrl(string html)
    {
        var matches = OgImageMetaAfterPropertyRegex().Matches(html);
        if (matches.Count == 0)
            matches = OgImageMetaAfterContentRegex().Matches(html);

        if (matches.Count > 0)
            return matches[0].Groups["url"].Value;

        var twitterMatches = TwitterImageMetaRegex().Matches(html);
        if (twitterMatches.Count > 0)
            return twitterMatches[0].Groups["url"].Value;

        return null;
    }

    [GeneratedRegex("<meta[^>]+(?:property|name)\\s*=\\s*[\"']og:image(?::secure_url)?[\"'][^>]*content\\s*=\\s*[\"'](?<url>[^\"']+)[\"'][^>]*>", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex OgImageMetaAfterPropertyRegex();

    [GeneratedRegex("<meta[^>]+content\\s*=\\s*[\"'](?<url>[^\"']+)[\"'][^>]*(?:property|name)\\s*=\\s*[\"']og:image(?::secure_url)?[\"'][^>]*>", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex OgImageMetaAfterContentRegex();

    [GeneratedRegex("<meta[^>]+(?:property|name)\\s*=\\s*[\"']twitter:image(?::src)?[\"'][^>]*content\\s*=\\s*[\"'](?<url>[^\"']+)[\"'][^>]*>", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex TwitterImageMetaRegex();
}
