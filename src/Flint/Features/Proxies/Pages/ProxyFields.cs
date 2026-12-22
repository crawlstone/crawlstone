using System.Globalization;

namespace Flint.Features.Proxies.Pages;

/// <summary>What the fields of the sheet hold, the port as typed; never the password the proxy has.</summary>
internal sealed class ProxyFields
{
    public ProxyScheme Scheme { get; set; }

    public string? Host { get; set; }

    public string? Port { get; set; }

    public string? User { get; set; }

    public string? Password { get; set; }

    public string? Country { get; set; }

    public string? Label { get; set; }

    public string? Note { get; set; }

    public static ProxyFields Of(ProxyEndpoint? proxy) =>
        new()
        {
            Scheme = proxy?.Scheme ?? ProxyScheme.Http,
            Host = proxy?.Host,
            Port = proxy?.Port.ToString(CultureInfo.InvariantCulture),
            User = proxy?.User,
            Country = proxy?.Country,
            Label = proxy?.Label,
            Note = proxy?.Note
        };

    /// <summary>A field still as it was `before` follows the proxy to `now`; what was entered stays.</summary>
    public void Follow(ProxyEndpoint before, ProxyEndpoint now)
    {
        var (old, latest) = (Of(before), Of(now));

        if (Scheme == old.Scheme) Scheme = latest.Scheme;
        Host = Followed(Host, old.Host, latest.Host);
        Port = Followed(Port, old.Port, latest.Port);
        User = Followed(User, old.User, latest.User);
        Note = Followed(Note, old.Note, latest.Note);
        Label = Followed(Label, old.Label, latest.Label);
        Country = Followed(Country, old.Country, latest.Country);
    }

    // What is no number is out of range for the rules, which say what a port is
    public ProxyDetails Entered() =>
        new(Scheme, Host ?? "", int.TryParse(Port, NumberStyles.Integer, CultureInfo.InvariantCulture, out var port)
            ? port
            : 0)
        {
            User = User,
            Password = Password,
            Country = Country,
            Label = Label,
            Note = Note
        };

    // A field emptied by hand holds an empty text where the proxy has none
    private static string? Followed(string? entered, string? old, string? latest) =>
        (entered ?? "") == (old ?? "")
            ? latest
            : entered;
}
