using Microsoft.AspNetCore.HttpOverrides;

namespace Crawlstone.Engine.Infrastructure.Http;

// Behind such a proxy every request counts as plain http, so the sign-in fails and nothing else would say why
/// <summary>
/// Warns once when a proxy sends headers that Crawlstone doesn't believe.
/// </summary>
public sealed partial class UnknownProxyHint(RequestDelegate next, ILogger<UnknownProxyHint> logger)
{
    private int _isLogged;

    public Task InvokeAsync(HttpContext context)
    {
        // The middleware before this one leaves the second header where it believed the first
        var headers = context.Request.Headers;
        var isUnknown = headers.ContainsKey(ForwardedHeadersDefaults.XForwardedProtoHeaderName)
            && !headers.ContainsKey(ForwardedHeadersDefaults.XOriginalProtoHeaderName);

        if (isUnknown && Interlocked.Exchange(ref _isLogged, 1) == 0) LogUnknown();

        return next(context);
    }

    // Without the address, which may be a visitor's who made the header up
    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "A request came through a proxy that Crawlstone doesn't trust, so it counts as plain http. If nobody "
            + "can sign in, set Server:TrustedNetworks:0 to the network of your proxy")]
    private partial void LogUnknown();
}
