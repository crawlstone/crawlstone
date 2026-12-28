using Crawlstone.Engine.Infrastructure.Settings;

namespace Crawlstone.Engine.Fetch.Options;

/// <summary>
/// <see cref="FetchingOptions"/> as the dashboard edits them.
/// </summary>
public static class FetchingSection
{
    public static EditableSection Editable { get; } = new(
        FetchingOptions.Section,
        "Fetch",
        [
            new(
                Name: nameof(FetchingOptions.RespectRobots),
                Label: "Respect robots.txt",
                Help: "Leaves alone what a site's robots.txt asks Crawlstone not to fetch."),
            new(
                Name: nameof(FetchingOptions.RobotsAgent),
                Label: "Name in robots.txt",
                Help: "The name whose rules Crawlstone follows. Without any, those for everyone hold."),
            new(
                Name: nameof(FetchingOptions.UserAgent),
                Label: "User agent",
                Help: "What Crawlstone calls itself to a site. Empty for that of its Chrome."),
            new(
                Name: nameof(FetchingOptions.AcceptLanguage),
                Label: "Languages",
                Help: "The Accept-Language header of a request that names no languages."),
            new(
                Name: nameof(FetchingOptions.HostConcurrency),
                Label: "Fetches per host",
                Help: "How many fetches run at one host at the same time."),
            new(
                Name: nameof(FetchingOptions.HostDelayMs),
                Label: "Gap per host",
                Help: "How far apart two fetches at one host start at least.")
            {
                Unit = "ms"
            },
            new(
                Name: nameof(FetchingOptions.ConnectTimeoutSeconds),
                Label: "Connect timeout",
                Help: "How long a site may take to accept a connection.")
            {
                Unit = "seconds"
            },
            new(
                Name: nameof(FetchingOptions.MaxBodyMegabytes),
                Label: "Page size",
                Help: "The most a page, a document or a screenshot may have, unpacked.")
            {
                Unit = "MB"
            },
            new(
                Name: nameof(FetchingOptions.RememberRungHours),
                Label: "Remember what works",
                Help: "How long a host that needed a browser or a proxy starts there. 0 forgets.")
            {
                Unit = "hours"
            }
        ])
    {
        Description = "How Crawlstone introduces itself to a site and how hard it works there."
    };
}
