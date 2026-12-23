using System.Text.Json.Serialization;

namespace Piton.IPRestrictions.Endpoints;

/// <summary>
/// The value of Cloudflare's <c>CF-Visitor</c> header, e.g. <c>{"scheme":"https"}</c>.
/// </summary>
internal sealed class CloudflareVisitor
{
    /// <summary>
    /// The scheme that the client used to connect to Cloudflare.
    /// </summary>
    [JsonPropertyName("scheme")]
    public string? Scheme { get; set; }
}

[JsonSerializable(typeof(CloudflareVisitor))]
internal sealed partial class CloudflareJsonSerializerContext : JsonSerializerContext;
