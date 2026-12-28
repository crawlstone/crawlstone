using System.Text;
using Crawlstone.Engine.Tests.Testing.Security;
using Crawlstone.Engine.Tests.Testing.Site;

namespace Crawlstone.Engine.Tests.Infrastructure.Security.Egress.Support;

// The refused hosts as addresses of the test site, which listens on the loopback address and records who gets there
public static class RefusedUrls
{
    // What the guard says, and no failure of the network
    public const string OffLimits = "off limits";

    extension(TestSite site)
    {
        // Its path is its own, so the tests of a fixture tell apart who got there; the way is a test's name for it
        public Uri InsideAt(string host, string way) =>
            new($"http://{host}:{site.Port}{PathOf(way)}{Convert.ToHexStringLower(Encoding.UTF8.GetBytes(host))}");

        public IReadOnlyList<Uri> AllInside(string way) =>
            [.. RefusedHosts.All.Select(row => site.InsideAt(row.Data, way))];

        // The hosts of a way that somebody got to
        public IReadOnlyList<string> Reached(string way) =>
            [.. site.Requests.Where(request => request.Path.StartsWith(PathOf(way))).Select(request => request.Host)];

        public bool IsReached(Uri inside) => site.Requests.Any(request => request.Path == inside.AbsolutePath);
    }

    extension(SiteHost host)
    {
        // A page of the host per target, which redirects there
        public IReadOnlyList<Uri> RedirectingTo(IReadOnlyList<Uri> targets, string folder = "to") =>
        [
            .. targets.Select((target, index) =>
                host.Answer($"/{folder}/{index}", SiteAnswers.Redirect(target)).Url($"/{folder}/{index}"))
        ];

        public IEnumerable<string> PathsIn(string folder) =>
            host.Paths.Where(path => path.StartsWith($"/{folder}/", StringComparison.Ordinal));
    }

    private static string PathOf(string way) => $"/inside/{way}/";
}
