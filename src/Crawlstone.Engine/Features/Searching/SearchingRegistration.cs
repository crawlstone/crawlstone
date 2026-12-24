using System.Net;
using Crawlstone.Engine.Features.Fetching;
using Crawlstone.Engine.Features.Searching.Pipeline;
using Crawlstone.Engine.Features.Searching.Providers;
using Crawlstone.Engine.Features.Settings;
using Microsoft.Extensions.Options;

namespace Crawlstone.Engine.Features.Searching;

public static class SearchingRegistration
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddSearching()
        {
            services.AddSingleton<ISearcher, Searcher>();
            services.AddSingleton<HitScraper>();
            services.AddSingleton<SourceSearch>();
            services.AddSingleton<ProviderCooldowns>();
            services.AddSingleton<ISearchProvider, SearXngProvider>();
            services.AddSingleton<ISearchProvider, BraveProvider>();
            services.AddSingleton<ISearchProvider, SerperProvider>();
            services.AddOptions<SearchEndpoints>();

            // Each under the setting without which the provider is not set up
            services.AddTrial(SearchProviderKind.SearXng, "Search:SearXng:BaseUrl");
            services.AddTrial(SearchProviderKind.Brave, "Search:Brave:ApiKey");
            services.AddTrial(SearchProviderKind.Serper, "Search:Serper:ApiKey");

            // SearXNG stands in the private network, past which no proxy reaches it
            services.AddProviderClient(SearXngProvider.ClientName, _ => Handler(useProxy: false));
            services.AddProviderClient(BraveProvider.ClientName, HandlerToTheInternet);
            services.AddProviderClient(SerperProvider.ClientName, HandlerToTheInternet);

            return services;
        }

        private void AddTrial(SearchProviderKind kind, string settingPath) =>
            services.AddSingleton<ISettingsTest>(provider =>
            {
                var tried = provider
                    .GetServices<ISearchProvider>()
                    .Single(candidate => candidate.Kind == kind);

                return ActivatorUtilities.CreateInstance<ProviderTrial>(provider, tried, settingPath);
            });

        // No loggers: they write each address, and Brave's holds the query
        private void AddProviderClient(string name, Func<IServiceProvider, HttpMessageHandler> handler) =>
            services
                .AddHttpClient(name, client =>
                {
                    client.MaxResponseContentBufferSize = ProviderHttp.MaxAnswerBytes;

                    // Each call has a timer of its own, within the search's deadline
                    client.Timeout = Timeout.InfiniteTimeSpan;
                })
                .RemoveAllLoggers()
                .ConfigurePrimaryHttpMessageHandler(handler);
    }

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
