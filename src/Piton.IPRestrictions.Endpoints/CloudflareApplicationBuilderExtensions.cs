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
    /// <exception cref="InvalidOperationException">
    /// This middleware has already been added, or <c>UseForwardedHeaders()</c> has been added before it.
    /// The latter can't be detected for the overload with <see cref="ForwardedHeadersOptions"/>.
    /// </exception>
    public static IApplicationBuilder UseCloudflareForwardedHeaders(this IApplicationBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);

        // Added by UseForwardedHeaders(), but not by UseForwardedHeaders(options)
        const string forwardedHeadersMiddlewareKey = "ForwardedHeadersAdded";

        if (app.Properties.ContainsKey(forwardedHeadersMiddlewareKey))
            throw new InvalidOperationException(
                $"The {nameof(CloudflareForwardedHeadersMiddleware)} must be added before the forwarded headers middleware");

        const string middlewareKey = "__CloudflareForwardedHeadersMiddlewareSet";

        if (app.Properties.ContainsKey(middlewareKey))
            throw new InvalidOperationException(
                $"The {nameof(CloudflareForwardedHeadersMiddleware)} has already been added");

        app.Properties[middlewareKey] = true;

        return app.UseMiddleware<CloudflareForwardedHeadersMiddleware>();
    }
}
