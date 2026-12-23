using System.Net;
using FluentAssertions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Primitives;
using Piton.IPRestrictions.Endpoints;
using Xunit;

namespace Piton.IPRestrictions.Tests;

public class CloudflareForwardedHeadersTests
{
    [Theory]
    [InlineData("{\"scheme\":\"https\"}", "https")]
    [InlineData("{ \"scheme\": \"https\" }", "https")]
    [InlineData("{\"scheme\":\"http\"}", "http")]
    [InlineData("{\"scheme\":\"HTTPS\"}", "HTTPS")] // Passed through as is
    [InlineData("{\"scheme\":\"https\",\"other\":1}", "https")]
    public async Task ShouldReplaceForwardedProtoWithTheVisitorScheme(string visitor, string expected)
    {
        foreach (var forwardedProto in new StringValues[] { default, "http", "https", new[] { "https", "http" } })
        {
            var context = CreateContext(visitor, forwardedProto);

            await Invoke(context, app => app.UseCloudflareForwardedHeaders());

            context.Request.Headers["X-Forwarded-Proto"].Should().Equal(expected);
        }
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("https")]
    [InlineData("{")]
    [InlineData("null")]
    [InlineData("[]")]
    [InlineData("{}")]
    [InlineData("{\"scheme\":null}")]
    [InlineData("{\"scheme\":\"\"}")]
    [InlineData("{\"scheme\":1}")]
    public async Task ShouldRemoveForwardedProtoIfTheVisitorSchemeIsMissingOrInvalid(string? visitor)
    {
        var context = CreateContext(visitor, "https");

        await Invoke(context, app => app.UseCloudflareForwardedHeaders());

        context.Request.Headers.Should().NotContainKey("X-Forwarded-Proto");
    }

    [Fact]
    public async Task ShouldRemoveForwardedProtoIfThereAreSeveralVisitorHeaders()
    {
        var context = CreateContext(null, "https");
        context.Request.Headers["CF-Visitor"] = new[] { "{\"scheme\":\"http\"}", "{\"scheme\":\"https\"}" };

        await Invoke(context, app => app.UseCloudflareForwardedHeaders());

        context.Request.Headers.Should().NotContainKey("X-Forwarded-Proto");
    }

    [Theory]
    [InlineData("127.0.0.1", "{\"scheme\":\"https\"}", true)] // Loopback is a known proxy by default
    [InlineData("127.0.0.1", "{\"scheme\":\"HTTPS\"}", true)]
    [InlineData("127.0.0.1", "{\"scheme\":\"http\"}", false)]
    [InlineData("127.0.0.1", "{\"scheme\":\"not a scheme\"}", false)]
    [InlineData("127.0.0.1", null, false)]
#if NET8_0_OR_GREATER
    // Not a known proxy. Before .NET 8, the forwarded headers middleware applies the scheme from any proxy
    [InlineData("203.0.113.1", "{\"scheme\":\"https\"}", false)]
#endif
    public async Task ForwardedHeadersMiddlewareShouldUseTheVisitorScheme(string proxyIP, string? visitor, bool isHttps)
    {
        // The value that the proxy or the client sent is the opposite of the expected one
        var context = CreateContext(visitor, isHttps ? "http" : "https");
        context.Connection.RemoteIpAddress = IPAddress.Parse(proxyIP);

        await Invoke(context, app => app
            .UseCloudflareForwardedHeaders()
            .UseForwardedHeaders(new ForwardedHeadersOptions { ForwardedHeaders = ForwardedHeaders.XForwardedProto }));

        context.Request.IsHttps.Should().Be(isHttps);
    }

    [Fact]
    public void ShouldThrowIfAddedAfterForwardedHeaders()
    {
        using var services = new ServiceCollection().AddLogging().AddOptions().BuildServiceProvider();
        var app = new ApplicationBuilder(services);
        app.UseForwardedHeaders();

        var use = () => app.UseCloudflareForwardedHeaders();
        use.Should().Throw<InvalidOperationException>()
            .WithMessage("The CloudflareForwardedHeadersMiddleware must be added before the forwarded headers middleware");
    }

    [Fact]
    public void ShouldThrowIfAddedTwice()
    {
        using var services = new ServiceCollection().AddLogging().AddOptions().BuildServiceProvider();
        var app = new ApplicationBuilder(services);
        app.UseCloudflareForwardedHeaders().UseForwardedHeaders(new ForwardedHeadersOptions());

        var use = () => app.UseCloudflareForwardedHeaders();
        use.Should().Throw<InvalidOperationException>()
            .WithMessage("The CloudflareForwardedHeadersMiddleware has already been added");
    }

    [Fact]
    public void ShouldAllowForwardedHeadersAfterwards()
    {
        using var services = new ServiceCollection().AddLogging().AddOptions().BuildServiceProvider();

        var use = () => new ApplicationBuilder(services).UseCloudflareForwardedHeaders().UseForwardedHeaders();
        use.Should().NotThrow();
    }

    [Fact]
    public void ShouldRejectNullApplicationBuilder()
    {
        var use = () => ((IApplicationBuilder)null!).UseCloudflareForwardedHeaders();
        use.Should().Throw<ArgumentNullException>().WithParameterName("app");
    }

    private static DefaultHttpContext CreateContext(string? visitor, StringValues forwardedProto)
    {
        var context = new DefaultHttpContext();
        context.Request.Scheme = "http";
        if (visitor != null)
            context.Request.Headers["CF-Visitor"] = visitor;
        if (forwardedProto.Count > 0)
            context.Request.Headers["X-Forwarded-Proto"] = forwardedProto;
        return context;
    }

    private static async Task Invoke(HttpContext context, Action<IApplicationBuilder> configure)
    {
        await using var services = new ServiceCollection().AddLogging().AddOptions().BuildServiceProvider();
        var app = new ApplicationBuilder(services);
        configure(app);

        var reachedEnd = false;
        app.Run(_ =>
        {
            reachedEnd = true;
            return Task.CompletedTask;
        });

        await app.Build()(context);
        reachedEnd.Should().BeTrue();
    }
}
