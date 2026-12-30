using System.Net;
using Crawlstone.Engine.Extraction.Conversation;
using Crawlstone.Engine.Extraction.Models;
using Crawlstone.Engine.Extraction.Options;
using Crawlstone.Engine.Extraction.Places;
using Crawlstone.Engine.Fetch.Outbound;
using Crawlstone.Engine.Infrastructure.Options;
using Crawlstone.Engine.Infrastructure.Settings;
using Crawlstone.Engine.Settings;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace Crawlstone.Engine.Extraction;

public static class ExtractionConfiguration
{
    /// <summary>
    /// The HTTP client that asks the models. A host whose callers choose an address says through it what may be dialed;
    /// a primary handler of its own must follow no redirect and keep no cookies, as this one.
    /// </summary>
    public const string ClientName = "Crawlstone.Llm";

    // The client is kept, so its connections are what follows a provider that moves
    private static readonly TimeSpan ConnectionLifetime = TimeSpan.FromMinutes(5);

    public static IServiceCollection AddExtraction(this IServiceCollection services)
    {
        services.AddOptionsWithFluentValidation<LlmOptions>(LlmOptions.Section);
        services.AddEditableSection<LlmOptions>(LlmSection.Editable);

        services.AddSingleton<ModelRoom>();
        services.AddSingleton<ModelCalls>();
        services.AddSingleton<ModelPlaces>();
        services.AddSingleton<ModelConnections>();
        services.AddTransient<AnswerLimitHandler>();
        services.AddSingleton<ISettingsTest, ModelTrial>();
        services.AddSingleton<IPageExtractors, PageExtractors>();
        services.TryAddSingleton<IModelSettings, ServerModelSettings>();
        services.AddSingleton<IChatClientFactory, OpenAiClientFactory>();

        // No loggers: they write headers at the lowest level. `PageExtractor` ends each call
        services
            .AddHttpClient(ClientName, client => client.Timeout = Timeout.InfiniteTimeSpan)
            .RemoveAllLoggers()
            .ConfigurePrimaryHttpMessageHandler(CreateHandler)
            .AddHttpMessageHandler<AnswerLimitHandler>()
            .SetHandlerLifetime(Timeout.InfiniteTimeSpan);

        return services;
    }

    // A redirect would take the page and the key along to wherever it points, a cookie one caller's session to another
    private static SocketsHttpHandler CreateHandler(IServiceProvider provider)
    {
        var egress = provider.GetRequiredService<IOptions<EgressOptions>>().Value;

        return new SocketsHttpHandler
        {
            AllowAutoRedirect = false,
            PooledConnectionLifetime = ConnectionLifetime,
            UseCookies = false,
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
