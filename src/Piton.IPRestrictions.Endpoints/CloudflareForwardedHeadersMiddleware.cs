using System.Text.Json;
using System.Text.Json.Serialization;

namespace Piton.IPRestrictions.Endpoints;

/// <summary>
/// Middleware to replace the <c>X-Forwarded-Proto</c> header with the scheme from Cloudflare's <c>CF-Visitor</c> header.
/// </summary>
internal sealed partial class CloudflareForwardedHeadersMiddleware
{
    private const string VisitorHeaderName = "CF-Visitor";

    private const string ForwardedProtoHeaderName = "X-Forwarded-Proto";

    private readonly RequestDelegate _next;

    public CloudflareForwardedHeadersMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public Task InvokeAsync(HttpContext context)
    {
        var headers = context.Request.Headers;

        headers.Remove(ForwardedProtoHeaderName);

        var scheme = GetVisitorScheme(headers[VisitorHeaderName].ToString());
        if (!string.IsNullOrEmpty(scheme))
            headers[ForwardedProtoHeaderName] = scheme;

        return _next(context);
    }

    /// <summary>
    /// Gets the scheme from the value of the <c>CF-Visitor</c> header, or <see langword="null"/> if it is missing or invalid.
    /// </summary>
    private static string? GetVisitorScheme(string visitor)
    {
        if (visitor.Length == 0)
            return null;

        try
        {
            return JsonSerializer.Deserialize(visitor, VisitorJsonContext.Default.Visitor)?.Scheme;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>
    /// The value of the <c>CF-Visitor</c> header, e.g. <c>{"scheme":"https"}</c>.
    /// </summary>
    private sealed class Visitor
    {
        /// <summary>
        /// The scheme that the client used to connect to Cloudflare.
        /// </summary>
        [JsonPropertyName("scheme")]
        public string? Scheme { get; set; }
    }

    [JsonSerializable(typeof(Visitor))]
    private sealed partial class VisitorJsonContext : JsonSerializerContext;
}
