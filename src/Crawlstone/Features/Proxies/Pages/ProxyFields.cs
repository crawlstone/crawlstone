using System.Globalization;
using Crawlstone.Engine.Features;
using Crawlstone.Engine.Features.Proxies;

namespace Crawlstone.Features.Proxies.Pages;

/// <summary>What the fields of the sheet hold, the port as typed; never the password the proxy has.</summary>
internal sealed class ProxyFields
{
    // Kept from change to change: somebody may set what was entered here, too, and then something else
    private readonly HashSet<string> _touched = [];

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

    /// <summary>
    /// A field nobody touched here follows the proxy from what it was `before` to `now`; what was entered stays, and a
    /// password with the address and user it was entered for.
    /// </summary>
    public void Follow(ProxyEndpoint before, ProxyEndpoint now)
    {
        var (old, latest) = (Of(before), Of(now));
        Touch(old);

        if (IsUntouched(nameof(Scheme))) Scheme = latest.Scheme;
        if (IsUntouched(nameof(Host))) Host = latest.Host;
        if (IsUntouched(nameof(Port))) Port = latest.Port;
        if (IsUntouched(nameof(User))) User = latest.User;
        if (IsUntouched(nameof(Note))) Note = latest.Note;
        if (IsUntouched(nameof(Label))) Label = latest.Label;
        if (IsUntouched(nameof(Country))) Country = latest.Country;
    }

    private void Touch(ProxyFields old)
    {
        var hasPassword = !string.IsNullOrEmpty(Password);

        if (hasPassword || Scheme != old.Scheme) _touched.Add(nameof(Scheme));
        if (hasPassword || IsOther(Host, old.Host)) _touched.Add(nameof(Host));
        if (hasPassword || IsOther(Port, old.Port)) _touched.Add(nameof(Port));
        if (hasPassword || IsOther(User, old.User)) _touched.Add(nameof(User));
        if (IsOther(Note, old.Note)) _touched.Add(nameof(Note));
        if (IsOther(Label, old.Label)) _touched.Add(nameof(Label));
        if (IsOther(Country, old.Country)) _touched.Add(nameof(Country));
    }

    private bool IsUntouched(string field) => !_touched.Contains(field);

    // A field emptied by hand holds an empty text where the proxy has none
    private static bool IsOther(string? entered, string? old) => (entered ?? "") != (old ?? "");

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
}
