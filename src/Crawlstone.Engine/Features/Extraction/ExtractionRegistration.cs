using System.Net;
using Crawlstone.Engine.Features.Extraction.Models;
using Crawlstone.Engine.Features.Extraction.Places;
using Crawlstone.Engine.Features.Fetching;
using Crawlstone.Engine.Features.Settings;
using Microsoft.Extensions.Options;

namespace Crawlstone.Engine.Features.Extraction;

public static class ExtractionRegistration
{
    // The client is kept, so its connections are what follows a provider that moves
    private static readonly TimeSpan ConnectionLifetime = TimeSpan.FromMinutes(5);

    extension(IServiceCollection services)
    {
        public IServiceCollection AddExtraction()
        {
            services.AddSingleton<ModelRoom>();
            services.AddSingleton<ModelCalls>();
            services.AddSingleton<ModelPlaces>();
            services.AddSingleton<ModelConnections>();
            services.AddTransient<AnswerLimitHandler>();
            services.AddSingleton<ISettingsTest, ModelTrial>();
            services.AddSingleton<IPageExtractor, PageExtractor>();
            services.AddSingleton<IChatClientFactory, OpenAiClientFactory>();

            // No loggers: they write headers at the lowest level. `PageExtractor` ends each call
            services
                .AddHttpClient(OpenAiClientFactory.ClientName, client => client.Timeout = Timeout.InfiniteTimeSpan)
                .RemoveAllLoggers()
                .ConfigurePrimaryHttpMessageHandler(CreateHandler)
                .AddHttpMessageHandler<AnswerLimitHandler>()
                .SetHandlerLifetime(Timeout.InfiniteTimeSpan);

            return services;
        }
    }

    // A redirect would take the page and the key along to wherever it points
    private static SocketsHttpHandler CreateHandler(IServiceProvider provider)
    {
        var egress = provider.GetRequiredService<IOptions<EgressOptions>>().Value;

        return new SocketsHttpHandler
        {
            AllowAutoRedirect = false,
            PooledConnectionLifetime = ConnectionLifetime,
            Proxy = new ModelEgress(ProxyOf(egress))
        };
    }

    private static IWebProxy ProxyOf(EgressOptions egress)
    {
        if (egress.SystemProxyAddress is not { } address) return HttpClient.DefaultProxy;

        var proxy = new WebProxy(address);
        if (address.UserInfo.Split(':', 2) is [{ Length: > 0 } user, var password])
            proxy.Credentials = new NetworkCredential(
                Uri.UnescapeDataString(user), Uri.UnescapeDataString(password));

        return proxy;
    }
}
