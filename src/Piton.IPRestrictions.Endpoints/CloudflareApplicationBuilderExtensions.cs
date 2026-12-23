namespace Piton.IPRestrictions.Endpoints;

/// <summary>
/// Extension methods for <see cref="IApplicationBuilder"/> to use the forwarded headers from Cloudflare.
/// </summary>
public static class CloudflareApplicationBuilderExtensions
{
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

        return app.UseMiddleware<CloudflareForwardedHeadersMiddleware>();
    }
}
