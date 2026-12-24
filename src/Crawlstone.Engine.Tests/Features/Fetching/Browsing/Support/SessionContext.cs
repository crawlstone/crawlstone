using System.Reflection;
using Microsoft.Playwright;

namespace Crawlstone.Engine.Tests.Features.Fetching.Browsing.Support;

// A context of Chrome whose sessions a test has a hand in, while everything else goes to the context itself
public class SessionContext : DispatchProxy
{
    private IBrowserContext _context = null!;

    private Func<IPage, ICDPSession, ICDPSession> _wrap = null!;

    public static IBrowserContext Around(IBrowserContext context, Func<IPage, ICDPSession, ICDPSession> wrap)
    {
        var proxy = Create<IBrowserContext, SessionContext>();
        var own = (SessionContext)proxy;
        own._context = context;
        own._wrap = wrap;

        return proxy;
    }

    protected override object? Invoke(MethodInfo? targetMethod, object?[]? args) =>
        targetMethod!.Name is nameof(IBrowserContext.NewCDPSessionAsync) && args is [IPage page]
            ? OpenAsync(page)
            : targetMethod.Invoke(_context, args);

    private async Task<ICDPSession> OpenAsync(IPage page) => _wrap(page, await _context.NewCDPSessionAsync(page));
}
