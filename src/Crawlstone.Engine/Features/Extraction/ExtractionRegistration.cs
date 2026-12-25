using System.Net;
using Crawlstone.Engine.Features.Extraction.Models;
using Crawlstone.Engine.Features.Extraction.Places;
using Crawlstone.Engine.Features.Fetching;
using Crawlstone.Engine.Features.Settings;
using Crawlstone.Engine.Infrastructure.Settings;
using Crawlstone.Engine.Infrastructure.Validation;
using FluentValidation;
using Microsoft.Extensions.Options;

namespace Crawlstone.Engine.Features.Extraction;

public static class ExtractionRegistration
{
    // The client is kept, so its connections are what follows a provider that moves
    private static readonly TimeSpan ConnectionLifetime = TimeSpan.FromMinutes(5);

    private static readonly EditableSetting[] EditableSettings =
    [
        new(
            Name: nameof(LlmOptions.BaseUrl),
            Label: "Address",
            Help: "Where an OpenAI-compatible API answers, such as https://api.openai.com/v1. "
                + "Empty to do without a model."),
        new(
            Name: nameof(LlmOptions.ApiKey),
            Label: "API key",
            Help: "The key of the model provider. Not every provider needs one.",
            IsSecret: true),
        new(
            Name: nameof(LlmOptions.Model),
            Label: "Model",
            Help: "The model's name as the provider writes it.")
    ];

    public static IServiceCollection AddExtraction(this IServiceCollection services)
    {
        services.AddSingleton<IValidator<LlmOptions>, LlmOptionsValidator>();
        services.AddOptionsWithFluentValidation<LlmOptions>(LlmOptions.Section);
        services.AddEditableSection<LlmOptions>(new(LlmOptions.Section, "Language model", EditableSettings));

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
