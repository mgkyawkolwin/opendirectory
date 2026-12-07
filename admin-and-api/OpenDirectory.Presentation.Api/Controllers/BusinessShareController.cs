using System.Net;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using OpenDirectory.Application.Contracts.Api;
using OpenDirectory.Application.Services;
using OpenDirectory.Domain.Exceptions;

namespace OpenDirectory.Presentation.Api.Controllers;

/// <summary>
/// Server-rendered share page for a business. Link-preview crawlers (Facebook, WhatsApp, Slack, ...) do not
/// run JavaScript, so the Open Graph tags must be present in the HTML returned here.
/// Browsers are forwarded to the web app when <c>Share:WebBaseUrl</c> is configured.
/// </summary>
[ApiController]
[Route("share/businesses")]
[ApiExplorerSettings(IgnoreApi = true)]
public sealed class BusinessShareController(IBusinessService businesses, IConfiguration configuration) : ControllerBase
{
    private const int DescriptionMaxLength = 200;
    private const string SiteName = "Open Directory";

    [HttpGet("{id}")]
    public async Task<IActionResult> Get(string id, CancellationToken ct)
    {
        BusinessDetailDto business;
        try
        {
            // Same visibility rules as the JSON endpoint: anonymous callers only see approved businesses.
            business = await businesses.GetAsync(id, ct);
        }
        catch (NotFoundException)
        {
            return NotFound();
        }

        var origin = $"{Request.Scheme}://{Request.Host}";
        var pageUrl = $"{origin}/share/businesses/{Uri.EscapeDataString(business.Id)}";
        var webBase = configuration["Share:WebBaseUrl"]?.TrimEnd('/');
        var appUrl = string.IsNullOrWhiteSpace(webBase) ? null : $"{webBase}/business/{Uri.EscapeDataString(business.Id)}";
        var description = BuildDescription(business);
        var image = AbsoluteImageUrl(business.BannerImageUrl ?? business.LogoImageUrl, origin);

        var html = BuildHtml(business.Name, description, pageUrl, image, appUrl);
        return Content(html, "text/html; charset=utf-8", Encoding.UTF8);
    }

    private static string BuildDescription(BusinessDetailDto business)
    {
        var text = string.IsNullOrWhiteSpace(business.Description)
            ? string.Join(" · ", new[] { business.CategoryNameEn, business.City }.Where(s => !string.IsNullOrWhiteSpace(s)))
            : string.Join(' ', business.Description.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

        return text.Length <= DescriptionMaxLength ? text : text[..(DescriptionMaxLength - 1)].TrimEnd() + "…";
    }

    // Image URLs can be relative to the API host (for example "/media/..."); crawlers need absolute URLs.
    private static string? AbsoluteImageUrl(string? url, string origin)
    {
        if (string.IsNullOrWhiteSpace(url)) return null;
        if (Uri.TryCreate(url, UriKind.Absolute, out _)) return url;
        return $"{origin}/{url.TrimStart('/')}";
    }

    private static string BuildHtml(string name, string description, string pageUrl, string? image, string? appUrl)
    {
        var title = $"{name} | {SiteName}";
        var html = new StringBuilder();
        html.AppendLine("<!doctype html>");
        html.AppendLine("<html lang=\"en\">");
        html.AppendLine("<head>");
        html.AppendLine("<meta charset=\"utf-8\">");
        html.AppendLine("<meta name=\"viewport\" content=\"width=device-width, initial-scale=1\">");
        html.AppendLine($"<title>{Enc(title)}</title>");
        html.AppendLine($"<meta name=\"description\" content=\"{Enc(description)}\">");
        html.AppendLine($"<link rel=\"canonical\" href=\"{Enc(pageUrl)}\">");
        html.AppendLine($"<meta property=\"og:site_name\" content=\"{Enc(SiteName)}\">");
        html.AppendLine("<meta property=\"og:type\" content=\"website\">");
        html.AppendLine($"<meta property=\"og:title\" content=\"{Enc(name)}\">");
        html.AppendLine($"<meta property=\"og:description\" content=\"{Enc(description)}\">");
        html.AppendLine($"<meta property=\"og:url\" content=\"{Enc(pageUrl)}\">");
        if (image is not null)
        {
            html.AppendLine($"<meta property=\"og:image\" content=\"{Enc(image)}\">");
            html.AppendLine("<meta name=\"twitter:card\" content=\"summary_large_image\">");
        }
        else
        {
            html.AppendLine("<meta name=\"twitter:card\" content=\"summary\">");
        }
        if (appUrl is not null)
            html.AppendLine($"<meta http-equiv=\"refresh\" content=\"0;url={Enc(appUrl)}\">");
        html.AppendLine("</head>");
        html.AppendLine("<body>");
        html.AppendLine($"<main><h1>{Enc(name)}</h1><p>{Enc(description)}</p>");
        if (appUrl is not null)
            html.AppendLine($"<p><a href=\"{Enc(appUrl)}\">View this business</a></p>");
        html.AppendLine("</main>");
        html.AppendLine("</body>");
        html.AppendLine("</html>");
        return html.ToString();
    }

    private static string Enc(string value) => WebUtility.HtmlEncode(value);
}
