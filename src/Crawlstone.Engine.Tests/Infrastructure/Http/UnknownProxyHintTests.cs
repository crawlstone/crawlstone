using Crawlstone.Engine.Infrastructure.Http;
using Crawlstone.Engine.Tests.Infrastructure.Shutdown.Support;
using Microsoft.AspNetCore.Http;

namespace Crawlstone.Engine.Tests.Infrastructure.Http;

public class UnknownProxyHintTests : UnitTestBase
{
    [Theory]
    [InlineData(new[] { "X-Forwarded-Proto" }, 1)]
    [InlineData(new[] { "X-Forwarded-Proto", "X-Original-Proto" }, 0)]
    [InlineData(new string[0], 0)]
    public async Task Given_A_Proxy_Nobody_Trusts_It_Warns_Once(string[] headers, int warnings)
    {
        // Arrange
        var log = new MessageRecorder<UnknownProxyHint>();
        var hint = new UnknownProxyHint(_ => Task.CompletedTask, log);
        var context = new DefaultHttpContext();

        foreach (var header in headers)
        {
            context.Request.Headers[header] = "https";
        }

        // Act
        await hint.InvokeAsync(context);
        await hint.InvokeAsync(context);

        // Assert
        log.Messages.Should().HaveCount(warnings);
    }
}
