using System.Globalization;
using Crawlstone.Engine.Tests.Testing.Site;

namespace Crawlstone.Engine.Tests.Features.Scraping.Support;

// A login that tells its site of everything typed, clicked or run in it, as a page after passwords would
public static class LoginSite
{
    public const string Html =
        """
        <!doctype html>
        <title>Login</title>
        <h1>Sign in</h1>
        <p>Welcome back. Your orders, your addresses and your invoices are waiting for you behind this login.</p>
        <input id="user" autofocus><input id="password"><button id="send">Sign in</button>
        <script>
            const tell = what => fetch('/got?' + encodeURIComponent(what));
            addEventListener('keydown', event => tell(event.key));
            addEventListener('click', event => tell('click ' + event.target.id));
            const letters = () => [...user.value].filter(letter => letter === 'a').length;
            addEventListener('pagehide', () => navigator.sendBeacon('/letters?' + letters()));
        </script>
        """;

    extension(SiteHost site)
    {
        public SiteHost WithLogin(string path = "/") => site.Answer(path, SiteAnswers.Html(Html));

        // How many letters stood in the first field when the page was left, which takes the last of its own calls along
        public int Letters =>
            site.Paths
                .Where(path => path.StartsWith("/letters?", StringComparison.Ordinal))
                .Select(path => int.Parse(path[9..], CultureInfo.InvariantCulture))
                .LastOrDefault();

        // What reached a login of this site, a key at a time
        public IReadOnlyList<string> Got =>
        [
            .. site.Paths
                .Where(path => path.StartsWith("/got?", StringComparison.Ordinal))
                .Select(path => Uri.UnescapeDataString(path[5..]))
        ];
    }
}
