using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;

namespace Crawlstone.Engine.Features.Fetching.Addresses;

/// <summary>An entry of `AllowedPrivateHosts`: a host, or a host at one port.</summary>
internal sealed partial record AllowedHost(HostName Host, int? Port)
{
    public static AllowedHost? Parse(string entry)
    {
        var match = Entry().Match(entry.Trim());
        var host = HostName.Parse(match.Success ? match.Groups["host"].Value : entry.Trim());
        if (host is null) return null;
        if (!match.Success) return new AllowedHost(host, null);

        var port = int.Parse(match.Groups["port"].Value, CultureInfo.InvariantCulture);

        return port is > 0 and <= IPEndPoint.MaxPort
            ? new AllowedHost(host, port)
            : null;
    }

    public bool Matches(HostName host, int port) => Host.Name == host.Name && (Port is null || Port == port);

    // An IPv6 address without brackets holds colons of its own and never a port
    [GeneratedRegex(@"^(?<host>\[[^\]]+\]|[^:\[\]]+):(?<port>\d{1,5})$")]
    private static partial Regex Entry();
}
