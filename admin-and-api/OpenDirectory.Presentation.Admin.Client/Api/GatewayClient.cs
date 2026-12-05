using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace OpenDirectory.Presentation.Admin.Client.Api;

public static class ApiJson
{
    public static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };
}

public static class HttpClientNames
{
    /// <summary>Authenticated client: attaches the bearer token and refreshes it when needed.</summary>
    public const string Gateway = "gateway";

    /// <summary>Plain client used for sign-in / refresh, which must not go through the auth handler.</summary>
    public const string Anonymous = "anonymous";
}

/// <summary>A failed call, mapped from the server's problem+json payload.</summary>
public sealed class ApiException(HttpStatusCode status, string code, string message, IReadOnlyDictionary<string, string[]>? errors = null)
    : Exception(message)
{
    public const string NetworkErrorCode = "NETWORK_ERROR";

    public HttpStatusCode Status { get; } = status;
    public string Code { get; } = code;
    public IReadOnlyDictionary<string, string[]> Errors { get; } = errors ?? new Dictionary<string, string[]>();

    public bool IsConflict => Status == HttpStatusCode.Conflict;
    public bool IsUnauthorized => Status == HttpStatusCode.Unauthorized;
    public bool IsNotFound => Status == HttpStatusCode.NotFound;

    /// <summary>User-presentable text; validation failures list every offending field message.</summary>
    public string Display => Errors.Count == 0
        ? Message
        : string.Join(" ", Errors.SelectMany(e => e.Value).Distinct());

    public static async Task<ApiException> FromResponseAsync(HttpResponseMessage response)
    {
        string? title = null, code = null;
        Dictionary<string, string[]>? errors = null;

        try
        {
            using var document = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
            var root = document.RootElement;
            if (root.TryGetProperty("title", out var t)) title = t.GetString();
            if (root.TryGetProperty("code", out var c)) code = c.GetString();
            if (root.TryGetProperty("errors", out var e) && e.ValueKind == JsonValueKind.Object)
                errors = e.Deserialize<Dictionary<string, string[]>>(ApiJson.Options);
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException)
        {
            // Not a problem+json body (proxy page, 401 from the auth middleware, ...): fall back to the status text.
        }

        code ??= response.StatusCode.ToString().ToUpperInvariant();
        title ??= response.StatusCode switch
        {
            HttpStatusCode.Unauthorized => "Your session has expired. Please sign in again.",
            HttpStatusCode.Forbidden => "You do not have permission to do that.",
            HttpStatusCode.TooManyRequests => "Too many attempts. Please wait a minute and try again.",
            _ => $"The request failed ({(int)response.StatusCode})."
        };
        return new ApiException(response.StatusCode, code, title, errors);
    }

    public static async Task EnsureSuccessAsync(HttpResponseMessage response)
    {
        if (!response.IsSuccessStatusCode) throw await FromResponseAsync(response);
    }
}

/// <summary>Typed JSON helper over the authenticated gateway client.</summary>
public sealed class GatewayClient(IHttpClientFactory factory)
{
    private const string Base = "bff/v1/";

    public Task<T> GetAsync<T>(string path, CancellationToken ct = default) => SendAsync<T>(HttpMethod.Get, path, null, ct);

    public Task<T> PostAsync<T>(string path, object? body, CancellationToken ct = default) => SendAsync<T>(HttpMethod.Post, path, body, ct);

    public Task<T> PostMultipartAsync<T>(string path, MultipartFormDataContent body, CancellationToken ct = default) =>
        SendWithContentAsync<T>(HttpMethod.Post, path, body, ct);

    public Task<T> PutAsync<T>(string path, object? body, CancellationToken ct = default) => SendAsync<T>(HttpMethod.Put, path, body, ct);

    public async Task SendAsync(HttpMethod method, string path, object? body = null, CancellationToken ct = default)
    {
        using var response = await ExecuteAsync(method, path, body, ct);
    }

    private async Task<T> SendAsync<T>(HttpMethod method, string path, object? body, CancellationToken ct)
    {
        var response = await ExecuteAsync(method, path, body, ct);
        try
        {
            return await response.Content.ReadFromJsonAsync<T>(ApiJson.Options, ct)
                ?? throw new ApiException(response.StatusCode, "EMPTY_RESPONSE", "The server returned an empty response.");
        }
        finally
        {
            response.Dispose();
        }
    }

    private async Task<T> SendWithContentAsync<T>(HttpMethod method, string path, HttpContent content, CancellationToken ct)
    {
        var response = await ExecuteAsync(method, path, content, ct);
        try
        {
            return await response.Content.ReadFromJsonAsync<T>(ApiJson.Options, ct)
                ?? throw new ApiException(response.StatusCode, "EMPTY_RESPONSE", "The server returned an empty response.");
        }
        finally
        {
            response.Dispose();
        }
    }

    private async Task<HttpResponseMessage> ExecuteAsync(HttpMethod method, string path, object? body, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(method, Base + path.TrimStart('/'));
        if (body is not null) request.Content = JsonContent.Create(body, options: ApiJson.Options);
        return await SendRequestAsync(request, ct);
    }

    private async Task<HttpResponseMessage> ExecuteAsync(HttpMethod method, string path, HttpContent content, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(method, Base + path.TrimStart('/'))
        {
            Content = content
        };
        return await SendRequestAsync(request, ct);
    }

    private async Task<HttpResponseMessage> SendRequestAsync(HttpRequestMessage request, CancellationToken ct)
    {
        HttpResponseMessage response;
        try
        {
            response = await factory.CreateClient(HttpClientNames.Gateway).SendAsync(request, ct);
        }
        catch (HttpRequestException)
        {
            throw new ApiException(0, ApiException.NetworkErrorCode, "The server cannot be reached. Check your connection and try again.");
        }

        if (!response.IsSuccessStatusCode)
        {
            var error = await ApiException.FromResponseAsync(response);
            response.Dispose();
            throw error;
        }
        return response;
    }

    public static string Query(params (string Key, object? Value)[] values)
    {
        var parts = values
            .Where(v => v.Value is not null && !(v.Value is string s && string.IsNullOrWhiteSpace(s)))
            .Select(v => $"{Uri.EscapeDataString(v.Key)}={Uri.EscapeDataString(Format(v.Value!))}");
        var query = string.Join('&', parts);
        return query.Length == 0 ? string.Empty : "?" + query;
    }

    private static string Format(object value) => value switch
    {
        bool b => b ? "true" : "false",
        DateTime d => d.ToString("o"),
        _ => Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty
    };
}
