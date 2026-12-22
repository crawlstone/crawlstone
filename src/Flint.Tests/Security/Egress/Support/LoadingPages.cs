using System.Text.Json;

namespace Flint.Tests.Security.Egress.Support;

// Pages whose parts go somewhere on their own; each sets its title to `done` once every try has ended
public static class LoadingPages
{
    // How often each URL is asked for
    public const int Ways = 4;

    // How many of them are called as a web socket: Chrome holds a page up for seconds once many of those failed
    public const int Sockets = 5;

    // Every URL as a fetch, a picture, a script and a frame, and the last ones as a web socket too
    public static string Loading(params IEnumerable<Uri> urls) =>
        $$"""
        <body><script>
          const ended = (target, ...names) =>
            new Promise(resolve => names.forEach(name => target.addEventListener(name, resolve)));

          const embed = (name, url) => {
            const element = document.createElement(name);
            const end = ended(element, 'load', 'error');
            element.src = url;
            document.body.append(element);
            return end;
          };

          const tries = url => [
            fetch(url, { mode: 'no-cors' }).catch(() => { }),
            embed('img', url),
            embed('script', url),
            embed('iframe', url)
          ];

          const call = url => ended(new WebSocket(url.replace('http', 'ws')), 'close', 'open');

          (async () => {
            const urls = {{JsonSerializer.Serialize(urls)}};
            for (const url of urls) await Promise.all(tries(url));
            await Promise.all(urls.slice(-{{Sockets}}).map(call));
            document.title = 'done';
          })();
        </script></body>
        """;
}
