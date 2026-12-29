using System.Net;
using Crawlstone.Engine.Infrastructure.Http;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Crawlstone.Engine.Tests.Infrastructure.Http;

public class ForwardedHeadersTests : UnitTestBase
{
    private const string Visitor = "203.0.113.7";

    [Theory]
    [InlineData("10.0.1.7")]
    [InlineData("172.18.0.3")]
    [InlineData("192.168.1.2")]
    [InlineData("127.0.0.1")]
    [InlineData("::1")]
    [InlineData("::ffff:10.0.1.7")]
    [InlineData("fd00::3")]
    public async Task Given_No_Named_Proxy_One_With_A_Private_Address_Is_Believed(string proxy)
    {
        // Act
        var seen = await SendAsync(proxy);

        // Assert
        seen.Should().Be(("https", Visitor));
    }

    [Theory]
    [InlineData("198.51.100.4")]
    [InlineData("172.32.0.1")]
    [InlineData("2001:db8::1")]
    public async Task Given_No_Named_Proxy_A_Public_Address_Is_Not_Believed(string caller)
    {
        // Act
        var seen = await SendAsync(caller);

        // Assert
        seen.Should().Be(("http", caller));
    }

    [Theory]
    [InlineData("TrustedNetworks", "10.0.1.0/24")]
    [InlineData("TrustedProxies", "10.0.1.7")]
    public async Task Given_A_Named_Proxy_Only_That_One_Is_Believed(string list, string named)
    {
        // Act
        var fromNamed = await SendAsync("10.0.1.7", list, named);
        var fromOther = await SendAsync("172.18.0.3", list, named);

        // Assert
        fromNamed.Should().Be(("https", Visitor));
        fromOther.Should().Be(("http", "172.18.0.3"));
    }

    private static async Task<(string Scheme, string Address)> SendAsync(
        string sender, string list = "TrustedNetworks", string? named = null)
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.UseTestServer();
        builder.Configuration[$"{TrustedProxyOptions.Section}:{list}:0"] = named;
        if (named is null) builder.Configuration.Sources.Clear();
        builder.Services.AddSingleton<FluentValidation.IValidator<TrustedProxyOptions>, TrustedProxyOptionsValidator>();
        builder.Services.AddCrawlstoneForwardedHeaders();

        await using var app = builder.Build();
        app.UseForwardedHeaders();
        app.Run(_ => Task.CompletedTask);
        await app.StartAsync(Ct);

        var context = await app.GetTestServer().SendAsync(request =>
        {
            request.Connection.RemoteIpAddress = IPAddress.Parse(sender);
            request.Request.Headers["X-Forwarded-Proto"] = "https";
            request.Request.Headers["X-Forwarded-For"] = Visitor;
        });

        return (context.Request.Scheme, context.Connection.RemoteIpAddress!.ToString());
    }
}
