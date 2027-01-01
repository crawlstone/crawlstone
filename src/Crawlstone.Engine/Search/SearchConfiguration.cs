using System.Net;
using Crawlstone.Engine.Fetch.Outbound;
using Crawlstone.Engine.Infrastructure.Options;
using Crawlstone.Engine.Infrastructure.Settings;
using Crawlstone.Engine.Search.Options;
using Crawlstone.Engine.Search.Pipeline;
using Crawlstone.Engine.Search.Providers;
using Microsoft.Extensions.Options;

namespace Crawlstone.Engine.Search;

public static class SearchConfiguration
{
    public static IServiceCollection AddSearch(this IServiceCollection services)
    {
        services.AddOptionsWithFluentValidation<SearchOptions>(SearchOptions.Section);
        services.AddOptionsWithFluentValidation<BraveOptions>(BraveOptions.Section);
        services.AddOptionsWithFluentValidation<SerperOptions>(SerperOptions.Section);
        services.AddOptionsWithFluentValidation<LitescrapeOptions>(LitescrapeOptions.Section);
        services.AddOptionsWithFluentValidation<SearXngOptions>(SearXngOptions.Section);

        services.AddEditableSection<SearchOptions>(SearchSections.Search);
        services.AddEditableSection<BraveOptions>(SearchSections.Brave);
        services.AddEditableSection<SerperOptions>(SearchSections.Serper);
        services.AddEditableSection<LitescrapeOptions>(SearchSections.Litescrape);
        services.AddEditableSection<SearXngOptions>(SearchSections.SearXng);

        services.AddSingleton<ISearcher, Searcher>();
        services.AddSingleton<HitScraper>();
        services.AddSingleton<SourceSearch>();
        services.AddSingleton<ProviderCooldowns>();
        services.AddSingleton<ISearchProvider, SearXngProvider>();
        services.AddSingleton<ISearchProvider, BraveProvider>();
        services.AddSingleton<ISearchProvider, SerperProvider>();
        services.AddSingleton<ISearchProvider, LitescrapeProvider>();
        services.AddOptions<SearchEndpoints>();

        // SearXNG stands in the private network, past which no proxy reaches it
        services.AddProviderClient(SearXngProvider.ClientName, _ => Handler(useProxy: false));
        services.AddProviderClient(BraveProvider.ClientName, HandlerToTheInternet);
        services.AddProviderClient(SerperProvider.ClientName, HandlerToTheInternet);
        services.AddProviderClient(LitescrapeProvider.ClientName, HandlerToTheInternet);

        return services;
    }

    // No loggers: they write each address, and Brave's holds the query
    private static void AddProviderClient(
        this IServiceCollection services, string name, Func<IServiceProvider, HttpMessageHandler> handler) =>
        services
            .AddHttpClient(name, client =>
            {
                client.MaxResponseContentBufferSize = ProviderHttp.MaxAnswerBytes;

                // Each call has a timer of its own, within the search's deadline
                client.Timeout = Timeout.InfiniteTimeSpan;
            })
            .RemoveAllLoggers()
            .ConfigurePrimaryHttpMessageHandler(handler);

    // A redirect would take the key along to wherever it points
    private static SocketsHttpHandler Handler(bool useProxy) =>
        new()
        {
            AllowAutoRedirect = false,
            UseProxy = useProxy
        };

    private static SocketsHttpHandler HandlerToTheInternet(IServiceProvider provider)
    {
        var handler = Handler(useProxy: true);
        var egress = provider.GetRequiredService<IOptions<EgressOptions>>().Value;

        if (egress.SystemProxyAddress is { } address) handler.Proxy = ProxyAt(address);

        return handler;
    }

    private static WebProxy ProxyAt(Uri address)
    {
        var proxy = new WebProxy(address);
        if (address.UserInfo.Split(':', 2) is [{ Length: > 0 } user, var password])
            proxy.Credentials = new NetworkCredential(
                Uri.UnescapeDataString(user), Uri.UnescapeDataString(password));

        return proxy;
    }
}
