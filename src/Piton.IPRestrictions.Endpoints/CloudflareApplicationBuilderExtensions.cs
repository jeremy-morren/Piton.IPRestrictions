using System.Text.Json;

namespace Piton.IPRestrictions.Endpoints;

/// <summary>
/// Extension methods for <see cref="IApplicationBuilder"/> to use the forwarded headers from Cloudflare.
/// </summary>
public static class CloudflareApplicationBuilderExtensions
{
    private const string VisitorHeaderName = "CF-Visitor";

    private const string ForwardedProtoHeaderName = "X-Forwarded-Proto";

    /// <summary>
    /// Rewrites the scheme that Cloudflare sends in the <c>CF-Visitor</c> header to the <c>X-Forwarded-Proto</c> header,
    /// which the forwarded headers middleware expects. Only use this if the application is behind Cloudflare.
    /// This middleware must be added before <see cref="ForwardedHeadersExtensions.UseForwardedHeaders(IApplicationBuilder)">UseForwardedHeaders()</see>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A proxy between Cloudflare and the application may overwrite <c>X-Forwarded-Proto</c> with the scheme of its own connection.
    /// For example, the Azure Container Apps ingress sets it to <c>http</c> for requests from a Cloudflare Tunnel.
    /// </para>
    /// <para>
    /// Any existing <c>X-Forwarded-Proto</c> header is always removed, including when <c>CF-Visitor</c> is missing or invalid.
    /// The scheme is not validated here: the forwarded headers middleware does that, and (since .NET 8) only applies it for known proxies.
    /// </para>
    /// <para>
    /// See <see href="https://developers.cloudflare.com/fundamentals/reference/http-headers/#cf-visitor">Cloudflare HTTP Headers</see>.
    /// </para>
    /// </remarks>
    public static IApplicationBuilder UseCloudflareForwardedHeaders(this IApplicationBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);

        return app.Use((context, next) =>
        {
            RewriteForwardedProto(context.Request.Headers);
            return next(context);
        });
    }

    private static void RewriteForwardedProto(IHeaderDictionary headers)
    {
        headers.Remove(ForwardedProtoHeaderName);

        var scheme = GetVisitorScheme(headers[VisitorHeaderName].ToString());
        if (!string.IsNullOrEmpty(scheme))
            headers[ForwardedProtoHeaderName] = scheme;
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
            return JsonSerializer.Deserialize(visitor, CloudflareJsonSerializerContext.Default.CloudflareVisitor)?.Scheme;
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
