using System.Text.Json;

namespace Crawlstone.Engine.Tests.Features.Fetching.Support;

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

    // WebRTC over UDP and TCP and what else speaks UDP, to one host:port
    public static string Whispering(string target) =>
        $$"""
        <script>
          (async () => {
            const servers = [
              { urls: 'stun:{{target}}' },
              { urls: 'turn:{{target}}?transport=udp', username: 'u', credential: 'c' },
              { urls: 'turn:{{target}}?transport=tcp', username: 'u', credential: 'c' },
              { urls: 'turns:{{target}}?transport=tcp', username: 'u', credential: 'c' }
            ];
            const peer = new RTCPeerConnection({ iceServers: servers });
            const other = new RTCPeerConnection();
            peer.createDataChannel('x');
            await peer.setLocalDescription(await peer.createOffer());
            await other.setRemoteDescription(peer.localDescription);
            await other.setLocalDescription(await other.createAnswer());
            await peer.setRemoteDescription(other.localDescription);
            for (const candidate of [
              'candidate:1 1 udp 1 {{target.Replace(":", " ")}} typ host',
              'candidate:2 1 tcp 1 {{target.Replace(":", " ")}} typ host tcptype passive'
            ]) await peer.addIceCandidate({ candidate, sdpMid: '0' });
            new WebTransport('https://{{target}}/').ready.catch(() => { });
            for (let tries = 0; tries < 20 && peer.iceGatheringState !== 'complete'; tries++)
              await new Promise(resolve => setTimeout(resolve, 100));
            document.title = 'done';
          })();
        </script>
        """;

    public static Uri AddressOf(string target) => new($"http://{target}/");
}
