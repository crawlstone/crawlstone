using System.Text.Json;

namespace Crawlstone.Engine.Tests.Infrastructure.Security.Egress.Support;

// Pages whose parts go somewhere on their own; each sets its title to `done` once every try has ended
public static class LoadingPages
{
    public const string Socket = "socket";

    // What Chrome follows a redirect for, which it does for no web socket
    public static IReadOnlyList<string> Following { get; } = ["fetch", "img", "script", "iframe"];

    public static TheoryData<string> Ways { get; } = [.. Following, Socket];

    // Each URL in one way after the other
    public static string Loading(IEnumerable<string> ways, params IEnumerable<Uri> urls) =>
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

          const load = (way, url) =>
            way === 'fetch' ? fetch(url, { mode: 'no-cors' }).catch(() => { })
            : way === '{{Socket}}' ? ended(new WebSocket(url.replace('http', 'ws')), 'close', 'open')
            : embed(way, url);

          (async () => {
            const ways = {{JsonSerializer.Serialize(ways)}};
            for (const url of {{JsonSerializer.Serialize(urls)}}) await Promise.all(ways.map(way => load(way, url)));
            document.title = 'done';
          })();
        </script></body>
        """;
}
