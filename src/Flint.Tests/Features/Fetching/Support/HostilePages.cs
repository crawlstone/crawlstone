using System.Text.Json;

namespace Flint.Tests.Features.Fetching.Support;

// Pages that try to get somewhere on their own; each sets its title to `done` when it has tried
public static class HostilePages
{
    // Every way a page has to send a request, at each host:port
    public static string Reaching(IReadOnlyList<string> targets) =>
        $$"""
        <body><script>
          (async () => {
            for (const target of {{JsonSerializer.Serialize(targets)}}) {
              const url = `http://${target}/inside`;
              try { await fetch(url, { mode: 'no-cors' }); } catch { }
              try { new WebSocket(`ws://${target}/inside`); } catch { }
              try { navigator.sendBeacon(url, 'x'); } catch { }
              for (const name of ['img', 'iframe', 'script', 'link', 'video']) {
                const element = document.createElement(name);
                element.rel = 'preconnect';
                element.src = element.href = url;
                document.body.append(element);
              }
            }
            document.title = 'done';
          })();
        </script></body>
        """;

    // Everything that speaks UDP, to one host:port
    public static string Whispering(string target) =>
        $$"""
        <script>
          (async () => {
            const servers = [
              { urls: 'stun:{{target}}' },
              { urls: 'turn:{{target}}?transport=udp', username: 'u', credential: 'c' }
            ];
            const peer = new RTCPeerConnection({ iceServers: servers });
            peer.createDataChannel('x');
            await peer.setLocalDescription(await peer.createOffer());
            await peer.addIceCandidate({
              candidate: 'candidate:1 1 udp 1 {{target.Replace(":", " ")}} typ host', sdpMid: '0'
            }).catch(() => { });
            new WebTransport('https://{{target}}/').ready.catch(() => { });
            for (let tries = 0; tries < 20 && peer.iceGatheringState !== 'complete'; tries++)
              await new Promise(resolve => setTimeout(resolve, 100));
            document.title = 'done';
          })();
        </script>
        """;

    public static Uri AddressOf(string target) => new($"http://{target}/");
}
