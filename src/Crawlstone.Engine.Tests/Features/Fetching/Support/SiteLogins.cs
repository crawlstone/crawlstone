using Crawlstone.Engine.Tests.Testing.Site;
using Microsoft.AspNetCore.Http;

namespace Crawlstone.Engine.Tests.Features.Fetching.Support;

// A site that asks for the password of the proxy it is reached through
public static class SiteLogins
{
    public static RequestDelegate Asking() =>
        SiteAnswers.Status(407).With("Proxy-Authenticate", "Basic realm=\"proxy\"");

    extension(SiteHost host)
    {
        public IEnumerable<string> PasswordsSeen =>
            host.Requests
                .Select(request => request.Header("Proxy-Authorization"))
                .OfType<string>();
    }
}
